// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Reads themes from the theme provider chain and overlays the optional theme files of a site's own directory, without creating any files.
/// </summary>
public sealed class ThemeCatalog {

	private readonly IThemeProvider _themes;

	private readonly string _directory;

	// A snapshot reads the override files of a theme the first time a session asks for the theme, and keeps them for its lifetime.
	private readonly bool _isSnapshot;

	// The values are lazy, so a theme's files are read and a session is built outside the dictionary's scope, once each.
	private readonly SynchronizedDictionary<string, Lazy<IReadOnlyDictionary<string, byte[]>>> _frozenOverrides = new(StringComparer.Ordinal);

	private readonly SynchronizedDictionary<SessionKey, Lazy<ThemeSession>> _sessions = new();

	// A snapshot of a catalog without override files, shared by its sessions. A snapshot catalog has none of its own.
	private readonly Lazy<ThemeCatalog> _providedSnapshot;

	/// <summary>Creates a catalog over the theme provider chain of the started Sphere10 Framework.</summary>
	public ThemeCatalog(ThemeOptions options = null)
		: this(FrameworkThemes, options) {
	}

	/// <summary>Creates a catalog over the given theme provider chain.</summary>
	public ThemeCatalog(IThemeProvider themes, ThemeOptions options = null) {
		Guard.ArgumentNotNull(themes, nameof(themes));
		_themes = themes;
		_directory = string.IsNullOrWhiteSpace(options?.ThemesDirectory) ? null : Path.GetFullPath(options.ThemesDirectory);
		_providedSnapshot = new Lazy<ThemeCatalog>(() => new ThemeCatalog(themes, directory: null));
	}

	// Creates a snapshot that reads the chain and, theme by theme, the override files of the directory.
	private ThemeCatalog(IThemeProvider themes, string directory) {
		_themes = themes;
		_directory = directory;
		_isSnapshot = true;
	}

	/// <summary>The theme provider chain of the started Sphere10 Framework, which the modules of the process composed.</summary>
	public static IThemeProvider FrameworkThemes
		=> (Sphere10Framework.Instance.IsStarted ? Sphere10Framework.Instance.ServiceProvider.GetService<IThemeProvider>() : null)
			?? throw new InvalidOperationException("Themes come from the started Sphere10 Framework: start it with the VisualRenderer module, or pass the theme providers.");

	/// <summary>
	/// Freezes override files so renders and themed fragments can share a consistent view. The files of a theme are read when a session first
	/// asks for the theme, so a render reads only the themes its pages select, and they stay as read for the lifetime of the snapshot.
	/// </summary>
	public ThemeCatalog CreateSnapshot() {
		if (_isSnapshot)
			return this;
		try {
			if (_directory is null || !Directory.Exists(_directory) || !Directory.EnumerateFileSystemEntries(_directory).Any())
				return _providedSnapshot.Value;
		} catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
			throw new ThemeException($"Unable to snapshot theme overrides: {error.Message}", error);
		}
		return new ThemeCatalog(_themes, _directory);
	}

	/// <summary>Whether a theme of this name is in the override directory or a theme provider.</summary>
	/// <param name="name">The theme's name.</param>
	public bool Contains(string name) {
		if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.IndexOfAny(['/', '\\', ':', '\0']) >= 0)
			return false;
		return Snapshot(name).Count > 0;
	}

	/// <summary>Reads the selected themes, in their order, for the pages of one environment, mode and hosting.</summary>
	public ThemeSession CreateSession(
		IReadOnlyList<string> themes,
		RenderEnvironment environment,
		RenderMode mode,
		string assetBaseUrl = null,
		ThemeHosting hosting = ThemeHosting.Cdn
	) {
		// Validate the selection.
		if (!Enum.IsDefined(environment))
			throw new ArgumentOutOfRangeException(nameof(environment));
		if (!Enum.IsDefined(mode))
			throw new ArgumentOutOfRangeException(nameof(mode));
		if (!Enum.IsDefined(hosting))
			throw new ArgumentOutOfRangeException(nameof(hosting));
		var selected = themes is { Count: > 0 } ? themes.Distinct(StringComparer.Ordinal).ToArray() : ["default"];
		foreach (var name in selected)
			ValidateThemeName(name);

		// Only a snapshot can reuse a session, because the files of an override directory may change.
		if (!_isSnapshot)
			return _directory is null
				? _providedSnapshot.Value.CreateSession(selected, environment, mode, assetBaseUrl, hosting)
				: BuildSession(selected, environment, mode, assetBaseUrl, hosting);
		var key = new SessionKey(string.Join("\0", selected), environment, mode, assetBaseUrl ?? string.Empty, hosting);
		if (!_sessions.TryGetValue(key, out var session))
			using (_sessions.EnterWriteScope())
				if (!_sessions.TryGetValue(key, out session))
					_sessions.Add(key, session = new Lazy<ThemeSession>(() => BuildSession(selected, environment, mode, assetBaseUrl, hosting)));

		// The first caller builds the session outside the scope, and the others wait for it
		return session.Value;
	}

	private ThemeSession BuildSession(IReadOnlyList<string> selected, RenderEnvironment environment, RenderMode mode, string assetBaseUrl, ThemeHosting hosting) {
		var loaded = new Dictionary<string, Definition>(StringComparer.Ordinal);
		var visiting = new List<string>();
		var definitions = selected.Distinct(StringComparer.Ordinal).Select(Load).ToArray();
		var tokens = new Dictionary<string, object>(StringComparer.Ordinal);
		var effectiveFiles = new Dictionary<string, ThemeFile>(StringComparer.Ordinal);
		var owners = new Dictionary<string, Definition>(StringComparer.Ordinal);
		// Legacy theme layering inherits the first theme, then overlays only each later theme's own definitions.
		for (var index = 0; index < definitions.Length; index++)
			Apply(definitions[index], index == 0);

		// Bundle the full effective asset trees, including scripts' dynamically loaded modules/fonts.
		// A site that serves its own theme files has a bundle per theme instead, laid out as at the theme's online URL. The effective
		// trees of its pages would each repeat the files they have in common.
		var usesOnlineUrls = environment == RenderEnvironment.Online && hosting == ThemeHosting.Cdn;
		var bundles = new Dictionary<string, AssetBundle>(StringComparer.Ordinal);
		if (environment == RenderEnvironment.Online && hosting == ThemeHosting.Local) {
			foreach (var owner in owners.Values.DistinctBy(owner => owner.Name))
				bundles.Add(owner.Name, CreateBundle(owner.Files));
		} else {
			var effectiveBundle = CreateBundle(effectiveFiles);
			foreach (var owner in owners.Values.DistinctBy(owner => owner.Name))
				bundles.Add(owner.Name, effectiveBundle);
		}

		// Emit the bundles the page loads files from. Themes with equal files have one bundle.
		var resultAssets = bundles.Values
			.DistinctBy(bundle => bundle.Path)
			.Where(bundle => !usesOnlineUrls || bundle.Assets.Any(item => string.IsNullOrWhiteSpace(owners[item.Key].OnlineUrl)))
			.SelectMany(bundle => bundle.Assets.Select(item => new RenderAsset(bundle.Path + "/" + item.Key, ContentType(item.Key), item.Value.Bytes)))
			.ToList();

		// Address each file, and keep the text of those that templates include.
		foreach (var (pathValue, fileValue) in effectiveFiles) {
			var owner = owners[pathValue];
			// Online URLs are configured by the owning theme, independently of where its files were loaded.
			tokens["theme://" + pathValue] = usesOnlineUrls && !string.IsNullOrWhiteSpace(owner.OnlineUrl)
				? owner.OnlineUrl.TrimEnd('/') + "/" + EscapePath(pathValue)
				: JoinUrl(assetBaseUrl, bundles[owner.Name].Path + "/" + pathValue);
			if (IsText(pathValue))
				tokens["include://" + pathValue] = Encoding.UTF8.GetString(fileValue.Bytes).TrimStart('\uFEFF');
		}
		tokens["render_mode"] = mode == RenderMode.Editable ? "editable" : "readonly";
		return new ThemeSession(new ReadOnlyDictionary<string, object>(tokens), resultAssets.AsReadOnly(), environment, mode, definitions.Any(item => item.SuppressFormatting));

		void Apply(Definition definitionValue, bool includeBase) {
			if (includeBase && definitionValue.Base is not null)
				Apply(definitionValue.Base, true);
			foreach (var tokenValue in definitionValue.Tokens)
				tokens[tokenValue.Key] = environment == RenderEnvironment.Offline ? tokenValue.Value.Offline : tokenValue.Value.Online;
			foreach (var fileValue in definitionValue.Files) {
				effectiveFiles[fileValue.Key] = fileValue.Value;
				owners[fileValue.Key] = definitionValue;
			}
		}

		Definition Load(string name) {
			ValidateThemeName(name);
			if (loaded.TryGetValue(name, out var existing))
				return existing;
			if (visiting.Contains(name, StringComparer.Ordinal))
				throw new ThemeException("Cyclic theme inheritance: " + string.Join(" -> ", visiting.Append(name)));
			visiting.Add(name);
			try {
				var files = Snapshot(name);
				if (!files.TryGetValue(".config.json", out var config))
					throw new ThemeException($"Theme '{name}' has no .config.json in the override directory or any theme provider.");
				using var json = JsonDocument.Parse(Encoding.UTF8.GetString(config.Bytes).TrimStart('\uFEFF'), new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
				var root = json.RootElement;
				if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out var type) || type.GetString() != "html")
					throw new ThemeException($"Theme '{name}' must have a .config.json with type 'html'.");
				var baseName = root.TryGetProperty("base", out var baseNode) ? baseNode.GetString() : null;
				var baseTheme = string.IsNullOrWhiteSpace(baseName) ? null : Load(baseName);
				var online = root.TryGetProperty("online_url", out var onlineNode) ? onlineNode.GetString() : null;
				var traits = root.TryGetProperty("traits", out var traitNode) ? traitNode.ToString() : "";
				var themeTokens = new Dictionary<string, Token>(StringComparer.Ordinal);
				if (root.TryGetProperty("tokens", out var tokenNode)) {
					if (tokenNode.ValueKind != JsonValueKind.Object)
						throw new ThemeException($"Theme '{name}' tokens must be an object.");
					foreach (var tokenValue in tokenNode.EnumerateObject()) {
						if (tokenValue.Name.StartsWith("include://", StringComparison.Ordinal) || tokenValue.Name.StartsWith("theme://", StringComparison.Ordinal))
							throw new ThemeException($"Theme '{name}' token '{tokenValue.Name}' uses a reserved file-token prefix.");
						if (tokenValue.Value.ValueKind != JsonValueKind.Object)
							throw new ThemeException($"Theme '{name}' token '{tokenValue.Name}' must specify offline/online values.");
						themeTokens.Add(tokenValue.Name, new Token(Value(tokenValue.Value, "offline"), Value(tokenValue.Value, "online")));
					}
				}
				var definitionValue = new Definition(name, baseTheme, files, themeTokens,
					string.IsNullOrEmpty(online) ? baseTheme?.OnlineUrl : online,
					traits.Contains("suppress_formatting", StringComparison.OrdinalIgnoreCase) || baseTheme?.SuppressFormatting == true);
				loaded.Add(name, definitionValue);
				return definitionValue;
			} catch (ThemeException) { throw; } catch (Exception error) when (error is JsonException or InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException) {
				throw new ThemeException($"Unable to read theme '{name}': {error.Message}", error);
			} finally { visiting.RemoveAt(visiting.Count - 1); }
		}
	}

	private Dictionary<string, ThemeFile> Snapshot(string name) {
		// The chain supplies the theme, and the site's own files replace or add files of the same theme.
		var result = (_themes.ReadTheme(name) ?? new Dictionary<string, byte[]>())
			.ToDictionary(item => item.Key, item => new ThemeFile(item.Value), StringComparer.Ordinal);
		IReadOnlyDictionary<string, byte[]> overrides;
		if (_isSnapshot) {
			// A snapshot reads the files of a theme once, outside the scope, and its other sessions wait for them
			if (!_frozenOverrides.TryGetValue(name, out var frozen))
				using (_frozenOverrides.EnterWriteScope())
					if (!_frozenOverrides.TryGetValue(name, out frozen))
						_frozenOverrides.Add(name, frozen = new Lazy<IReadOnlyDictionary<string, byte[]>>(() => ReadOverrides(name)));
			overrides = frozen.Value;
		} else
			overrides = ReadOverrides(name);
		foreach (var (relative, bytes) in overrides)
			result[relative] = new ThemeFile(bytes);
		return result;
	}

	// Reads the site's own files of one theme. All of them are read at once, so a session never follows a future mutable physical file.
	private IReadOnlyDictionary<string, byte[]> ReadOverrides(string name) {
		var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
		var folder = _directory is null ? null : Path.Combine(_directory, name);
		if (folder is null || !Directory.Exists(folder))
			return files;
		foreach (var fileValue in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
			files[Path.GetRelativePath(folder, fileValue).Replace('\\', '/')] = System.IO.File.ReadAllBytes(fileValue);
		return files;
	}

	// The hash covers both paths and bytes, so independent documents cannot overwrite each other.
	private static AssetBundle CreateBundle(IReadOnlyDictionary<string, ThemeFile> files) {
		// Hash the assets in an order that does not depend on the selection.
		var assets = files.Where(item => IsAsset(item.Key)).OrderBy(item => item.Key, StringComparer.Ordinal).ToArray();
		using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		var sizeBytes = new byte[8];
		foreach (var asset in assets) {
			hasher.AppendData(Encoding.UTF8.GetBytes(asset.Key));
			hasher.AppendData([0]);
			BinaryPrimitives.WriteInt64LittleEndian(sizeBytes, asset.Value.Bytes.LongLength);
			hasher.AppendData(sizeBytes);
			hasher.AppendData(asset.Value.Bytes);
		}
		return new AssetBundle("assets/" + Convert.ToHexString(hasher.GetHashAndReset()).ToLowerInvariant(), assets);
	}

	private static object Value(JsonElement tokenValue, string property) {
		if (!tokenValue.TryGetProperty(property, out var value))
			return "";
		return value.ValueKind switch {
			JsonValueKind.String => value.GetString() ?? "",
			JsonValueKind.Number when value.TryGetInt64(out var integer) => integer,
			JsonValueKind.Number => value.GetDouble(),
			JsonValueKind.True => true,
			JsonValueKind.False => false,
			JsonValueKind.Null => "",
			_ => value.GetRawText()
		};
	}

	private static void ValidateThemeName(string name) {
		if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.IndexOfAny(['/', '\\', ':', '\0']) >= 0)
			throw new ThemeException($"Invalid theme name '{name}'. A theme name must be a single directory name.");
	}

	private static bool IsAsset(string pathValue) => pathValue.StartsWith("resources/", StringComparison.Ordinal) ||
				(!pathValue.EndsWith(".html", StringComparison.OrdinalIgnoreCase) && !pathValue.EndsWith(".inc", StringComparison.OrdinalIgnoreCase) && pathValue != ".config.json");

	private static bool IsText(string pathValue) => Path.GetExtension(pathValue).ToLowerInvariant() is ".html" or ".inc" or ".css" or ".js" or ".json" or ".txt" or ".md" or ".svg";

	private static string JoinUrl(string root, string relative) => string.IsNullOrEmpty(root) ? EscapePath(relative) : root.TrimEnd('/') + "/" + EscapePath(relative);

	private static string EscapePath(string pathValue) => string.Join("/", pathValue.Split('/').Select(Uri.EscapeDataString));

	private static string ContentType(string pathValue) => Path.GetExtension(pathValue).ToLowerInvariant() switch {
		".css" => "text/css",
		".js" => "text/javascript",
		".html" => "text/html",
		".json" or ".map" => "application/json",
		".svg" => "image/svg+xml",
		".png" => "image/png",
		".jpg" or ".jpeg" => "image/jpeg",
		".gif" => "image/gif",
		".woff" => "font/woff",
		".woff2" => "font/woff2",
		".ttf" => "font/ttf",
		".ico" => "image/x-icon",
		".txt" or ".md" => "text/plain",
		_ => "application/octet-stream"
	};

	private sealed record SessionKey(string Themes, RenderEnvironment Environment, RenderMode Mode, string AssetBaseUrl, ThemeHosting Hosting);

	private sealed record AssetBundle(string Path, KeyValuePair<string, ThemeFile>[] Assets);

	private sealed record ThemeFile(byte[] Bytes);

	private sealed record Token(object Offline, object Online);

	private sealed record Definition(string Name, Definition Base, Dictionary<string, ThemeFile> Files, Dictionary<string, Token> Tokens, string OnlineUrl, bool SuppressFormatting);
}

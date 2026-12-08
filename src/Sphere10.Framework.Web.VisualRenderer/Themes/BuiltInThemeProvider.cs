// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// The renderer's own themes, read from the archive that the build embeds in this assembly. The renderer's module registers it as the last
/// link of the chain, so a product's themes are asked first.
/// </summary>
/// <remarks>Each read opens the archive afresh, so nothing is expanded or held in memory between reads.</remarks>
public sealed class BuiltInThemeProvider : ThemeProviderBase {

	private const string ArchiveResourceName = "Sphere10.Framework.Web.VisualRenderer.Themes.zip";

	/// <summary>Creates the link that answers with the built-in themes and passes every other name to <paramref name="next"/>.</summary>
	public BuiltInThemeProvider(IThemeProvider next = null)
		: base(next) {
	}

	/// <summary>Reads the entries of the archive below the theme's folder, or returns null when the archive has no such theme.</summary>
	protected override IReadOnlyDictionary<string, byte[]> ReadOwnTheme(string name) {
		// Read every file of the theme now; the archive is closed again before the files are used.
		var prefix = name + "/";
		var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
		using var archive = OpenArchive();
		foreach (var entry in archive.Entries.Where(entry => entry.Name.Length > 0 && entry.FullName.StartsWith(prefix, StringComparison.Ordinal))) {
			using var source = entry.Open();
			using var buffer = new MemoryStream();
			source.CopyTo(buffer);
			files.Add(entry.FullName[prefix.Length..], buffer.ToArray());
		}
		return files.Count == 0 ? null : new ReadOnlyDictionary<string, byte[]>(files);
	}

	/// <summary>Names the top folders of the archive, which are its themes.</summary>
	protected override IEnumerable<string> GetOwnThemeNames() {
		// A theme is the first segment of a file's path.
		using var archive = OpenArchive();
		return archive.Entries
			.Where(entry => entry.Name.Length > 0 && entry.FullName.Contains('/'))
			.Select(entry => entry.FullName[..entry.FullName.IndexOf('/')])
			.Distinct(StringComparer.Ordinal)
			.ToArray();
	}

	// Opens an independent read-only view of the embedded archive. The caller disposes it.
	private static ZipArchive OpenArchive() {
		var stream = typeof(BuiltInThemeProvider).Assembly.GetManifestResourceStream(ArchiveResourceName)
			?? throw new InvalidOperationException("The embedded theme archive is missing.");
		try {
			return new ZipArchive(stream, ZipArchiveMode.Read);
		} catch {
			stream.Dispose();
			throw;
		}
	}
}

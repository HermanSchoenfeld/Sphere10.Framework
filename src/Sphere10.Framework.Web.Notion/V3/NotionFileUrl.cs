// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Text.RegularExpressions;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// Recognises the addresses of files that Notion hosts. Such an address is either temporary, signed for a short time, or a stable
/// source that Notion signs on request. Signing needs the stable source.
/// </summary>
public static partial class NotionFileUrl {

	/// <summary>The scheme of a stable source: <c>attachment:</c>, then the file's ID, a colon and its name.</summary>
	public const string AttachmentScheme = "attachment:";

	private const string ImageCdnHost = "img.notionusercontent.com";

	/// <summary>Whether a host is Notion's own site, under either of its domains.</summary>
	/// <param name="host">The host of an address.</param>
	public static bool IsNotionHost(string host) {
		// The site and any of its subdomains count.
		Guard.ArgumentNotNull(host, nameof(host));
		var name = host.ToLowerInvariant();
		return name is "notion.so" or "notion.com" || name.EndsWith(".notion.so", StringComparison.Ordinal) || name.EndsWith(".notion.com", StringComparison.Ordinal);
	}

	/// <summary>
	/// The stable source of a file that Notion hosts, which <see cref="NotionClient.GetSignedFileUrlsAsync"/> accepts. Null for an
	/// address of anything else, such as an image on another site.
	/// </summary>
	/// <param name="url">A stable source, a temporary signed address, or an address of Notion's image proxy that wraps either.</param>
	public static string GetStableSource(string url) {
		// A stable source is returned as it is, and anything that is no address is none.
		if (string.IsNullOrEmpty(url))
			return null;
		if (url.StartsWith(AttachmentScheme, StringComparison.Ordinal))
			return url;
		if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https"))
			return null;
		var host = address.Host.ToLowerInvariant();

		// A current file address holds the file's ID and name in its path.
		if (host is "file.notion.com" or "file.notion.so") {
			var file = FileHostPath().Match(address.AbsolutePath);
			if (file.Success)
				return $"{AttachmentScheme}{Uri.UnescapeDataString(file.Groups[1].Value)}:{Uri.UnescapeDataString(file.Groups[2].Value)}";
		}

		// An address of the image network holds the bucket, workspace, file ID and name in one escaped segment.
		if (host == ImageCdnHost) {
			var image = ImageCdnPath().Match(address.AbsolutePath);
			var parts = image.Success ? Uri.UnescapeDataString(image.Groups[1].Value).Split('/') : [];
			var name = parts.Length >= 4 ? string.Join('/', parts[3..]) : string.Empty;
			if (name.Length > 0 && parts[0].StartsWith("prod-files-secure", StringComparison.Ordinal) && parts[1].Length > 0 && parts[2].Length > 0)
				return $"{AttachmentScheme}{parts[2]}:{name}";
		}

		// An older file address is stable once its signature is cut off.
		if (host == "secure.notion-static.com" || host.StartsWith("prod-files-secure.", StringComparison.Ordinal) ||
			(host.EndsWith(".amazonaws.com", StringComparison.Ordinal) && address.AbsolutePath.StartsWith("/secure.notion-static.com/", StringComparison.Ordinal)))
			return address.GetLeftPart(UriPartial.Path);

		// Notion's image proxy wraps the address of the file it serves.
		if (IsNotionHost(host) && address.AbsolutePath.StartsWith("/image/", StringComparison.Ordinal)) {
			var wrapped = Uri.UnescapeDataString(address.AbsolutePath["/image/".Length..]);
			if (wrapped != url)
				return GetStableSource(wrapped);
		}
		return null;
	}

	[GeneratedRegex(@"^/f/f/[^/]+/([^/]+)/(.+)$")]
	private static partial Regex FileHostPath();

	[GeneratedRegex(@"^/s3/([^/]+)/size(?:/|$)")]
	private static partial Regex ImageCdnPath();
}

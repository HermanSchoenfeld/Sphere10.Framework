// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Text.RegularExpressions;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// Converts between the forms of a Notion ID. The private API takes IDs with dashes, <c>xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx</c>,
/// while the address of a page ends in the same 32 hex digits without them.
/// </summary>
public static partial class NotionId {

	/// <summary>The dashed ID that a text contains: a bare ID in either form, or the address of a page. Null when the text has none.</summary>
	/// <param name="idOrUrl">An ID with or without dashes, or an address that ends in one.</param>
	public static string Parse(string idOrUrl) {
		// An address may carry a query, which never holds the ID of the page.
		if (string.IsNullOrEmpty(idOrUrl))
			return null;
		var text = idOrUrl.Split('?')[0];

		// The compact form is tried first, since the address of a page ends in it.
		var compact = CompactPattern().Match(text);
		if (compact.Success)
			return ToUuid(compact.Groups[1].Value);
		var dashed = DashedPattern().Match(text);
		return dashed.Success ? dashed.Groups[1].Value : null;
	}

	/// <summary>The dashed form of an ID of 32 hex digits.</summary>
	/// <param name="compactId">The ID without dashes.</param>
	public static string ToUuid(string compactId) {
		// The digits are grouped 8-4-4-4-12.
		Guard.ArgumentNotNull(compactId, nameof(compactId));
		Guard.Argument(compactId.Length == 32, nameof(compactId), "An ID without dashes has 32 digits");
		return $"{compactId[..8]}-{compactId[8..12]}-{compactId[12..16]}-{compactId[16..20]}-{compactId[20..]}";
	}

	/// <summary>The form of an ID without dashes, as the address of a page ends in.</summary>
	/// <param name="uuid">The ID with dashes.</param>
	public static string ToCompact(string uuid) {
		// Only the dashes go.
		Guard.ArgumentNotNull(uuid, nameof(uuid));
		return uuid.Replace("-", string.Empty);
	}

	[GeneratedRegex(@"\b([\da-f]{32})\b")]
	private static partial Regex CompactPattern();

	[GeneratedRegex(@"\b([\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12})\b")]
	private static partial Regex DashedPattern();
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// Limits the file uploaded for a photo, video or attachment field by its type and its size. It is checked against the upload that
/// arrives with a submission, so a field that keeps an earlier file passes.
/// </summary>
public class FormFileRule : FormRule {

	/// <summary>
	/// The files accepted, written as a browser's <c>accept</c> attribute. Each comma-separated entry is an extension such as
	/// <c>.pdf</c>, a media type such as <c>application/pdf</c> or a family of them such as <c>image/*</c>. Null accepts any file.
	/// </summary>
	[XmlAttribute("accept")]
	[JsonProperty("accept", NullValueHandling = NullValueHandling.Ignore)]
	public string Accept { get; set; }

	/// <summary>The largest file accepted, as a number of bytes or with a unit of KB, MB or GB, such as <c>5MB</c>. Null sets no limit.</summary>
	[XmlAttribute("maxSize")]
	[JsonProperty("maxSize", NullValueHandling = NullValueHandling.Ignore)]
	public string MaxSize { get; set; }

	/// <summary>Reads a file size written as a number of bytes or with a unit of KB, MB or GB, in steps of 1024.</summary>
	/// <param name="text">The text, such as <c>500KB</c> or <c>1.5 GB</c>.</param>
	/// <param name="bytes">The size in bytes.</param>
	public static bool TryParseSize(string text, out long bytes) {
		// Split the number from its optional unit.
		bytes = 0;
		var match = Regex.Match(text ?? string.Empty, @"^\s*(\d+(?:\.\d+)?)\s*(B|KB|MB|GB)?\s*$", RegexOptions.IgnoreCase);
		if (!match.Success)
			return false;

		// Scale the number by the unit.
		var scale = match.Groups[2].Value.ToUpperInvariant() switch {
			"KB" => 1L << 10,
			"MB" => 1L << 20,
			"GB" => 1L << 30,
			_ => 1L
		};
		bytes = (long)(decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) * scale);
		return true;
	}

	/// <inheritdoc />
	public override bool IsSatisfiedBy(FormRuleContext context) {
		// Without a new upload there is nothing to check.
		var upload = context.Upload;
		if (upload == null)
			return true;

		// The file's name or media type has to match one entry of the accepted list.
		var accepted = (Accept ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		var contentType = upload.ContentType ?? string.Empty;
		var typeAccepted = accepted.Length == 0 || accepted.Any(entry =>
			entry.StartsWith('.') ? (upload.FileName ?? string.Empty).EndsWith(entry, StringComparison.OrdinalIgnoreCase) :
			entry.EndsWith("/*") ? contentType.StartsWith(entry[..^1], StringComparison.OrdinalIgnoreCase) :
			contentType.Equals(entry, StringComparison.OrdinalIgnoreCase)
		);

		// The file may not be larger than the limit.
		return typeAccepted && (!TryParseSize(MaxSize, out var maxBytes) || upload.Length <= maxBytes);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(FormMessages messages)
		=> string.IsNullOrEmpty(MaxSize) ? messages.FileAccept :
			string.IsNullOrEmpty(Accept) ? messages.FileMaxSize :
			messages.FileAcceptAndMaxSize;

	/// <inheritdoc />
	public override string ResolveToken(string token, FormRuleContext context)
		=> token switch {
			FormMessages.AcceptToken => DescribeAccept(Accept),
			FormMessages.MaxSizeToken => TryParseSize(MaxSize, out var maxBytes) ? Tools.Memory.GetBytesReadable(maxBytes).ToUpperInvariant() : MaxSize,
			_ => null
		};

	/// <summary>
	/// Writes an <c>accept</c> list for reading, such as <c>an image</c> for <c>image/*</c> and <c>a .pdf or .docx file</c> for
	/// <c>.pdf, .docx</c>. A family of media types is named, and the extensions and media types together make one kind of file.
	/// </summary>
	/// <param name="accept">The list, written as a browser's <c>accept</c> attribute.</param>
	public static string DescribeAccept(string accept) {
		// Each family is a kind of its own, and the remaining entries share one.
		var entries = (accept ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		var kinds = entries.Where(entry => entry.EndsWith("/*")).Select(entry => entry[..^2].ToLowerInvariant() switch {
			"image" => "an image",
			"video" => "a video",
			"audio" => "an audio file",
			var family => $"a {family} file"
		}).ToList();
		var types = entries.Where(entry => !entry.EndsWith("/*")).ToArray();
		if (types.Length > 0)
			kinds.Add($"a {JoinChoices(types)} file");
		return JoinChoices(kinds);

		// Joins choices as a sentence does, with the last one after "or".
		static string JoinChoices(IReadOnlyList<string> choices)
			=> choices.Count < 2 ? string.Concat(choices) : string.Join(", ", choices.Take(choices.Count - 1)) + " or " + choices[^1];
	}

	/// <inheritdoc />
	public override string GetDefinitionError()
		=> string.IsNullOrEmpty(Accept) && string.IsNullOrEmpty(MaxSize) ? "A File rule has neither accept nor maxSize" :
			!string.IsNullOrEmpty(MaxSize) && !TryParseSize(MaxSize, out _) ? $"The File rule's maxSize '{MaxSize}' is not a size such as 5MB" :
			null;
}

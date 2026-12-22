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
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The meaning of a <see cref="FileRule"/>: an uploaded file is of an accepted kind and no larger than the limit.</summary>
public sealed class FileRuleChecker : RuleCheckerBase<FileRule> {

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
	public override bool IsSatisfiedBy(FileRule rule, FormRuleContext context) {
		// Without a new upload there is nothing to check.
		var upload = context.Upload;
		if (upload == null)
			return true;
		// The file's name or media type has to match one entry of the accepted list.
		var accepted = (rule.Accept ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		var contentType = upload.ContentType ?? string.Empty;
		var typeAccepted = accepted.Length == 0 || accepted.Any(entry =>
			entry.StartsWith('.') ? (upload.FileName ?? string.Empty).EndsWith(entry, StringComparison.OrdinalIgnoreCase) :
			entry.EndsWith("/*") ? contentType.StartsWith(entry[..^1], StringComparison.OrdinalIgnoreCase) :
			contentType.Equals(entry, StringComparison.OrdinalIgnoreCase)
		);
		// The file may not be larger than the limit.
		return typeAccepted && (!TryParseSize(rule.MaxSize, out var maxBytes) || upload.Length <= maxBytes);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(FileRule rule, FormMessages messages)
		=> string.IsNullOrEmpty(rule.MaxSize) ? messages.FileAccept :
			string.IsNullOrEmpty(rule.Accept) ? messages.FileMaxSize :
			messages.FileAcceptAndMaxSize;

	/// <inheritdoc />
	public override string ResolveToken(FileRule rule, string token, FormRuleContext context)
		=> token switch {
			FormMessages.AcceptToken => DescribeAccept(rule.Accept),
			FormMessages.MaxSizeToken => TryParseSize(rule.MaxSize, out var maxBytes) ? Tools.Memory.GetBytesReadable(maxBytes).ToUpperInvariant() : rule.MaxSize,
			_ => null
		};

	/// <inheritdoc />
	public override string GetDefinitionError(FileRule rule)
		=> string.IsNullOrEmpty(rule.Accept) && string.IsNullOrEmpty(rule.MaxSize) ? "A File rule has neither accept nor maxSize" :
			!string.IsNullOrEmpty(rule.MaxSize) && !TryParseSize(rule.MaxSize, out _) ? $"The File rule's maxSize '{rule.MaxSize}' is not a size such as 5MB" :
			null;
}
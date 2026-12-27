// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Reads what the forms script of a rendered page posts when a person sends a form. A form without files posts JSON whose
/// <c>values</c> member holds the value of each field. A form with files posts <c>multipart/form-data</c>: a part named
/// <c>payload</c> with that JSON, and a part for each file under the identifier of its field.
/// </summary>
public static class FormPostReader {
	private const string JsonContentType = "application/json";
	private const string MultipartContentType = "multipart/form-data";
	private const string PayloadPart = "payload";
	private static readonly byte[] LineBreak = "\r\n"u8.ToArray();
	private static readonly byte[] HeaderEnd = "\r\n\r\n"u8.ToArray();

	/// <summary>Reads a post as the sending of a form.</summary>
	/// <param name="post">What the page posted.</param>
	/// <param name="request">
	/// The values by field identifier and the files, each with the identifier of its field, its name, its content type and a stream over
	/// its bytes in the post. The form's name and the moment it was drawn are the caller's to add. Null when the post is not a form's.
	/// </param>
	/// <returns>False for another content type, for content that does not read, and for a post without the values.</returns>
	public static bool TryRead(VisualRendererPost post, out FormSubmitRequest request) {
		// The content type decides how the values travel
		Guard.ArgumentNotNull(post, nameof(post));
		request = null;
		if (post.ContentType == null || !MediaTypeHeaderValue.TryParse(post.ContentType, out var contentType))
			return false;
		if (string.Equals(contentType.MediaType, JsonContentType, StringComparison.OrdinalIgnoreCase)) {
			if (!TryReadValues(post.Content, out var values))
				return false;
			request = new FormSubmitRequest { Values = values };
			return true;
		}
		if (!string.Equals(contentType.MediaType, MultipartContentType, StringComparison.OrdinalIgnoreCase))
			return false;

		// A multipart post names the line that separates its parts
		var boundary = default(string);
		foreach (var parameter in contentType.Parameters)
			if (string.Equals(parameter.Name, "boundary", StringComparison.OrdinalIgnoreCase))
				boundary = parameter.Value?.Trim('"');
		if (string.IsNullOrEmpty(boundary))
			return false;

		// The payload part holds the values, and every part with a file name is a file
		FormValues read = null;
		var files = new List<FormFileUpload>();
		foreach (var part in SplitParts(post.Content, Encoding.ASCII.GetBytes("--" + boundary))) {
			if (!TryReadPart(part, out var name, out var fileName, out var partType, out var body))
				return false;
			if (fileName is { Length: 0 } && body.IsEmpty)
				// A file field that was left empty
				continue;
			if (fileName != null)
				files.Add(new FormFileUpload { FieldName = name, FileName = fileName, ContentType = partType, Length = body.Length, Content = ToStream(body) });
			else if (name == PayloadPart && !TryReadValues(body, out read))
				return false;
		}
		if (read == null)
			return false;
		request = new FormSubmitRequest { Values = read, Files = files.ToArray() };
		return true;
	}

	// Reads the values member of the posted JSON. Every value becomes text, as the forms library keeps values.
	private static bool TryReadValues(ReadOnlyMemory<byte> json, out FormValues values) {
		values = null;
		try {
			using var document = JsonDocument.Parse(json);
			if (document.RootElement.ValueKind != JsonValueKind.Object
				|| !document.RootElement.TryGetProperty("values", out var posted)
				|| posted.ValueKind != JsonValueKind.Object)
				return false;
			var read = new FormValues();
			foreach (var value in posted.EnumerateObject())
				read[value.Name] = value.Value.ValueKind switch {
					JsonValueKind.String => value.Value.GetString(),
					JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
					_ => value.Value.GetRawText()
				};
			values = read;
			return true;
		} catch (JsonException) {
			return false;
		}
	}

	// The parts between the boundary lines, each without the line break that ends it. What precedes the first line and follows the last
	// is not a part. A boundary line starts the content or follows a line break, so the boundary's text inside a line is content.
	private static List<ReadOnlyMemory<byte>> SplitParts(ReadOnlyMemory<byte> content, byte[] boundary) {
		var parts = new List<ReadOnlyMemory<byte>>();
		byte[] line = [.. LineBreak, .. boundary];
		var from = content.Span.StartsWith(boundary) ? 0 : content.Span.IndexOf(line) is var found and >= 0 ? found + LineBreak.Length : -1;
		while (from >= 0) {
			// The last boundary line ends with two dashes
			var start = from + boundary.Length;
			var rest = content.Span[start..];
			if (rest.StartsWith("--"u8))
				break;
			var next = rest.IndexOf(line);
			if (next < 0)
				break;

			// A part starts after the line break of its boundary line and ends before the line break of the next
			var part = content.Slice(start, next);
			if (part.Span.StartsWith(LineBreak))
				part = part[LineBreak.Length..];
			parts.Add(part);
			from = start + next + LineBreak.Length;
		}
		return parts;
	}

	// Reads the name, the file name and the content type from a part's header lines, and what follows the empty line as its body.
	private static bool TryReadPart(ReadOnlyMemory<byte> part, out string name, out string fileName, out string contentType, out ReadOnlyMemory<byte> body) {
		name = fileName = contentType = null;
		body = default;
		var end = part.Span.IndexOf(HeaderEnd);
		if (end < 0)
			return false;
		body = part[(end + HeaderEnd.Length)..];
		foreach (var line in Encoding.UTF8.GetString(part.Span[..end]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries)) {
			var colon = line.IndexOf(':');
			if (colon < 0)
				continue;
			var header = line[..colon].Trim();
			var value = line[(colon + 1)..].Trim();
			if (header.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
				contentType = value;
			else if (header.Equals("Content-Disposition", StringComparison.OrdinalIgnoreCase)) {
				name = ReadParameter(value, "name");
				fileName = ReadParameter(value, "filename");
			}
		}
		return name != null;
	}

	// The value of a quoted parameter of a header, as a browser writes it: name="value", with a quote inside written as \" or %22 and
	// a line break as %0D%0A. A browser writes a percent sign as it is, so a name that holds one of those three texts reads as the
	// character, which the format cannot tell apart.
	private static string ReadParameter(string header, string parameter) {
		var search = 0;
		while (true) {
			// The parameter starts the header's next piece, so that "name" is not found inside "filename"
			var at = header.IndexOf(parameter + "=\"", search, StringComparison.OrdinalIgnoreCase);
			if (at < 0)
				return null;
			if (at == 0 || header[at - 1] is ';' or ' ') {
				var value = new StringBuilder();
				for (var index = at + parameter.Length + 2; index < header.Length; index++) {
					if (header[index] == '\\' && index + 1 < header.Length && header[index + 1] == '"') {
						value.Append('"');
						index++;
					} else if (header[index] == '"')
						return value.Replace("%22", "\"").Replace("%0D", "\r").Replace("%0A", "\n").ToString();
					else
						value.Append(header[index]);
				}
				return null;
			}
			search = at + 1;
		}
	}

	// A stream over bytes of the post, without copying them when they are an array's.
	private static Stream ToStream(ReadOnlyMemory<byte> bytes)
		=> MemoryMarshal.TryGetArray(bytes, out var array)
			? new MemoryStream(array.Array, array.Offset, array.Count, false)
			: new MemoryStream(bytes.ToArray(), false);
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using System.IO;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// The checks of a <see cref="SignatureBox"/>. A stored value is the key, a GUID, that the receiver stored the drawing under. A drawing
/// that arrives is a PNG image of at most <see cref="SignatureBox.MaxWidth"/> by <see cref="SignatureBox.MaxHeight"/> pixels whose pixels
/// are not all the same, and the value the page posts with it is the moment the drawing was finished.
/// </summary>
public sealed class SignatureBoxChecker : FieldCheckerBase<SignatureBox> {

	/// <summary>The format a signature's moment is written in for reading, such as <c>24 Dec 2026 05:30:12 UTC</c>.</summary>
	public const string ReadingFormat = "d MMM yyyy HH:mm:ss 'UTC'";

	/// <summary>The most bytes of an upload read as a signature. A longer upload is not a drawing, whatever limit its field sets.</summary>
	public const int MaxReadBytes = 16 << 20;

	/// <inheritdoc />
	public override bool IsWellFormed(SignatureBox field, string value) => Guid.TryParse(value, out _);

	/// <inheritdoc />
	public override string GetInvalidMessage(SignatureBox field, FormMessages messages) => messages.InvalidSignature;

	/// <summary>A signature as a visitor reads it: <c>Signed</c> and its moment when the value is one, else <c>Signed</c>.</summary>
	/// <param name="field">The field.</param>
	/// <param name="text">The value, a moment the page posted or the key of a stored drawing.</param>
	public override string FormatForReading(SignatureBox field, string text)
		=> string.IsNullOrWhiteSpace(text) ? text :
			TryParseMoment(text, out var moment) ? DescribeSigned(moment) :
			"Signed";

	/// <summary>
	/// A signature as it reads to someone: <c>Signed</c> and its moment. Without a zone the moment is stated in UTC, such as
	/// <c>Signed 24 Dec 2026 05:30:12 UTC</c>, which is what a server that does not know its reader can say. A host that knows the
	/// reader's zone gives it, and the moment is stated in that zone with the zone's offset at that moment, such as
	/// <c>Signed 24 Dec 2026 15:30:12 UTC+10:00</c>. A moment that the zone would carry past either end of the calendar is stated in UTC.
	/// </summary>
	/// <param name="signedUtc">When it was signed, in universal time, or null when that is not known, which reads as <c>Signed</c>.</param>
	/// <param name="zone">The reader's zone, or null for UTC.</param>
	public static string DescribeSigned(DateTime? signedUtc, TimeZoneInfo zone = null) {
		if (signedUtc is not { } signed)
			return "Signed";
		var moment = DateTime.SpecifyKind(signed, DateTimeKind.Utc);
		var offset = zone?.GetUtcOffset(moment) ?? TimeSpan.Zero;
		if (moment.Ticks + offset.Ticks < DateTime.MinValue.Ticks || moment.Ticks + offset.Ticks > DateTime.MaxValue.Ticks)
			offset = TimeSpan.Zero;
		// In a zone other than UTC the offset follows the format's UTC, as in 24 Dec 2026 15:30:12 UTC+10:00
		var text = "Signed " + moment.Add(offset).ToString(ReadingFormat, CultureInfo.InvariantCulture);
		return offset == TimeSpan.Zero ? text : text + (offset < TimeSpan.Zero ? "-" : "+") + offset.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Whether an uploaded signature is a drawing: a readable PNG image of at most <see cref="SignatureBox.MaxWidth"/> by
	/// <see cref="SignatureBox.MaxHeight"/> pixels, and of at most <see cref="MaxReadBytes"/>, whose pixels are not all the same. The upload
	/// is read as <see cref="TryReadDrawing"/> reads it and is otherwise left as it is.
	/// </summary>
	/// <param name="upload">The upload.</param>
	public static bool IsDrawing(FormFileUpload upload) => TryReadDrawing(upload, out _);

	/// <summary>
	/// Reads an uploaded signature's drawing, as <see cref="IsDrawing"/> checks it, and gives its clean copy: the PNG with only the chunks
	/// that draw the image, so that whatever else the visitor's file carried is never stored or sent on. A receiver stores or sends the
	/// clean copy as <see cref="SignatureBox.FileName"/> with the media type <see cref="SignatureBox.ContentType"/>.
	/// </summary>
	/// <remarks>
	/// The upload's content is read from its start, up to one byte past <see cref="MaxReadBytes"/>, and a content that can seek is left at its
	/// start. A content that cannot seek can be read only once, so it is read into memory, which becomes the upload's content in its place;
	/// nothing else of the upload changes.
	/// </remarks>
	/// <param name="upload">The upload.</param>
	/// <param name="drawing">The clean copy, or null when the upload is not a drawing.</param>
	/// <returns>Whether the upload is a drawing.</returns>
	public static bool TryReadDrawing(FormFileUpload upload, out byte[] drawing) {
		Guard.ArgumentNotNull(upload, nameof(upload));
		drawing = null;
		if (upload.Content == null)
			return false;
		var file = ReadUpTo(upload.Content, MaxReadBytes + 1);
		if (upload.Content.CanSeek)
			upload.Content.Position = 0;
		else {
			upload.Content.Dispose();
			upload.Content = new MemoryStream(file, writable: false);
		}
		drawing = file.Length <= MaxReadBytes ? SignatureImage.ReadDrawing(file) : null;
		return drawing != null;
	}

	/// <summary>
	/// The moment a signature was made: the one the page posted as the field's value, unless it is missing, unreadable, later than the moment
	/// the receiver took it or earlier than the moment the page was drawn, in which case it is the moment the receiver took it. So a signature
	/// is never later than its receipt, nor earlier than its page.
	/// </summary>
	/// <param name="posted">The value the page posted, an ISO 8601 moment such as <c>2026-12-24T05:30:12.345Z</c>.</param>
	/// <param name="receivedUtc">When the receiver took the signature, in universal time.</param>
	/// <param name="drawnUtc">When the page that was signed was drawn, in universal time, when the receiver knows it.</param>
	public static DateTime GetSignedUtc(string posted, DateTime receivedUtc, DateTime? drawnUtc = null) {
		var received = DateTime.SpecifyKind(receivedUtc, DateTimeKind.Utc);
		var drawn = drawnUtc is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc) : DateTime.MinValue;
		return TryParseMoment(posted, out var moment) && moment <= received && moment >= drawn ? moment : received;
	}

	// The content from its start, up to a number of bytes, read a block at a time so that only what the content holds is held.
	private static byte[] ReadUpTo(Stream content, int limit) {
		if (content.CanSeek)
			content.Position = 0;
		using var read = new MemoryStream();
		var block = new byte[81920];
		int count;
		while (read.Length < limit && (count = content.Read(block, 0, (int)Math.Min(block.Length, limit - read.Length))) > 0)
			read.Write(block, 0, count);
		return read.ToArray();
	}

	/// <summary>Reads a moment written in ISO 8601, in universal time. A moment without a zone is read as universal.</summary>
	/// <param name="text">The text.</param>
	/// <param name="moment">The moment in universal time.</param>
	public static bool TryParseMoment(string text, out DateTime moment)
		=> DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out moment)
			&& text.Trim().Length >= 10 && char.IsAsciiDigit(text.Trim()[0]) && text.Contains('T');
}

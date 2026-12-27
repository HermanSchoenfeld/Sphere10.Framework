// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Data.Tests.Forms;

/// <summary>
/// A <see cref="SignatureBox"/> is signed by drawing. The page posts the drawing as a PNG file and the moment it was finished as the field's
/// value; the server accepts only a readable drawing that is not blank, and keeps the file with the moment it was signed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormSignatureTests {

	private const string Markup = """
		<Form name="job" version="1">
		  <Section>
		    <TextBox id="Name" label="Name" />
		    <SignatureBox id="Signature" label="Customer signature" required="true" placeholder="Sign here" />
		  </Section>
		</Form>
		""";

	private const string Json = """
		{ "name": "job", "version": "1", "sections": [ { "fields": [
		  { "type": "textBox", "id": "Name", "label": "Name" },
		  { "type": "signatureBox", "id": "Signature", "label": "Customer signature", "required": true, "placeholder": "Sign here" } ] } ] }
		""";

	/// <summary>A signature is the element SignatureBox in markup and the type signatureBox in JSON, and both read as the same form.</summary>
	[Test]
	public void ASignatureIsWrittenInMarkupAndJson() {
		// Read the form both ways.
		var fromMarkup = FormMarkup.Read(Markup);
		var fromJson = FormMarkup.ReadJson(Json);

		// Both hold the same signature field, and each writes back the name it was read with.
		var signature = fromMarkup.Field("Signature");
		Assert.That(signature, Is.TypeOf<SignatureBox>());
		Assert.That((signature.Label, signature.Required, signature.Placeholder), Is.EqualTo(("Customer signature", true, "Sign here")));
		Assert.That(fromJson.Field("Signature"), Is.EqualTo(signature));
		Assert.That(FormMarkup.WriteXml(fromMarkup), Does.Contain("<SignatureBox id=\"Signature\""));
		Assert.That(FormMarkup.WriteJson(fromJson), Does.Contain("signatureBox"));
		Assert.That(FormMarkup.WriteJson(FormMarkup.ReadJson(FormMarkup.WriteJson(fromMarkup))), Is.EqualTo(FormMarkup.WriteJson(fromMarkup)));
		Assert.That(fromMarkup.GetHash(), Is.EqualTo(fromJson.GetHash()));
	}

	/// <summary>A signature takes part in the hash, so a form gains a new hash with it, while a form without one keeps its own.</summary>
	[Test]
	public void ASignatureChangesOnlyTheHashOfItsOwnForm() {
		var without = FormMarkup.Read(Markup.Replace("<SignatureBox id=\"Signature\" label=\"Customer signature\" required=\"true\" placeholder=\"Sign here\" />", ""));
		var plain = FormMarkup.Read("""<Form name="job" version="1"><Section><TextBox id="Name" label="Name" /></Section></Form>""");
		Assert.That(without.GetHash(), Is.EqualTo(plain.GetHash()));
		Assert.That(FormMarkup.Read(Markup).GetHash(), Is.Not.EqualTo(plain.GetHash()));
	}

	/// <summary>A signature is always a PNG image, so naming the files it accepts is a mistake of the form.</summary>
	[Test]
	public void ASignatureNamesNoKindsOfFile() {
		var form = FormMarkup.Read(Markup.Replace("placeholder=\"Sign here\"", "accept=\"image/jpeg\""));
		Assert.That(form.GetProblems().Select(problem => problem.Message),
			Has.One.EqualTo("The SignatureBox 'Signature' names the files it accepts, and a signature is always a PNG image"));
		Assert.That(FormMarkup.Read(Markup).GetProblems(), Is.Empty);
	}

	/// <summary>Bound, a signature is limited to 256 KB unless it says otherwise, and names no kinds of file, because its drawing is read itself.</summary>
	[TestCase(null, "256KB", "Customer signature must be no larger than 256 KB")]
	[TestCase("200KB", "200KB", "Customer signature must be no larger than 200 KB")]
	public void ABoundSignatureIsLimitedInSize(string maxSize, string limit, string message) {
		using var services = FormFixtures.CreateServices();
		var form = FormMarkup.Read(maxSize == null ? Markup : Markup.Replace("placeholder=\"Sign here\"", $"maxSize=\"{maxSize}\""));
		var bound = services.GetRequiredService<FormBinder>().Bind(form).Field("Signature");
		var rule = bound.Rules.OfType<FileRule>().Single();
		Assert.That((rule.Accept, rule.MaxSize, rule.Message), Is.EqualTo(((string)null, limit, message)));
		Assert.That(bound.InvalidMessage, Is.EqualTo("Draw the signature again"));
	}

	/// <summary>
	/// The server's checks of a signature: present when required, a readable PNG, not blank, not too large, not wider or taller than the
	/// server reads, and with no chunk longer than the file.
	/// </summary>
	[TestCase("missing", "Customer signature is required")]
	[TestCase("drawn", null)]
	[TestCase("drawn-grey", null)]
	[TestCase("drawn-palette", null)]
	[TestCase("drawn-rgb", null)]
	[TestCase("blank", "Draw the signature again")]
	[TestCase("blank-white", "Draw the signature again")]
	[TestCase("blank-transparent-colours", "Draw the signature again")]
	[TestCase("not-png", "Draw the signature again")]
	[TestCase("truncated", "Draw the signature again")]
	[TestCase("interlaced", "Draw the signature again")]
	[TestCase("largest", null)]
	[TestCase("too-wide", "Draw the signature again")]
	[TestCase("too-tall", "Draw the signature again")]
	[TestCase("white-and-huge", "Draw the signature again")]
	[TestCase("chunk-longer-than-file", "Draw the signature again")]
	[TestCase("too-large", "Customer signature must be no larger than 256 KB")]
	[TestCase("value-only", "Draw the signature again")]
	public void AnArrivingSignatureIsCheckedOnTheServer(string arrives, string expected) {
		// Bind the form with what the page posted, and validate it with the drawing that came with it.
		using var services = FormFixtures.CreateServices();
		var bound = services.GetRequiredService<FormBinder>().Bind(FormMarkup.Read(Markup),
			arrives == "value-only" ? new FormBindContext { Values = new FormValues { ["Signature"] = "2026-12-24T05:30:12.345Z" } } : null);
		byte[] content = arrives switch {
			"drawn" => TestPng.Rgba(120, 40, (x, y) => x == y ? (byte)255 : (byte)0),
			"drawn-grey" => TestPng.Encode(60, 20, 0, 1, (x, y, c) => (byte)(x == 30 ? 0 : 255)),
			"drawn-palette" => TestPng.Encode(60, 20, 3, 1, (x, y, c) => (byte)(y == 10 ? 1 : 0)),
			"drawn-rgb" => TestPng.Encode(60, 20, 2, 3, (x, y, c) => (byte)(x == 59 && y == 19 ? 0 : 255)),
			"blank" => TestPng.Rgba(120, 40, (x, y) => 0),
			"blank-white" => TestPng.Encode(120, 40, 2, 3, (x, y, c) => 255),
			"blank-transparent-colours" => TestPng.Encode(120, 40, 6, 4, (x, y, c) => c == 3 ? (byte)0 : (byte)(x * 7 + y)),
			"not-png" => Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><path d=\"M0 0L10 10\" /></svg>"),
			"truncated" => TestPng.Rgba(120, 40, (x, y) => x == y ? (byte)255 : (byte)0)[..60],
			"interlaced" => TestPng.Encode(120, 40, 6, 4, (x, y, c) => c == 3 && x == y ? (byte)255 : (byte)0, interlace: 1),
			"largest" => TestPng.Rgba(SignatureBox.MaxWidth, SignatureBox.MaxHeight, (x, y) => x == 9 && y == 9 ? (byte)255 : (byte)0),
			"too-wide" => TestPng.Rgba(SignatureBox.MaxWidth + 1, 1, (x, y) => x == 9 ? (byte)255 : (byte)0),
			"too-tall" => TestPng.Rgba(1, SignatureBox.MaxHeight + 1, (x, y) => y == 9 ? (byte)255 : (byte)0),
			"white-and-huge" => TestPng.WithSize(TestPng.Encode(1, 1, 2, 3, (x, y, c) => 255), 4096, 4096),
			"chunk-longer-than-file" => TestPng.WithIdatLength(TestPng.Rgba(120, 40, (x, y) => x == y ? (byte)255 : (byte)0), 0x7FFFFFF0),
			"too-large" => TestPng.Rgba(120, 40, (x, y) => x == y ? (byte)255 : (byte)0),
			_ => null
		};
		var uploads = content == null ? [] : new[] { new FormFileUpload {
			FieldName = "Signature", FileName = SignatureBox.FileName, ContentType = SignatureBox.ContentType,
			Length = arrives == "too-large" ? (256 << 10) + 1 : content.Length, Content = new MemoryStream(content)
		} };
		var messages = services.GetRequiredService<FormValidator>().Validate(bound, uploads).Value;
		Assert.That(messages.Select(message => message.Message), expected == null ? Is.Empty : Is.EqualTo(new[] { expected }));
		Assert.That(messages.All(message => message.Field == "Signature"), Is.True);
	}

	/// <summary>A drawing that arrives in a stream that cannot seek is read once, kept in memory and left at its start for storing.</summary>
	[Test]
	public void ADrawingInAForwardOnlyStreamIsKeptForStoring() {
		var drawing = TestPng.Rgba(30, 10, (x, y) => x == 3 ? (byte)255 : (byte)0);
		var upload = new FormFileUpload { FieldName = "Signature", Length = drawing.Length, Content = new ForwardOnlyStream(drawing) };
		Assert.That(SignatureBoxChecker.IsDrawing(upload), Is.True);
		Assert.That(upload.Content.CanSeek, Is.True);
		Assert.That(upload.Content.Position, Is.Zero);
		Assert.That(((MemoryStream)upload.Content).ToArray(), Is.EqualTo(drawing));
	}

	/// <summary>
	/// The clean copy of a drawing holds the chunks that draw the image and nothing else, so text chunks and anything after the end of the
	/// image are never stored or sent on. Checking the drawing leaves the upload as it was.
	/// </summary>
	[Test]
	public void ADrawingIsReadAsItsCleanCopyAndTheUploadIsLeftAsItWas() {
		var drawing = TestPng.Encode(30, 10, 3, 1, (x, y, c) => (byte)(x == 3 ? 1 : 0));
		var carried = Carried(drawing);
		var upload = new FormFileUpload { FieldName = "Signature", FileName = "page.html", ContentType = "text/html", Length = carried.Length, Content = new MemoryStream(carried) };
		Assert.That(SignatureBoxChecker.IsDrawing(upload), Is.True);
		Assert.That(SignatureBoxChecker.TryReadDrawing(upload, out var clean), Is.True);
		Assert.That(clean, Is.EqualTo(drawing));
		Assert.That((upload.FileName, upload.ContentType, upload.Length, upload.Content.Position), Is.EqualTo(("page.html", "text/html", (long)carried.Length, 0L)));
		Assert.That(((MemoryStream)upload.Content).ToArray(), Is.EqualTo(carried));
		Assert.That(SignatureBoxChecker.TryReadDrawing(new FormFileUpload { Content = new MemoryStream(TestPng.Rgba(30, 10, (x, y) => 0)) }, out var blank), Is.False);
		Assert.That(blank, Is.Null);
	}

	/// <summary>An upload longer than the checker reads is not a drawing, even when it starts with one, and no more than that is read.</summary>
	[Test]
	public void AnUploadLongerThanIsReadIsNotADrawing() {
		var drawing = TestPng.Rgba(30, 10, (x, y) => x == 3 ? (byte)255 : (byte)0);
		var upload = new FormFileUpload { FieldName = "Signature", Content = new ForwardOnlyStream(TestPng.WithTrailer(drawing, new byte[SignatureBoxChecker.MaxReadBytes])) };
		Assert.That(SignatureBoxChecker.IsDrawing(upload), Is.False);
		Assert.That(upload.Content.Length, Is.EqualTo(SignatureBoxChecker.MaxReadBytes + 1));
	}

	// A drawing with a text chunk after its header and a page after its end, as a visitor's own file may carry them.
	private static byte[] Carried(byte[] drawing)
		=> TestPng.WithTrailer(TestPng.WithChunkAfterHeader(drawing, "tEXt", Encoding.ASCII.GetBytes("Comment\0<script>alert(1)</script>")), Encoding.ASCII.GetBytes("<html>after</html>"));

	/// <summary>Each of the five row filters of PNG is undone, so a drawing is found whatever filters the browser chose.</summary>
	[TestCase(0)]
	[TestCase(1)]
	[TestCase(2)]
	[TestCase(3)]
	[TestCase(4)]
	public void EveryRowFilterIsRead(int filter) {
		// One dark pixel in the last row and column, behind rows that each filter changes.
		var drawn = TestPng.Encode(40, 12, 6, 4, (x, y, c) => c == 3 ? (byte)(x == 39 && y == 11 ? 255 : 0) : (byte)(x * 5 + y * 3 + c), filter: filter);
		var blank = TestPng.Encode(40, 12, 6, 4, (x, y, c) => c == 3 ? (byte)0 : (byte)(x * 5 + y * 3 + c), filter: filter);
		Assert.That(SignatureBoxChecker.IsDrawing(new FormFileUpload { Content = new MemoryStream(drawn) }), Is.True);
		Assert.That(SignatureBoxChecker.IsDrawing(new FormFileUpload { Content = new MemoryStream(blank) }), Is.False);
	}

	/// <summary>The moment of a signature is the one the page posted, unless it is missing, unreadable or later than its receipt.</summary>
	[TestCase("2026-12-24T05:30:12.345Z", "2026-12-24T05:30:12.3450000Z")]
	[TestCase("2026-12-24T15:30:12+10:00", "2026-12-24T05:30:12.0000000Z")]
	[TestCase("2026-12-24T05:30:12", "2026-12-24T05:30:12.0000000Z")]
	[TestCase("2026-12-24T05:31:00Z", "2026-12-24T05:31:00.0000000Z")]
	[TestCase("2026-12-24T05:31:01Z", "2026-12-24T05:31:00.0000000Z")]
	[TestCase("yesterday", "2026-12-24T05:31:00.0000000Z")]
	[TestCase("24/12/2026", "2026-12-24T05:31:00.0000000Z")]
	[TestCase(null, "2026-12-24T05:31:00.0000000Z")]
	public void TheMomentOfASignatureIsNeverAfterItsReceipt(string posted, string expected) {
		var received = new DateTime(2026, 12, 24, 5, 31, 0, DateTimeKind.Utc);
		var signed = SignatureBoxChecker.GetSignedUtc(posted, received);
		Assert.That(signed.ToString("o"), Is.EqualTo(expected));
		Assert.That(signed.Kind, Is.EqualTo(DateTimeKind.Utc));
	}

	/// <summary>The moment of a signature is never earlier than the moment its page was drawn, when the receiver knows that moment.</summary>
	[TestCase("2026-12-24T05:20:00Z", "2026-12-24T05:20:00.0000000Z")]
	[TestCase("2026-12-24T05:19:59Z", "2026-12-24T05:31:00.0000000Z")]
	[TestCase("0001-01-01T00:00:00Z", "2026-12-24T05:31:00.0000000Z")]
	[TestCase("2026-12-24T05:31:01Z", "2026-12-24T05:31:00.0000000Z")]
	public void TheMomentOfASignatureIsNeverBeforeItsPage(string posted, string expected) {
		var received = new DateTime(2026, 12, 24, 5, 31, 0, DateTimeKind.Utc);
		var drawn = new DateTime(2026, 12, 24, 5, 20, 0, DateTimeKind.Utc);
		Assert.That(SignatureBoxChecker.GetSignedUtc(posted, received, drawn).ToString("o"), Is.EqualTo(expected));
	}

	/// <summary>A signature reads as Signed with its moment when its value is one, and as Signed when its value is the key of the stored drawing.</summary>
	[TestCase("2026-12-24T05:30:12.345Z", "Signed 24 Dec 2026 05:30:12 UTC")]
	[TestCase("0f8fad5b-d9cb-469f-a165-70867728950e", "Signed")]
	[TestCase("", "")]
	public void ASignatureReadsAsSigned(string value, string expected)
		=> Assert.That(FieldCheckers.For(new SignatureBox()).FormatForReading(new SignatureBox(), value), Is.EqualTo(expected));

	/// <summary>
	/// A host that knows its reader's zone states a signature's moment in it, with the zone written as its offset from UTC. Without a zone
	/// the moment is stated in UTC, as a server that does not know its reader states it.
	/// </summary>
	[TestCase(null, "Signed 24 Dec 2026 05:30:12 UTC")]
	[TestCase("00:00", "Signed 24 Dec 2026 05:30:12 UTC")]
	[TestCase("10:00", "Signed 24 Dec 2026 15:30:12 UTC+10:00")]
	[TestCase("-03:30", "Signed 24 Dec 2026 02:00:12 UTC-03:30")]
	[TestCase("-06:00", "Signed 23 Dec 2026 23:30:12 UTC-06:00")]
	public void ASignaturesMomentIsStatedInTheZoneOfItsReader(string offset, string expected) {
		var zone = offset == null ? null : TimeZoneInfo.CreateCustomTimeZone("Reader", TimeSpan.Parse(offset), "Reader", "Reader");
		Assert.That(SignatureBoxChecker.DescribeSigned(new DateTime(2026, 12, 24, 5, 30, 12, DateTimeKind.Utc), zone), Is.EqualTo(expected));
	}

	/// <summary>The offset is the zone's at the moment of signing, so a zone with daylight saving states a summer and a winter signature apart.</summary>
	[TestCase("2026-06-24T05:30:12Z", "Signed 24 Jun 2026 07:30:12 UTC+02:00")]
	[TestCase("2026-12-24T05:30:12Z", "Signed 24 Dec 2026 06:30:12 UTC+01:00")]
	public void ASignaturesMomentTakesTheOffsetOfItsDay(string signed, string expected) {
		var summer = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
			new DateTime(2026, 1, 1),
			new DateTime(2026, 12, 31),
			TimeSpan.FromHours(1),
			TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 1),
			TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 11, 1)
		);
		var zone = TimeZoneInfo.CreateCustomTimeZone("Reader", TimeSpan.FromHours(1), "Reader", "Reader", "Reader Summer", [summer]);
		var moment = DateTime.Parse(signed, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal);
		Assert.That(SignatureBoxChecker.DescribeSigned(moment, zone), Is.EqualTo(expected));
	}

	/// <summary>
	/// A moment that the reader's zone would carry past either end of the calendar is stated in UTC, so a posted value of the first or
	/// the last day there is cannot fail the page that shows it.
	/// </summary>
	[TestCase("0001-01-01T00:00:00Z", "-05:00", "Signed 1 Jan 0001 00:00:00 UTC")]
	[TestCase("9999-12-31T23:59:59Z", "14:00", "Signed 31 Dec 9999 23:59:59 UTC")]
	[TestCase("0001-01-01T00:00:00Z", "10:00", "Signed 1 Jan 0001 10:00:00 UTC+10:00")]
	[TestCase("9999-12-31T23:59:59Z", "-05:00", "Signed 31 Dec 9999 18:59:59 UTC-05:00")]
	public void AMomentAtAnEndOfTheCalendarIsStatedWithoutFailing(string signed, string offset, string expected) {
		var zone = TimeZoneInfo.CreateCustomTimeZone("Reader", TimeSpan.Parse(offset), "Reader", "Reader");
		Assert.That(SignatureBoxChecker.TryParseMoment(signed, out var moment), Is.True);
		Assert.That(SignatureBoxChecker.DescribeSigned(moment, zone), Is.EqualTo(expected));
	}

	/// <summary>A signature whose moment is not known reads as Signed, whatever the zone, and a moment without a kind is taken as universal.</summary>
	[Test]
	public void ASignatureWithoutAMomentReadsAsSignedInAnyZone() {
		var zone = TimeZoneInfo.CreateCustomTimeZone("Reader", TimeSpan.FromHours(10), "Reader", "Reader");
		Assert.That(SignatureBoxChecker.DescribeSigned(null, zone), Is.EqualTo("Signed"));
		Assert.That(SignatureBoxChecker.DescribeSigned(null), Is.EqualTo("Signed"));
		Assert.That(SignatureBoxChecker.DescribeSigned(new DateTime(2026, 12, 24, 5, 30, 12), zone), Is.EqualTo("Signed 24 Dec 2026 15:30:12 UTC+10:00"));
	}

	/// <summary>
	/// The processor keeps the clean copy of the drawing in the file store with the moment it was signed, named and typed as a signature
	/// whatever the visitor's file was called and without anything else it carried, and the field's value becomes its key.
	/// </summary>
	[TestCase("2026-12-24T05:30:12.345Z", null, false)]
	[TestCase("2026-12-24T05:30:12.345Z", "2026-12-24T05:30:00Z", false)]
	[TestCase("2026-12-24T05:30:12.345Z", "2026-12-24T05:31:00Z", true)]
	[TestCase("2999-01-01T00:00:00Z", null, true)]
	[TestCase(null, null, true)]
	public async Task AStoredSignatureKeepsItsMoment(string posted, string drawn, bool takesReceipt) {
		// A host that stores the job form.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var definitions = new MemoryFormDefinitionStore();
		definitions.Create(FormMarkup.Read(Markup));
		using var services = FormFixtures.CreateServices(collection => {
			collection.AddSingleton<IFormDefinitionStore>(definitions);
			collection.AddSingleton<IFormSubmissionStore, MemoryFormSubmissionStore>();
			collection.AddSingleton<IFileStore<Guid>>(new GuidFileStore(folder));
			collection.AddFormDataProcessor();
		});

		// Submit a drawing with the moment the page posted.
		var drawing = TestPng.Rgba(120, 40, (x, y) => x == y ? (byte)255 : (byte)0);
		var before = DateTime.UtcNow;
		var result = await services.GetRequiredService<FormProcessor>().SubmitAsync(new FormSubmitRequest {
			FormName = "job",
			Values = posted == null ? new FormValues { ["Name"] = "Ada" } : new FormValues { ["Name"] = "Ada", ["Signature"] = posted },
			Files = [new FormFileUpload { FieldName = "Signature", FileName = "drawing.html", ContentType = "text/html", Length = Carried(drawing).Length, Content = new MemoryStream(Carried(drawing)) }],
			DrawnUtc = drawn == null ? null : DateTime.Parse(drawn, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal)
		});

		// The drawing is stored as a signature, the value is its key, and the moment is the posted one or the moment it was received.
		Assert.That(result.IsAccepted, Is.True);
		var file = result.Submission.Files.Single();
		Assert.That((file.Field, file.FileName, file.ContentType, file.Length), Is.EqualTo(("Signature", "signature.png", "image/png", (long)drawing.Length)));
		Assert.That(result.Submission.Values["Signature"], Is.EqualTo(file.Key.ToString()));
		Assert.That(services.GetRequiredService<IFileStore<Guid>>().ReadAllBytes(file.Key), Is.EqualTo(drawing));
		if (takesReceipt)
			Assert.That(file.SignedUtc, Is.InRange(before, result.Submission.SubmittedUtc));
		else
			Assert.That(file.SignedUtc, Is.EqualTo(new DateTime(2026, 12, 24, 5, 30, 12, 345, DateTimeKind.Utc)));
		Assert.That(file.SignedUtc, Is.LessThanOrEqualTo(result.Submission.SubmittedUtc));
	}

	/// <summary>A blank drawing is refused by the processor, and nothing is stored.</summary>
	[Test]
	public async Task ABlankSignatureIsRefusedAndNothingIsStored() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var definitions = new MemoryFormDefinitionStore();
		definitions.Create(FormMarkup.Read(Markup));
		using var services = FormFixtures.CreateServices(collection => {
			collection.AddSingleton<IFormDefinitionStore>(definitions);
			collection.AddSingleton<IFormSubmissionStore, MemoryFormSubmissionStore>();
			collection.AddSingleton<IFileStore<Guid>>(new GuidFileStore(folder));
			collection.AddFormDataProcessor();
		});
		var blank = TestPng.Rgba(120, 40, (x, y) => 0);
		var result = await services.GetRequiredService<FormProcessor>().SubmitAsync(new FormSubmitRequest {
			FormName = "job",
			Values = new FormValues { ["Signature"] = "2026-12-24T05:30:12Z" },
			Files = [new FormFileUpload { FieldName = "Signature", FileName = SignatureBox.FileName, ContentType = SignatureBox.ContentType, Length = blank.Length, Content = new MemoryStream(blank) }]
		});
		Assert.That(result.IsAccepted, Is.False);
		Assert.That(result.Messages.Select(message => (message.Field, message.Message)), Is.EqualTo(new[] { ("Signature", "Draw the signature again") }));
		Assert.That(services.GetRequiredService<IFileStore<Guid>>().FileKeys, Is.Empty);
	}

	#region Inner Types

	/// <summary>Writes small PNG images with any colour type and row filter, as a browser's canvas and other encoders write them.</summary>
	internal static class TestPng {

		/// <summary>An RGBA image of black pixels whose alpha the function gives.</summary>
		public static byte[] Rgba(int width, int height, Func<int, int, byte> alpha) => Encode(width, height, 6, 4, (x, y, c) => c == 3 ? alpha(x, y) : (byte)0);

		/// <summary>An image of the given colour type, whose sample of each pixel and channel the function gives, each row filtered as asked.</summary>
		public static byte[] Encode(int width, int height, byte colourType, int channels, Func<int, int, int, byte> sample, int filter = 0, byte interlace = 0) {
			using var output = new MemoryStream();
			output.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
			var header = new byte[13];
			BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0), width);
			BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
			(header[8], header[9], header[12]) = (8, colourType, interlace);
			WriteChunk(output, "IHDR", header);
			if (colourType == 3)
				WriteChunk(output, "PLTE", [255, 255, 255, 0, 0, 0]);

			// Each row is filtered against the row above, as the decoder undoes it.
			using var raw = new MemoryStream();
			using (var compressor = new ZLibStream(raw, CompressionLevel.Optimal, true)) {
				var stride = width * channels;
				var previous = new byte[stride];
				for (var y = 0; y < height; y++) {
					var row = new byte[stride];
					for (var x = 0; x < width; x++)
						for (var c = 0; c < channels; c++)
							row[x * channels + c] = sample(x, y, c);
					compressor.WriteByte((byte)filter);
					for (var i = 0; i < stride; i++) {
						int left = i >= channels ? row[i - channels] : 0, up = previous[i], upLeft = i >= channels ? previous[i - channels] : 0;
						compressor.WriteByte((byte)(row[i] - filter switch {
							1 => left,
							2 => up,
							3 => (left + up) / 2,
							4 => Paeth(left, up, upLeft),
							_ => 0
						}));
					}
					previous = row;
				}
			}
			var data = raw.ToArray();
			WriteChunk(output, "IDAT", data[..(data.Length / 2)]);
			WriteChunk(output, "IDAT", data[(data.Length / 2)..]);
			WriteChunk(output, "IEND", []);
			return output.ToArray();
		}

		/// <summary>The image with its header claiming another size, and its pixels as they were.</summary>
		public static byte[] WithSize(byte[] image, int width, int height) {
			var copy = (byte[])image.Clone();
			BinaryPrimitives.WriteInt32BigEndian(copy.AsSpan(16), width);
			BinaryPrimitives.WriteInt32BigEndian(copy.AsSpan(20), height);
			return copy;
		}

		/// <summary>The image with its first data chunk claiming another length.</summary>
		public static byte[] WithIdatLength(byte[] image, int length) {
			var copy = (byte[])image.Clone();
			var offset = 8;
			while (Encoding.ASCII.GetString(copy, offset + 4, 4) != "IDAT")
				offset += 12 + BinaryPrimitives.ReadInt32BigEndian(copy.AsSpan(offset));
			BinaryPrimitives.WriteInt32BigEndian(copy.AsSpan(offset), length);
			return copy;
		}

		/// <summary>The image with a chunk of another kind after its header, as encoders write text and metadata.</summary>
		public static byte[] WithChunkAfterHeader(byte[] image, string type, byte[] data) {
			using var output = new MemoryStream();
			output.Write(image, 0, 33);
			WriteChunk(output, type, data);
			output.Write(image, 33, image.Length - 33);
			return output.ToArray();
		}

		/// <summary>The image followed by other bytes after its end.</summary>
		public static byte[] WithTrailer(byte[] image, byte[] trailer) => [.. image, .. trailer];

		private static int Paeth(int left, int up, int upLeft) {
			var estimate = left + up - upLeft;
			var (toLeft, toUp, toUpLeft) = (Math.Abs(estimate - left), Math.Abs(estimate - up), Math.Abs(estimate - upLeft));
			return toLeft <= toUp && toLeft <= toUpLeft ? left : toUp <= toUpLeft ? up : upLeft;
		}

		private static void WriteChunk(Stream output, string type, byte[] data) {
			var length = new byte[4];
			BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
			output.Write(length);
			output.Write(Encoding.ASCII.GetBytes(type));
			output.Write(data);
			output.Write(new byte[4]);
		}
	}

	/// <summary>A stream that reads forward only, as a request body does.</summary>
	private sealed class ForwardOnlyStream(byte[] content) : MemoryStream(content) {
		public override bool CanSeek => false;
	}

	#endregion
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// Reading what the forms script of a page posts: the values as JSON, or as the payload part of a multipart post with a part for each
/// file. Anything else is not a form's post.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormPostReaderTests {
	private const string Boundary = "----WebKitFormBoundaryx7Yq";

	/// <summary>A form without files posts its values as JSON, and every value is text.</summary>
	[Test]
	public void AJsonPostGivesTheValues() {
		var post = Post("application/json", Encoding.UTF8.GetBytes("""{"values":{"Topic":"Working at heights","Weather":"wet","Agreed":"1","Caf\u00e9":"\u2713"},"version":null,"page":"https://x/","elapsed":1200,"trap":""}"""));

		Assert.That(FormPostReader.TryRead(post, out var request), Is.True);
		Assert.That(request.Values, Is.EquivalentTo(new[] { Pair("Topic", "Working at heights"), Pair("Weather", "wet"), Pair("Agreed", "1"), Pair("Caf\u00e9", "\u2713") }));
		Assert.That(request.Files, Is.Empty);
		Assert.That(request.DrawnUtc, Is.Null, "The reader does not know when the page was drawn.");
	}

	/// <summary>A form with files posts a part named payload and a part for each file, which keeps its field, name, type and bytes.</summary>
	[Test]
	public void AMultipartPostGivesTheValuesAndEachFile() {
		// A drawing whose bytes hold a line break and the boundary's dashes, as a picture's may
		var drawing = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10, 45, 45, 0, 255, 13, 10 };
		var body = new MemoryStream();
		Write(body, $"--{Boundary}\r\nContent-Disposition: form-data; name=\"payload\"\r\n\r\n{{\"values\":{{\"Name\":\"Jordan Blake\",\"Signature\":\"2026-12-25T04:47:12Z\"}}}}\r\n");
		Write(body, $"--{Boundary}\r\nContent-Disposition: form-data; name=\"Signature\"; filename=\"signature.png\"\r\nContent-Type: image/png\r\n\r\n");
		body.Write(drawing);
		Write(body, $"\r\n--{Boundary}\r\nContent-Disposition: form-data; name=\"Photo\"; filename=\"site \\\"A\\\".jpg\"\r\nContent-Type: image/jpeg\r\n\r\n");
		body.Write([1, 2, 3]);
		Write(body, $"\r\n--{Boundary}--\r\n");
		var post = Post($"multipart/form-data; boundary={Boundary}", body.ToArray());

		Assert.That(FormPostReader.TryRead(post, out var request), Is.True);
		Assert.That(request.Values["Name"], Is.EqualTo("Jordan Blake"));
		Assert.That(request.Values["Signature"], Is.EqualTo("2026-12-25T04:47:12Z"));
		Assert.That(request.Files.Select(file => (file.FieldName, file.FileName, file.ContentType, file.Length)), Is.EqualTo(new[] {
			("Signature", "signature.png", "image/png", (long)drawing.Length),
			("Photo", "site \"A\".jpg", "image/jpeg", 3L)
		}));
		Assert.That(ReadAll(request.Files[0].Content), Is.EqualTo(drawing));
		Assert.That(ReadAll(request.Files[1].Content), Is.EqualTo(new byte[] { 1, 2, 3 }));
	}

	/// <summary>
	/// A boundary line starts a line. A file whose bytes hold the boundary's text inside a line is read whole, and a file field that was
	/// left empty, which a browser posts as a part with an empty file name and no bytes, is no file.
	/// </summary>
	[Test]
	public void TheBoundaryInsideALineIsContentAndAnEmptyFileFieldIsNoFile() {
		var notes = Encoding.UTF8.GetBytes($"see --{Boundary} above\r\nand below");
		var body = new MemoryStream();
		Write(body, $"--{Boundary}\r\nContent-Disposition: form-data; name=\"payload\"\r\n\r\n{{\"values\":{{\"Name\":\"Ada\"}}}}\r\n");
		Write(body, $"--{Boundary}\r\nContent-Disposition: form-data; name=\"Notes\"; filename=\"notes.txt\"\r\nContent-Type: text/plain\r\n\r\n");
		body.Write(notes);
		Write(body, $"\r\n--{Boundary}\r\nContent-Disposition: form-data; name=\"Photo\"; filename=\"\"\r\nContent-Type: application/octet-stream\r\n\r\n");
		Write(body, $"\r\n--{Boundary}--\r\n");

		Assert.That(FormPostReader.TryRead(Post($"multipart/form-data; boundary={Boundary}", body.ToArray()), out var request), Is.True);
		Assert.That(request.Files.Select(file => (file.FieldName, file.FileName, file.Length)), Is.EqualTo(new[] { ("Notes", "notes.txt", (long)notes.Length) }));
		Assert.That(ReadAll(request.Files[0].Content), Is.EqualTo(notes));
	}

	/// <summary>A boundary may be quoted, and a value that is not text is taken as written.</summary>
	[Test]
	public void AQuotedBoundaryAndAValueThatIsNotTextAreRead() {
		var body = Encoding.UTF8.GetBytes($"--{Boundary}\r\nContent-Disposition: form-data; name=\"payload\"\r\n\r\n{{\"values\":{{\"Count\":3,\"Agreed\":true,\"Empty\":null}}}}\r\n--{Boundary}--\r\n");
		Assert.That(FormPostReader.TryRead(Post($"multipart/form-data; boundary=\"{Boundary}\"", body), out var request), Is.True);
		Assert.That(request.Values, Is.EquivalentTo(new[] { Pair("Count", "3"), Pair("Agreed", "true"), Pair("Empty", string.Empty) }));
	}

	/// <summary>What is not a form's post is refused: another content type, a text that is not JSON, a post without values or without its payload.</summary>
	[TestCase("text/plain", "Topic=Working")]
	[TestCase("application/json", "{ not json")]
	[TestCase("application/json", "[1, 2]")]
	[TestCase("application/json", """{"page":"https://x/"}""")]
	[TestCase("application/json", """{"values":"all"}""")]
	[TestCase("multipart/form-data", "--x\r\n\r\n--x--")]
	[TestCase("multipart/form-data; boundary=x", "--x\r\nContent-Disposition: form-data; name=\"Photo\"; filename=\"a.jpg\"\r\n\r\nabc\r\n--x--\r\n")]
	[TestCase("multipart/form-data; boundary=x", "no parts here")]
	[TestCase(null, """{"values":{}}""")]
	public void WhatIsNotAFormsPostIsRefused(string contentType, string body) {
		Assert.That(FormPostReader.TryRead(Post(contentType, Encoding.UTF8.GetBytes(body)), out var request), Is.False);
		Assert.That(request, Is.Null);
	}

	private static VisualRendererPost Post(string contentType, byte[] body) => new(FormFillView.SubmitPath, contentType, body);

	private static System.Collections.Generic.KeyValuePair<string, string> Pair(string key, string value) => new(key, value);

	private static void Write(Stream stream, string text) => stream.Write(Encoding.UTF8.GetBytes(text));

	private static byte[] ReadAll(Stream stream) {
		using var copy = new MemoryStream();
		stream.CopyTo(copy);
		return copy.ToArray();
	}
}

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
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="FileUploadsClient"/> refuses a request without what it needs before anything is sent, accepts only part numbers from
/// 1 to 1000, creates, completes, lists and fetches uploads at their endpoints, writes a new upload to the body under Notion's names,
/// and sends a file as a form with its optional part number. The cases follow the file upload tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class FileUploadsClientTests {

	/// <summary>Creating an upload without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task CreateRefusesAMissingRequest() {
		// Create without a request.
		using var transport = new ScriptedNotionClient();
		var client = new FileUploadsClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CreateAsync(null),
			Throws.TypeOf<ArgumentNullException>()
				.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("fileUploadObjectRequest")
				.And.Message.EqualTo("Argument must not be null (Parameter 'fileUploadObjectRequest')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>An upload is created with a POST that names the file and the mode, and the new upload is read from the reply.</summary>
	[Test]
	public async Task CreatePostsTheFileNameAndMode() {
		// Notion answers with a new upload and where to send it.
		using var transport = new ScriptedNotionClient().Answer(
			"""{"object":"file_upload","id":"b52b8ed6-e029-4707-a671-832549c09de3","upload_url":"https://example.com/upload"}"""
		);
		var client = new FileUploadsClient(transport);
		var upload = await client.CreateAsync(new CreateFileUploadRequest { FileName = "testfile.txt", Mode = FileUploadMode.SinglePart });

		// The reply was read.
		Assert.That(upload.UploadUrl, Is.EqualTo("https://example.com/upload"));
		Assert.That(upload.Id, Is.EqualTo("b52b8ed6-e029-4707-a671-832549c09de3"));

		// The call was a signed POST to the uploads endpoint that holds the two values given.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/file_uploads"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"mode":"single_part","filename":"testfile.txt"}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Every member of the request for a new upload is written to the body under Notion's name for it.</summary>
	[Test]
	public async Task CreatePostsEveryMemberUnderNotionsName() {
		// Give every member a value, although no single mode needs them all.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"file_upload","id":"b52b8ed6-e029-4707-a671-832549c09de3"}""");
		var client = new FileUploadsClient(transport);
		var request = new CreateFileUploadRequest {
			Mode = FileUploadMode.ExternalUrl,
			FileName = "report.pdf",
			ContentType = "application/pdf",
			NumberOfParts = 3,
			ExternalUrl = "https://example.com/report.pdf"
		};
		await client.CreateAsync(request);

		// The call was a POST to the uploads endpoint whose body holds the five members and nothing else.
		var sent = transport.Request;
		var expected = """
			{
				"mode": "external_url",
				"filename": "report.pdf",
				"content_type": "application/pdf",
				"number_of_parts": 3,
				"external_url": "https://example.com/report.pdf"
			}
			""";
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/file_uploads"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>The mode of an upload in several parts is written under Notion's name for it.</summary>
	[Test]
	public async Task CreatePostsTheModeOfAnUploadInSeveralParts() {
		// Start an upload in two parts.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"file_upload","id":"b52b8ed6-e029-4707-a671-832549c09de3"}""");
		var client = new FileUploadsClient(transport);
		await client.CreateAsync(new CreateFileUploadRequest { Mode = FileUploadMode.MultiPart, FileName = "video.mp4", NumberOfParts = 2 });

		// The body names the mode, the file and the number of parts, and leaves out what was not given.
		var sent = transport.Request;
		Assert.That(
			JToken.DeepEquals(JToken.Parse("""{"mode":"multi_part","filename":"video.mp4","number_of_parts":2}"""), JToken.Parse(sent.Body)),
			Is.True,
			sent.Body
		);
	}

	/// <summary>Sending a file without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task SendRefusesAMissingRequest() {
		// Send without a request.
		using var transport = new ScriptedNotionClient();
		var client = new FileUploadsClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.SendAsync(null),
			Throws.TypeOf<ArgumentNullException>()
				.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("sendFileUploadRequest")
				.And.Message.EqualTo("Argument must not be null (Parameter 'sendFileUploadRequest')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Sending a file to an upload whose ID is missing or blank is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public async Task SendRefusesAMissingFileUploadId(string fileUploadId) {
		// The request has a file and no upload to send it to.
		using var transport = new ScriptedNotionClient();
		using var data = new MemoryStream();
		var client = new FileUploadsClient(transport);
		var request = SendFileUploadRequest.Create(fileUploadId, new FileData { FileName = "testfile.txt", Data = data, ContentType = "text/plain" });

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.SendAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("FileUploadId")
				.And.Message.EqualTo("Argument must not be the empty string (Parameter 'FileUploadId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A part number outside 1 to 1000 is refused as out of range.</summary>
	[TestCase("0")]
	[TestCase("1001")]
	[TestCase("-5")]
	public async Task SendRefusesAPartNumberOutOfRange(string partNumber) {
		// The request numbers its part outside the range Notion accepts.
		using var transport = new ScriptedNotionClient();
		using var data = new MemoryStream();
		var client = new FileUploadsClient(transport);
		var request = SendFileUploadRequest.Create("valid-id", new FileData { FileName = "testfile.txt", Data = data, ContentType = "text/plain" }, partNumber);

		// The part number is named with its range and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.SendAsync(request),
			Throws.TypeOf<ArgumentOutOfRangeException>()
				.With.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo("PartNumber")
				.And.Message.Contains("PartNumber must be between 1 and 1000.")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A part number that is not a number is refused.</summary>
	[Test]
	public async Task SendRefusesAPartNumberThatIsNotANumber() {
		// The request numbers its part with letters.
		using var transport = new ScriptedNotionClient();
		using var data = new MemoryStream();
		var client = new FileUploadsClient(transport);
		var request = SendFileUploadRequest.Create("valid-id", new FileData { FileName = "testfile.txt", Data = data, ContentType = "text/plain" }, "abc");

		// The part number is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.SendAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("PartNumber")
				.And.Message.EqualTo("PartNumber must be a number. (Parameter 'PartNumber')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A part number from 1 to 1000 is accepted and travels in the form beside the file.</summary>
	[TestCase("1")]
	[TestCase("500")]
	[TestCase("1000")]
	public async Task SendAcceptsAPartNumberInRange(string partNumber) {
		// Send one numbered part of a file.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"file_upload","id":"valid-id","status":"uploaded"}""");
		using var data = new MemoryStream();
		var client = new FileUploadsClient(transport);
		var request = SendFileUploadRequest.Create("valid-id", new FileData { FileName = "testfile.txt", Data = data, ContentType = "text/plain" }, partNumber);
		var upload = await client.SendAsync(request);

		// The call succeeded as a form posted to the upload, with the file and its part number.
		var sent = transport.Request;
		Assert.That(upload.Status, Is.EqualTo("uploaded"));
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/file_uploads/valid-id/send"));
		Assert.That(sent.ContentType, Is.EqualTo("multipart/form-data"));
		Assert.That(sent.Body, Does.Contain("name=file;").And.Contain($"name=part_number\r\n\r\n{partNumber}\r\n"));
	}

	/// <summary>A file without a part number is posted as a form with the file alone, and the upload is read from the reply.</summary>
	[Test]
	public async Task SendPostsTheFileAsAForm() {
		// Send a whole file in one part.
		var fileUploadId = "0d6d5b5e-6f4b-4f0e-9f38-2f2f8a3f6a11";
		using var transport = new ScriptedNotionClient().Answer($$"""{"object":"file_upload","id":"{{fileUploadId}}","status":"uploaded"}""");
		using var data = new MemoryStream();
		var client = new FileUploadsClient(transport);
		var request = SendFileUploadRequest.Create(fileUploadId, new FileData { FileName = "testfile.txt", Data = data, ContentType = "text/plain" });
		var upload = await client.SendAsync(request);

		// The reply was read.
		Assert.That(upload.Status, Is.EqualTo("uploaded"));
		Assert.That(upload.Id, Is.EqualTo(fileUploadId));

		// The call was a signed form posted to the upload, with the named file and no part number.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo($"/v1/file_uploads/{fileUploadId}/send"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(sent.ContentType, Is.EqualTo("multipart/form-data"));
		Assert.That(sent.Body, Does.Contain("name=file;").And.Contain("filename=testfile.txt").And.Contain("Content-Type: text/plain"));
		Assert.That(sent.Body, Does.Not.Contain("part_number"));
	}

	/// <summary>Uploads are listed with a GET whose query holds the page size, the cursor and the status.</summary>
	[Test]
	public async Task ListSendsThePagingAndStatusInTheQuery() {
		// Notion answers with two completed uploads.
		using var transport = new ScriptedNotionClient().Answer(
			"""
			{
				"object": "list",
				"results": [
					{ "object": "file_upload", "id": "file1", "status": "completed" },
					{ "object": "file_upload", "id": "file2", "status": "completed" }
				]
			}
			"""
		);
		var client = new FileUploadsClient(transport);
		var response = await client.ListAsync(new ListFileUploadsRequest { PageSize = 10, StartCursor = "cursor123", Status = "completed" });

		// Both uploads were read.
		Assert.That(response.Results.Select(upload => upload.Id), Is.EqualTo(new[] { "file1", "file2" }));

		// The call was a signed GET of the uploads with the three values in its query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/file_uploads"));
		Assert.That(sent.Query, Is.EqualTo("?page_size=10&start_cursor=cursor123&status=completed"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Listing uploads without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task ListRefusesAMissingRequest() {
		// List without a request.
		using var transport = new ScriptedNotionClient();
		var client = new FileUploadsClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.ListAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("request")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Fetching an upload whose ID is missing, empty or blank is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public async Task RetrieveRefusesAMissingFileUploadId(string fileUploadId) {
		// The request names no upload.
		using var transport = new ScriptedNotionClient();
		var client = new FileUploadsClient(transport);
		var request = new RetrieveFileUploadRequest { FileUploadId = fileUploadId };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RetrieveAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("FileUploadId")
				.And.Message.EqualTo("FileUploadId cannot be null or empty. (Parameter 'FileUploadId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>An upload is fetched with a GET of its own address and read from the reply.</summary>
	[Test]
	public async Task RetrieveReadsTheUpload() {
		// Notion answers with a completed upload.
		var fileUploadId = "6a0c3c59-70c4-4f3b-8a56-0a1d5f7f2c9e";
		using var transport = new ScriptedNotionClient().Answer(
			$$"""{"object":"file_upload","id":"{{fileUploadId}}","filename":"testfile.txt","status":"completed"}"""
		);
		var client = new FileUploadsClient(transport);
		var request = new RetrieveFileUploadRequest { FileUploadId = fileUploadId };
		var upload = await client.RetrieveAsync(request);

		// The reply was read.
		Assert.That(upload.Id, Is.EqualTo(fileUploadId));
		Assert.That(upload.FileName, Is.EqualTo("testfile.txt"));
		Assert.That(upload.Status, Is.EqualTo("completed"));

		// The call was a signed GET of the upload.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo($"/v1/file_uploads/{fileUploadId}"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>An upload in several parts is completed with a POST of its completion address that has no body, and is read from the reply.</summary>
	[Test]
	public async Task CompletePostsToTheUploadWithoutABody() {
		// Notion answers with the upload, now uploaded.
		var fileUploadId = "6a0c3c59-70c4-4f3b-8a56-0a1d5f7f2c9e";
		using var transport = new ScriptedNotionClient().Answer($$"""{"object":"file_upload","id":"{{fileUploadId}}","status":"uploaded"}""");
		var client = new FileUploadsClient(transport);
		var upload = await client.CompleteAsync(new CompleteFileUploadRequest { FileUploadId = fileUploadId });

		// The reply was read.
		Assert.That(upload.Id, Is.EqualTo(fileUploadId));
		Assert.That(upload.Status, Is.EqualTo("uploaded"));

		// The call was a signed POST of the upload's completion address without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo($"/v1/file_uploads/{fileUploadId}/complete"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(sent.Body, Is.Null);
	}

	/// <summary>Completing an upload whose ID is missing or empty is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	public async Task CompleteRefusesAMissingFileUploadId(string fileUploadId) {
		// The request names no upload.
		using var transport = new ScriptedNotionClient();
		var client = new FileUploadsClient(transport);
		var request = new CompleteFileUploadRequest { FileUploadId = fileUploadId };

		// The ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CompleteAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("FileUploadId")
				.And.Message.EqualTo("FileUploadId cannot be null or empty. (Parameter 'FileUploadId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}
}

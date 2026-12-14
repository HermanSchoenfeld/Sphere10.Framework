// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>Downloads from a server this fixture runs on the loopback address, which answers every request with one given response.</summary>
[TestFixture]
[NonParallelizable]
public class DownloaderTests {
	private string _folder;

	[SetUp]
	public void SetUp() {
		_folder = Path.Combine(Path.GetTempPath(), "downloader-tests-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(_folder);
	}

	[TearDown]
	public void TearDown() => Directory.Delete(_folder, true);

	[Test]
	public async Task ASuccessfulAnswerIsWrittenWithItsMediaType() {
		var destination = Path.Combine(_folder, "picture.png");
		var mimeType = await Download(Response(200, "OK", "image/png", "PNG-BYTES"), destination);
		Assert.That(mimeType, Is.EqualTo("image/png"));
		Assert.That(await File.ReadAllTextAsync(destination), Is.EqualTo("PNG-BYTES"));
	}

	[Test]
	public async Task AShorterDownloadReplacesTheWholeFile() {
		var destination = Path.Combine(_folder, "picture.png");
		await File.WriteAllTextAsync(destination, "A MUCH LONGER EARLIER CONTENT");
		await Download(Response(200, "OK", "image/png", "NEW"), destination);
		Assert.That(await File.ReadAllTextAsync(destination), Is.EqualTo("NEW"));
	}

	[Test]
	public async Task AnErrorAnswerThrowsAndLeavesTheFileAsItWas() {
		// A storage service answers a file that is gone with an XML description of the error.
		var destination = Path.Combine(_folder, "picture.png");
		await File.WriteAllTextAsync(destination, "EARLIER");
		var error = Response(404, "Not Found", "application/xml", "<Error><Code>NoSuchKey</Code></Error>");
		var thrown = await Assert.ThrowsAsync<HttpRequestException>(async () => await Download(error, destination));
		Assert.That(thrown.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
		Assert.That(await File.ReadAllTextAsync(destination), Is.EqualTo("EARLIER"));
	}

	[Test]
	public async Task AnErrorAnswerCreatesNoFile() {
		var destination = Path.Combine(_folder, "picture.png");
		await Assert.ThrowsAsync<HttpRequestException>(async () => await Download(Response(403, "Forbidden", "application/xml", "<Error/>"), destination));
		Assert.That(File.Exists(destination), Is.False);
	}

	[Test]
	public async Task TheSynchronousDownloadWritesTheWholeAnswerAndThrowsOnAnError() {
		var destination = Path.Combine(_folder, "picture.png");
		await Serve(Response(200, "OK", "image/png", "PNG-BYTES"), url => Tools.Web.Downloader.DownloadFile(url, destination, out _));
		Assert.That(await File.ReadAllTextAsync(destination), Is.EqualTo("PNG-BYTES"));
		await Assert.ThrowsAsync<HttpRequestException>(
			async () => await Serve(Response(404, "Not Found", "application/xml", "<Error/>"), url => Tools.Web.Downloader.DownloadFile(url, destination, out _))
		);
		Assert.That(await File.ReadAllTextAsync(destination), Is.EqualTo("PNG-BYTES"));
	}

	private static async Task<string> Download(string response, string destination) {
		string mimeType = null;
		await Serve(response, async url => mimeType = await Tools.Web.Downloader.DownloadFileAsync(url, destination));
		return mimeType;
	}

	private static Task Serve(string response, Action<string> download) => Serve(response, url => { download(url); return Task.CompletedTask; });

	// Answers one request with the response, while the download runs against it.
	private static async Task Serve(string response, Func<string, Task> download) {
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		using var stop = Tools.Scope.ExecuteOnDispose(listener.Stop);
		var url = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/picture.png";
		var server = Answer(listener, response);
		await download(url);
		await server;
	}

	private static async Task Answer(TcpListener listener, string response) {
		using var client = await listener.AcceptTcpClientAsync();
		await using var stream = client.GetStream();
		// The request ends with an empty line, after which the response is sent and the connection closed.
		var request = new StringBuilder();
		var buffer = new byte[1024];
		while (!request.ToString().Contains("\r\n\r\n")) {
			var read = await stream.ReadAsync(buffer);
			if (read == 0)
				break;
			request.Append(Encoding.ASCII.GetString(buffer, 0, read));
		}
		var bytes = Encoding.ASCII.GetBytes(response);
		await stream.WriteAsync(bytes);
	}

	private static string Response(int status, string reason, string mediaType, string body)
		=> $"HTTP/1.1 {status} {reason}\r\nContent-Type: {mediaType}\r\nContent-Length: {Encoding.ASCII.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";
}

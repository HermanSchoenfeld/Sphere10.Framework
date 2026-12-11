// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// <see cref="RestClient"/> builds each request from the base URL, the query, the headers and the body of the call, reads the reply
/// as the requested type, reports a refused request and its own time limit as errors, and releases its HTTP handler when disposed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class RestClientTests {

	/// <summary>A GET goes to the base URL plus the path, with repeated names kept and valueless parameters left out.</summary>
	[Test]
	public async Task GetBuildsTheAddressAndReadsTheReply() {
		// Ask with a name that repeats and a parameter without a value.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, """{"name":"a","count":2}"""));
		var query = new[] {
			new KeyValuePair<string, string>("tag", "x"),
			new KeyValuePair<string, string>("tag", "y z"),
			new KeyValuePair<string, string>("cursor", null)
		};
		var reply = await client.GetAsync<Reply>("/items", query);

		// The reply was read and the address holds both tags.
		var request = client.Requests.Single();
		Assert.That(reply.Name, Is.EqualTo("a"));
		Assert.That(reply.Count, Is.EqualTo(2));
		Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(request.Url, Is.EqualTo("https://api.test/base/items?tag=x&tag=y+z"));
		Assert.That(request.Body, Is.Null);
	}

	/// <summary>A dictionary is still accepted as the query, as callers written before the query could repeat a name pass it.</summary>
	[Test]
	public async Task DictionaryIsAcceptedAsTheQuery() {
		// Ask with a dictionary.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));
		await client.GetAsync<Reply>("items", new Dictionary<string, string> { ["key"] = "value" });

		// Its entry is in the address.
		Assert.That(client.Requests.Single().Url, Is.EqualTo("https://api.test/base/items?key=value"));
	}

	/// <summary>POST and PATCH write an object as camel-case JSON without its nulls.</summary>
	[TestCase("POST")]
	[TestCase("PATCH")]
	public async Task BodyObjectIsWrittenAsJson(string method) {
		// Send an object with a null member.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, """{"name":"done"}"""));
		var body = new { FirstName = "Ada", Missing = (string)null };
		var reply = method == "POST" ? await client.PostAsync<Reply>("people", body) : await client.PatchAsync<Reply>("people", body);

		// The request holds the JSON and the reply was read.
		var request = client.Requests.Single();
		Assert.That(request.Method.Method, Is.EqualTo(method));
		Assert.That(request.ContentType, Is.EqualTo("application/json"));
		Assert.That(request.Body, Is.EqualTo("""{"firstName":"Ada"}"""));
		Assert.That(reply.Name, Is.EqualTo("done"));
	}

	/// <summary>A null body sends a request without content, not the JSON text of null.</summary>
	[Test]
	public async Task NullBodySendsNoContent() {
		// Post nothing.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));
		await client.PostAsync<Reply>("complete", null);

		// The request has no body.
		Assert.That(client.Requests.Single().Body, Is.Null);
		Assert.That(client.Requests.Single().ContentType, Is.Null);
	}

	/// <summary>HTTP content given as the body is sent as it is, such as the parts of a form.</summary>
	[Test]
	public async Task ContentBodyIsSentAsItIs() {
		// Post a form with one part.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));
		using var form = new MultipartFormDataContent { { new StringContent("7"), "part_number" } };
		await client.PostAsync<Reply>("upload", form);

		// The form arrived, not JSON.
		var request = client.Requests.Single();
		Assert.That(request.ContentType, Is.EqualTo("multipart/form-data"));
		Assert.That(request.Body, Does.Contain("name=part_number").And.Contain("7"));
	}

	/// <summary>DELETE reads a reply when one is asked for and ignores it otherwise.</summary>
	[Test]
	public async Task DeleteReadsTheReplyWhenAskedTo() {
		// Delete twice, once for the reply.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, """{"name":"gone"}"""));
		var reply = await client.DeleteAsync<Reply>("items/1");
		await client.DeleteAsync("items/2");

		// Both were sent as deletes and the first reply was read.
		Assert.That(reply.Name, Is.EqualTo("gone"));
		Assert.That(client.Requests.Select(request => request.Method), Is.All.EqualTo(HttpMethod.Delete));
		Assert.That(client.Requests.Select(request => request.Url), Is.EqualTo(new[] { "https://api.test/base/items/1", "https://api.test/base/items/2" }));
	}

	/// <summary>A header of the call replaces the header the client prepares for every request.</summary>
	[Test]
	public async Task CallHeaderReplacesThePreparedHeader() {
		// The client prepares X-Prepared, and the call gives its own value and one more header.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));
		await client.GetAsync<Reply>("items");
		await client.GetAsync<Reply>("items", headers: new Dictionary<string, string> { ["X-Prepared"] = "call", ["X-Extra"] = "1" });

		// The first request has the default, the second the call's value alone.
		Assert.That(client.Requests[0].Headers["X-Prepared"], Is.EqualTo("default"));
		Assert.That(client.Requests[1].Headers["X-Prepared"], Is.EqualTo("call"));
		Assert.That(client.Requests[1].Headers["X-Extra"], Is.EqualTo("1"));
	}

	/// <summary>An answer that reports an error is thrown with its status and body.</summary>
	[Test]
	public async Task RefusedRequestThrowsWithTheStatusAndBody() {
		// The server refuses the request.
		using var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.NotFound, "no such item"));

		// The error names the status and quotes the answer.
		await Assert.ThatAsync(
			async () => await client.GetAsync<Reply>("items/9"),
			Throws.TypeOf<InvalidOperationException>().With.Message.Contains("NotFound").And.Message.Contains("no such item")
		);
	}

	/// <summary>An attempt that outlasts the client's time limit fails as a timeout, not as a cancellation.</summary>
	[Test]
	public async Task TimeLimitIsReportedAsATimeout() {
		// The server never answers and the client waits 50 ms.
		using var client = new ScriptedRestClient(ScriptedRestClient.NoAnswer()) { RequestTimeout = TimeSpan.FromMilliseconds(50) };

		// The call ends with a timeout that names the request.
		await Assert.ThatAsync(async () => await client.GetAsync<Reply>("slow"), Throws.TypeOf<TimeoutException>().With.Message.Contains("GET").And.Message.Contains("/base/slow"));
	}

	/// <summary>The caller's own cancellation stays a cancellation, also while a time limit is set.</summary>
	[Test]
	public async Task CallerCancellationStaysACancellation() {
		// The server never answers, the limit is far away and the caller gives up after 50 ms.
		using var client = new ScriptedRestClient(ScriptedRestClient.NoAnswer()) { RequestTimeout = TimeSpan.FromSeconds(30) };
		using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

		// The call ends as cancelled.
		await Assert.ThatAsync(async () => await client.GetAsync<Reply>("slow", cancellationToken: cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
	}

	/// <summary>Disposing releases the handler once, and the client refuses further calls.</summary>
	[Test]
	public async Task DisposeReleasesTheHandlerOnce() {
		// Use the client, then dispose it twice.
		var client = new ScriptedRestClient(ScriptedRestClient.Answer(HttpStatusCode.OK, "{}"));
		await client.GetAsync<Reply>("items");
		client.Dispose();
		client.Dispose();

		// The handler it created was released once, and a new call is refused.
		Assert.That(client.HandlerDisposals, Is.EqualTo(1));
		await Assert.ThatAsync(async () => await client.GetAsync<Reply>("items"), Throws.TypeOf<ObjectDisposedException>());
	}

	#region Inner Types

	/// <summary>The reply the scripted server gives.</summary>
	public class Reply {

		/// <summary>A text member.</summary>
		public string Name { get; set; }

		/// <summary>A numeric member.</summary>
		public int Count { get; set; }
	}

	#endregion
}

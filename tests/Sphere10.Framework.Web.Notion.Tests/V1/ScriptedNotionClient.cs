// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Net;
using System.Net.Http;
using Newtonsoft.Json;
using Sphere10.Framework.Application;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// The Notion transport with the network replaced by a script. Each request takes the next queued answer, the last answer serves every
/// request after it, and what was sent is kept in <see cref="Requests"/>. Everything above the HTTP handler is the real transport, so
/// the token, the API version, serialization and the error mapping are exercised as in production.
/// </summary>
public sealed class ScriptedNotionRestClient : NotionRestClient {

	/// <summary>The token the scripted transport signs its requests with.</summary>
	public const string Token = "secret_test_token";

	/// <summary>The address the scripted transport sends to.</summary>
	public const string ServerUrl = "https://notion.test/";

	private readonly ScriptedHttpHandler _handler = new();

	/// <summary>Creates a transport with an empty script.</summary>
	/// <param name="retryPolicy">Decides which failed requests are sent again, or null to send each request once.</param>
	public ScriptedNotionRestClient(IRestRetryPolicy retryPolicy = null)
		: base(new NotionClientOptions { AuthToken = Token, BaseUrl = ServerUrl, RetryPolicy = retryPolicy }) {
	}

	/// <summary>The requests sent so far, in order.</summary>
	public SentRequest[] Requests => _handler.Requests;

	/// <summary>The only request sent so far. Fails when none or several were sent.</summary>
	public SentRequest Request => Requests.Single();

	/// <summary>The settings the transport writes request bodies with, for a test that checks how a model is written.</summary>
	public JsonSerializerSettings SerializerSettings => _defaultSerializerSettings;

	/// <summary>Adds an answer to the script.</summary>
	/// <param name="json">The body, or null for none.</param>
	/// <param name="status">The HTTP status.</param>
	/// <returns>The transport, for adding further answers.</returns>
	public ScriptedNotionRestClient Answer(string json, HttpStatusCode status = HttpStatusCode.OK) {
		_handler.Answer(json, status);
		return this;
	}

	/// <inheritdoc />
	protected override HttpMessageHandler CreateHttpMessageHandler()
		=> _handler;
}

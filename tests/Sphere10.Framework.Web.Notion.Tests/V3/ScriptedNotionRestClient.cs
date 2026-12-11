// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using Sphere10.Framework.Application;
using Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion.Tests.V3;

/// <summary>
/// The transport of the private API with the network replaced by a script. Everything above the HTTP handler is the real transport,
/// so the session cookie, serialization and the error mapping are exercised as in production.
/// </summary>
public sealed class ScriptedNotionRestClient : NotionRestClient {

	/// <summary>The session token the scripted transport sends unless a test chooses another.</summary>
	public const string TokenV2 = "v2_test_token";

	/// <summary>The address the scripted transport sends to.</summary>
	public const string ServerUrl = "https://notion.test/api/v3";

	private readonly ScriptedHttpHandler _handler = new();

	/// <summary>Creates a transport with an empty script.</summary>
	/// <param name="tokenV2">The session token, or null for a client that reads public pages only.</param>
	/// <param name="activeUserId">The user to act as, or null for the token's own.</param>
	/// <param name="retryPolicy">Decides which failed requests are sent again, or null to send each request once.</param>
	public ScriptedNotionRestClient(string tokenV2 = TokenV2, string activeUserId = null, IRestRetryPolicy retryPolicy = null)
		: base(new NotionClientOptions { TokenV2 = tokenV2, ActiveUserId = activeUserId, BaseUrl = ServerUrl, RetryPolicy = retryPolicy }) {
	}

	/// <summary>The requests sent so far, in order.</summary>
	public SentRequest[] Requests => _handler.Requests;

	/// <summary>The only request sent so far. Fails when none or several were sent.</summary>
	public SentRequest Request => Requests.Single();

	/// <summary>The requests sent to one endpoint so far, in order.</summary>
	/// <param name="endpoint">The name of the endpoint, such as <c>queryCollection</c>.</param>
	public SentRequest[] RequestsTo(string endpoint)
		=> Requests.Where(request => request.Path.EndsWith("/" + endpoint, StringComparison.Ordinal)).ToArray();

	/// <summary>Adds an answer for requests to any endpoint that has no answers of its own.</summary>
	/// <param name="json">The body, or null for none.</param>
	/// <param name="status">The HTTP status.</param>
	/// <returns>The transport, for adding further answers.</returns>
	public ScriptedNotionRestClient Answer(string json, HttpStatusCode status = HttpStatusCode.OK) {
		_handler.Answer(json, status);
		return this;
	}

	/// <summary>Adds an answer for the requests to one endpoint.</summary>
	/// <param name="endpoint">The name of the endpoint, such as <c>queryCollection</c>.</param>
	/// <param name="json">The body, or null for none.</param>
	/// <param name="status">The HTTP status.</param>
	/// <returns>The transport, for adding further answers.</returns>
	public ScriptedNotionRestClient AnswerTo(string endpoint, string json, HttpStatusCode status = HttpStatusCode.OK) {
		_handler.Answer(json, status, "/" + endpoint);
		return this;
	}

	/// <inheritdoc />
	protected override HttpMessageHandler CreateHttpMessageHandler()
		=> _handler;
}

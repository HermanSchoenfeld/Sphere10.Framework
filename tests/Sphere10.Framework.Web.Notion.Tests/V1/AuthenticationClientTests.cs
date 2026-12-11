// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="AuthenticationClient.IntrospectTokenAsync"/> refuses a request without its token or without the OAuth client's ID and
/// secret before anything is sent, and posts a complete request signed with that ID and secret instead of the integration's token.
/// Creating and revoking a token refuse a missing request, and post theirs to their endpoints under Notion's names with the same
/// signature. The cases follow the authentication tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class AuthenticationClientTests {

	/// <summary>Creating a token without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task CreateTokenRefusesAMissingRequest() {
		// Create a token without a request.
		using var transport = new ScriptedNotionClient();
		var client = new AuthenticationClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.CreateTokenAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("createTokenRequest")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>The code of an authorization is posted to the token endpoint with basic authentication, and the tokens are read from the reply.</summary>
	[Test]
	public async Task CreateTokenPostsTheCodeWithBasicAuthentication() {
		// Notion answers with a pair of tokens for a workspace.
		using var transport = new ScriptedNotionClient().Answer(
			"""
			{
				"access_token": "mockAccessToken",
				"refresh_token": "mockRefreshToken",
				"token_type": "bearer",
				"bot_id": "mockBotId",
				"workspace_icon": "mockWorkspaceIcon",
				"workspace_id": "mockWorkspaceId",
				"workspace_name": "mockWorkspaceName"
			}
			"""
		);
		var client = new AuthenticationClient(transport);
		var request = new CreateTokenRequest {
			Code = "validCode",
			RedirectUri = "https://example.com/return",
			ExternalAccount = new ExternalAccount { Key = "accountKey", Name = "accountName" },
			ClientId = "validClientId",
			ClientSecret = "validClientSecret"
		};
		var response = await client.CreateTokenAsync(request);

		// The reply was read.
		Assert.That(response.AccessToken, Is.EqualTo("mockAccessToken"));
		Assert.That(response.RefreshToken, Is.EqualTo("mockRefreshToken"));
		Assert.That(response.TokenType, Is.EqualTo("bearer"));
		Assert.That(response.BotId, Is.EqualTo("mockBotId"));
		Assert.That(response.WorkspaceIcon, Is.EqualTo("mockWorkspaceIcon"));
		Assert.That(response.WorkspaceId, Is.EqualTo("mockWorkspaceId"));
		Assert.That(response.WorkspaceName, Is.EqualTo("mockWorkspaceName"));

		// The code went to the token endpoint, signed by the client's ID and secret. The body holds the grant and nothing of the client.
		var sent = transport.Request;
		var expected = """
			{
				"grant_type": "authorization_code",
				"code": "validCode",
				"redirect_uri": "https://example.com/return",
				"external_account": { "key": "accountKey", "name": "accountName" }
			}
			""";
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/oauth/token"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("validClientId:validClientSecret"))));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Revoking a token without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task RevokeTokenRefusesAMissingRequest() {
		// Revoke without a request.
		using var transport = new ScriptedNotionClient();
		var client = new AuthenticationClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RevokeTokenAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("revokeTokenRequest")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A token is revoked with a POST to the revocation endpoint with basic authentication, whose body holds the token alone.</summary>
	[Test]
	public async Task RevokeTokenPostsTheTokenWithBasicAuthentication() {
		// Notion answers a revocation with an empty object.
		using var transport = new ScriptedNotionClient().Answer("{}");
		var client = new AuthenticationClient(transport);
		await client.RevokeTokenAsync(new RevokeTokenRequest { Token = "validToken", ClientId = "validClientId", ClientSecret = "validClientSecret" });

		// The token went to the revocation endpoint, signed by the client's ID and secret in place of the integration's token.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/oauth/revoke"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("validClientId:validClientSecret"))));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"token":"validToken"}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>A missing request is refused under the name of its parameter.</summary>
	[Test]
	public async Task IntrospectTokenRefusesAMissingRequest() {
		// Introspect without a request.
		using var transport = new ScriptedNotionClient();
		var client = new AuthenticationClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.IntrospectTokenAsync(null),
			Throws.TypeOf<ArgumentNullException>()
				.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("introspectTokenRequest")
				.And.Message.EqualTo("Argument must not be null (Parameter 'introspectTokenRequest')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A request whose token is missing or blank is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public async Task IntrospectTokenRefusesAMissingToken(string token) {
		// Only the token is unusable.
		using var transport = new ScriptedNotionClient();
		var client = new AuthenticationClient(transport);
		var request = new IntrospectTokenRequest { Token = token, ClientId = "validClientId", ClientSecret = "validClientSecret" };

		// The token is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.IntrospectTokenAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("Token")
				.And.Message.EqualTo("Token must be provided. (Parameter 'Token')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A request whose client ID is missing or blank is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public async Task IntrospectTokenRefusesAMissingClientId(string clientId) {
		// Only the client ID is unusable.
		using var transport = new ScriptedNotionClient();
		var client = new AuthenticationClient(transport);
		var request = new IntrospectTokenRequest { Token = "validToken", ClientId = clientId, ClientSecret = "validClientSecret" };

		// The client ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.IntrospectTokenAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("ClientId")
				.And.Message.EqualTo("ClientId must be provided. (Parameter 'ClientId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A request whose client secret is missing or blank is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public async Task IntrospectTokenRefusesAMissingClientSecret(string clientSecret) {
		// Only the client secret is unusable.
		using var transport = new ScriptedNotionClient();
		var client = new AuthenticationClient(transport);
		var request = new IntrospectTokenRequest { Token = "validToken", ClientId = "validClientId", ClientSecret = clientSecret };

		// The client secret is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.IntrospectTokenAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("ClientSecret")
				.And.Message.EqualTo("ClientSecret must be provided. (Parameter 'ClientSecret')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A complete request is posted to the introspection endpoint with basic authentication, and the reply is read.</summary>
	[Test]
	public async Task IntrospectTokenPostsTheTokenWithBasicAuthentication() {
		// Notion answers that the token is active.
		using var transport = new ScriptedNotionClient().Answer("""{"active":true,"scope":"read write","iat":1765411200}""");
		var client = new AuthenticationClient(transport);
		var request = new IntrospectTokenRequest { Token = "validToken", ClientId = "validClientId", ClientSecret = "validClientSecret" };
		var response = await client.IntrospectTokenAsync(request);

		// The reply was read.
		Assert.That(response.IsActive, Is.True);
		Assert.That(response.Scope, Is.EqualTo("read write"));
		Assert.That(response.Iat, Is.EqualTo(1765411200));

		// The token went to the introspection endpoint, signed by the client's ID and secret in place of the integration's token.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/oauth/introspect"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("validClientId:validClientSecret"))));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(JObject.Parse(sent.Body).Value<string>("token"), Is.EqualTo("validToken"));
	}

	/// <summary>The client's ID and secret sign the call in its header and are not repeated in its body.</summary>
	[TestCaseSource(nameof(CallsSignedByTheClient))]
	public async Task TheClientsSecretTravelsOnlyInTheHeader(Func<AuthenticationClient, Task> call) {
		// Make the call with a client whose ID and secret are easy to find.
		using var transport = new ScriptedNotionClient().Answer("{}");
		await call(new AuthenticationClient(transport));

		// Both are in the header, encoded, and neither is in the body.
		var sent = transport.Request;
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("theClientId:theClientSecret"))));
		Assert.That(sent.Body, Does.Not.Contain("theClientId").And.Not.Contain("theClientSecret"));
	}

	/// <summary>Each call that the OAuth client signs with its ID and secret.</summary>
	private static IEnumerable<TestCaseData> CallsSignedByTheClient() {
		yield return new TestCaseData((Func<AuthenticationClient, Task>)(client =>
			client.CreateTokenAsync(new CreateTokenRequest { Code = "code", RedirectUri = "https://example.com/return", ClientId = "theClientId",
				ClientSecret = "theClientSecret" })
		)).SetArgDisplayNames("CreateToken");
		yield return new TestCaseData((Func<AuthenticationClient, Task>)(client =>
			client.IntrospectTokenAsync(new IntrospectTokenRequest { Token = "token", ClientId = "theClientId", ClientSecret = "theClientSecret" })
		)).SetArgDisplayNames("IntrospectToken");
		yield return new TestCaseData((Func<AuthenticationClient, Task>)(client =>
			client.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = "refresh", ClientId = "theClientId", ClientSecret = "theClientSecret" })
		)).SetArgDisplayNames("RefreshToken");
		yield return new TestCaseData((Func<AuthenticationClient, Task>)(client =>
			client.RevokeTokenAsync(new RevokeTokenRequest { Token = "token", ClientId = "theClientId", ClientSecret = "theClientSecret" })
		)).SetArgDisplayNames("RevokeToken");
	}
}

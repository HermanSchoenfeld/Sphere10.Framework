// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="AuthenticationClient.RefreshTokenAsync"/> refuses a request without its refresh token or without the OAuth client's ID
/// before anything is sent, and posts a complete request with basic authentication and reads the new tokens from the reply. The cases
/// follow the refresh token tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class RefreshTokenApiTests {

	/// <summary>A missing request is refused under the name of its parameter.</summary>
	[Test]
	public async Task RefreshTokenRefusesAMissingRequest() {
		// Refresh without a request.
		using var transport = new ScriptedNotionRestClient();
		var client = new AuthenticationClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RefreshTokenAsync(null),
			Throws.TypeOf<ArgumentNullException>()
				.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("refreshTokenRequest")
				.And.Message.EqualTo("Argument must not be null (Parameter 'refreshTokenRequest')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A request whose refresh token is missing or blank is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public async Task RefreshTokenRefusesAMissingRefreshToken(string refreshToken) {
		// Only the refresh token is unusable.
		using var transport = new ScriptedNotionRestClient();
		var client = new AuthenticationClient(transport);
		var request = new RefreshTokenRequest { RefreshToken = refreshToken, ClientId = "validClientId", ClientSecret = "validClientSecret" };

		// The refresh token is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RefreshTokenAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("RefreshToken")
				.And.Message.EqualTo("RefreshToken is required. (Parameter 'RefreshToken')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A request whose client ID is missing or blank is refused.</summary>
	[TestCase(null)]
	[TestCase("")]
	[TestCase("   ")]
	public async Task RefreshTokenRefusesAMissingClientId(string clientId) {
		// Only the client ID is unusable.
		using var transport = new ScriptedNotionRestClient();
		var client = new AuthenticationClient(transport);
		var request = new RefreshTokenRequest { RefreshToken = "validRefreshToken", ClientId = clientId, ClientSecret = "validClientSecret" };

		// The client ID is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RefreshTokenAsync(request),
			Throws.TypeOf<ArgumentException>()
				.With.Property(nameof(ArgumentException.ParamName)).EqualTo("ClientId")
				.And.Message.EqualTo("ClientId must be provided. (Parameter 'ClientId')")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A complete request is posted to the token endpoint with basic authentication, and the new tokens are read from the reply.</summary>
	[Test]
	public async Task RefreshTokenPostsTheRefreshTokenAndReadsTheNewTokens() {
		// Notion answers with a new pair of tokens for a workspace.
		using var transport = new ScriptedNotionRestClient().Answer(
			"""
			{
				"access_token": "mockAccessToken",
				"refresh_token": "mockRefreshToken",
				"bot_id": "mockBotId",
				"duplicated_template_id": "mockDuplicatedTemplateId",
				"owner": { "workspace": true },
				"workspace_icon": "mockWorkspaceIcon",
				"workspace_name": "mockWorkspaceName",
				"workspace_id": "mockWorkspaceId"
			}
			"""
		);
		var client = new AuthenticationClient(transport);
		var request = new RefreshTokenRequest { RefreshToken = "validRefreshToken", ClientId = "validClientId", ClientSecret = "validClientSecret" };
		var response = await client.RefreshTokenAsync(request);

		// The reply was read.
		Assert.That(response.AccessToken, Is.EqualTo("mockAccessToken"));
		Assert.That(response.RefreshToken, Is.EqualTo("mockRefreshToken"));
		Assert.That(response.BotId, Is.EqualTo("mockBotId"));
		Assert.That(response.DuplicatedTemplateId, Is.EqualTo("mockDuplicatedTemplateId"));
		Assert.That(response.Owner.Workspace, Is.True);
		Assert.That(response.WorkspaceIcon, Is.EqualTo("mockWorkspaceIcon"));
		Assert.That(response.WorkspaceName, Is.EqualTo("mockWorkspaceName"));
		Assert.That(response.WorkspaceId, Is.EqualTo("mockWorkspaceId"));

		// The refresh token went to the token endpoint, signed by the client's ID and secret in place of the integration's token.
		var sent = transport.Request;
		var body = JObject.Parse(sent.Body);
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.AuthenticationUrls.RefreshToken()));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("validClientId:validClientSecret"))));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(body.Value<string>("grant_type"), Is.EqualTo("refresh_token"));
		Assert.That(body.Value<string>("refresh_token"), Is.EqualTo("validRefreshToken"));
	}
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="UsersClient"/> fetches users from their endpoints with the integration's token and the API version, puts the paging
/// values that were given into the query, refuses a missing user ID before anything is sent, and reads Notion's recorded replies as
/// people and bots, a bot with the owner its reply names. The cases that read a recorded reply follow the user tests of the Notion
/// SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class UsersClientTests {

	/// <summary>The users of a workspace are fetched with a GET and read as a person and a bot.</summary>
	[Test]
	public async Task ListReadsAPersonAndABot() {
		// Notion answers with a recorded person and a recorded bot.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("ListUsersResponse.json"));
		var client = new UsersClient(transport);
		var users = (await client.ListAsync()).Results;

		// The first user is the person with an email and no bot.
		Assert.That(users, Has.Count.EqualTo(2));
		Assert.That(users[0].Id, Is.EqualTo("5e37c1b4-630f-4e81-bd6b-296af31e345f"));
		Assert.That(users[0].Name, Is.EqualTo("Vedant Koditkar"));
		Assert.That(users[0].Type, Is.EqualTo("person"));
		Assert.That(users[0].Person.Email, Is.EqualTo("vedkoditkar@gmail.com"));
		Assert.That(users[0].Bot, Is.Null);

		// The second user is the bot, which is no person.
		Assert.That(users[1].Id, Is.EqualTo("590693f3-797f-4970-98ff-7284106393e5"));
		Assert.That(users[1].Name, Is.EqualTo("Test"));
		Assert.That(users[1].Type, Is.EqualTo("bot"));
		Assert.That(users[1].Person, Is.Null);

		// The call was a signed GET of the users, without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/users"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The cursor and the page size of a request for users travel in the query.</summary>
	[Test]
	public async Task ListSendsThePagingValuesGiven() {
		// Ask for the users from a cursor, fifty to a page.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("ListUsersResponse.json"));
		var client = new UsersClient(transport);
		var users = (await client.ListAsync(new ListUsersRequest { StartCursor = "cursor123", PageSize = 50 })).Results;

		// The recorded page was read.
		Assert.That(users, Has.Count.EqualTo(2));

		// The call was a GET of the users without a body, whose query holds the two values.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/users"));
		Assert.That(sent.Query, Is.EqualTo("?start_cursor=cursor123&page_size=50"));
		Assert.That(sent.Body, Is.Null);
	}

	/// <summary>A page size that was not given stays out of the query while the cursor travels.</summary>
	[Test]
	public async Task ListLeavesAMissingPageSizeOutOfTheQuery() {
		// Ask for the users from a cursor and name no page size.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("ListUsersResponse.json"));
		var client = new UsersClient(transport);
		await client.ListAsync(new ListUsersRequest { StartCursor = "cursor123" });

		// The query holds the cursor alone.
		var sent = transport.Request;
		Assert.That(sent.Path, Is.EqualTo("/v1/users"));
		Assert.That(sent.Query, Is.EqualTo("?start_cursor=cursor123"));
	}

	/// <summary>Listing without a request fetches the first page, as listing without paging values does.</summary>
	[Test]
	public async Task ListWithoutARequestSendsNoQuery() {
		// List with a request that is missing.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("ListUsersResponse.json"));
		var client = new UsersClient(transport);
		var users = (await client.ListAsync((ListUsersRequest)null)).Results;

		// The recorded page was read, and the call was a GET of the users without a query.
		var sent = transport.Request;
		Assert.That(users, Has.Count.EqualTo(2));
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/users"));
		Assert.That(sent.Query, Is.Empty);
	}

	/// <summary>A user is fetched with a GET of its own address and read as a person.</summary>
	[Test]
	public async Task RetrieveReadsAPerson() {
		// Notion answers with a recorded person.
		var userId = "5e37c1b4-630f-4e81-bd6b-296af31e345f";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("RetrieveUserResponse.json"));
		var client = new UsersClient(transport);
		var user = await client.RetrieveAsync(userId);

		// The person was read with an email and no bot.
		Assert.That(user.Id, Is.EqualTo(userId));
		Assert.That(user.Name, Is.EqualTo("Vedant Koditkar"));
		Assert.That(user.Type, Is.EqualTo("person"));
		Assert.That(user.Person.Email, Is.EqualTo("vedkoditkar@gmail.com"));
		Assert.That(user.Bot, Is.Null);

		// The call was a signed GET of the user, without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo($"/v1/users/{userId}"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Fetching a user without an ID is refused, because the address would be that of the list of users.</summary>
	[TestCase("")]
	[TestCase(null)]
	public async Task RetrieveRefusesAMissingUserId(string userId) {
		// Fetch a user and name none.
		using var transport = new ScriptedNotionClient();
		var client = new UsersClient(transport);

		// The call fails as a bad argument before anything is sent.
		await Assert.ThatAsync(async () => await client.RetrieveAsync(userId), Throws.InstanceOf<ArgumentException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>The bot of an internal integration's token is read with the workspace as its owner.</summary>
	[Test]
	public async Task MeReadsABotOwnedByItsWorkspace() {
		// Notion answers with the recorded bot of an internal integration.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("MeResponse.json"));
		var client = new UsersClient(transport);
		var user = await client.MeAsync();

		// The bot has no avatar, is no person and is owned by its workspace.
		Assert.That(user.Id, Is.EqualTo("590693f3-797f-4970-98ff-7284106393e5"));
		Assert.That(user.Name, Is.EqualTo("Test"));
		Assert.That(user.AvatarUrl, Is.Null);
		Assert.That(user.Type, Is.EqualTo("bot"));
		Assert.That(user.Person, Is.Null);
		Assert.That(user.Bot, Is.Not.Null);
		Assert.That(user.Bot.Owner, Is.TypeOf<WorkspaceIntegrationOwner>());
		Assert.That(((WorkspaceIntegrationOwner)user.Bot.Owner).Workspace, Is.True);

		// The call was a signed GET of the token's own user, without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/users/me"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The bot of a user's token is read with that user as its owner.</summary>
	[Test]
	public async Task MeReadsABotOwnedByAUser() {
		// Notion answers with the recorded bot of a public integration that a user authorised.
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("MeUserLevelResponse.json"));
		var client = new UsersClient(transport);
		var user = await client.MeAsync();

		// The bot has no avatar, is no person and is owned by a user.
		Assert.That(user.Id, Is.EqualTo("16d84278-ab0e-484c-9bdd-b35da3bd8905"));
		Assert.That(user.Name, Is.EqualTo("pied piper"));
		Assert.That(user.AvatarUrl, Is.Null);
		Assert.That(user.Type, Is.EqualTo("bot"));
		Assert.That(user.Person, Is.Null);
		Assert.That(user.Bot, Is.Not.Null);
		Assert.That(user.Bot.Owner, Is.TypeOf<UserOwner>());

		// The owner is the person who authorised the integration.
		var owner = ((UserOwner)user.Bot.Owner).User;
		Assert.That(owner.Id, Is.EqualTo("5389a034-eb5c-47b5-8a9e-f79c99ef166c"));
		Assert.That(owner.Name, Is.EqualTo("christine makenotion"));
		Assert.That(owner.AvatarUrl, Is.Null);
		Assert.That(owner.Type, Is.EqualTo("person"));
		Assert.That(owner.Person.Email, Is.EqualTo("christine@makenotion.com"));
		Assert.That(owner.Bot, Is.Null);

		// The call was a signed GET of the token's own user.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/users/me"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Reads a recorded reply of the user endpoints from the output folder.</summary>
	/// <param name="fileName">The name of the file under <c>V1\Data\users</c>.</param>
	private static Task<string> ReadDataAsync(string fileName)
		=> File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V1", "Data", "users", fileName));
}

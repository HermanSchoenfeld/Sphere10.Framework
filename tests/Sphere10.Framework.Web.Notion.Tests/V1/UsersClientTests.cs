// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="UsersClient"/> fetches users from their endpoints with the integration's token and the API version, and reads Notion's
/// recorded replies as people and bots, a bot with the owner its reply names. The cases follow the user tests of the Notion SDK for
/// .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class UsersClientTests {

	/// <summary>The users of a workspace are fetched with a GET and read as a person and a bot.</summary>
	[Test]
	public async Task ListReadsAPersonAndABot() {
		// Notion answers with a recorded person and a recorded bot.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("ListUsersResponse.json"));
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

		// The call was a signed GET of the users.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.UsersApiUrls.List()));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A user is fetched with a GET of its own address and read as a person.</summary>
	[Test]
	public async Task RetrieveReadsAPerson() {
		// Notion answers with a recorded person.
		var userId = "5e37c1b4-630f-4e81-bd6b-296af31e345f";
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("RetrieveUserResponse.json"));
		var client = new UsersClient(transport);
		var user = await client.RetrieveAsync(userId);

		// The person was read with an email and no bot.
		Assert.That(user.Id, Is.EqualTo(userId));
		Assert.That(user.Name, Is.EqualTo("Vedant Koditkar"));
		Assert.That(user.Type, Is.EqualTo("person"));
		Assert.That(user.Person.Email, Is.EqualTo("vedkoditkar@gmail.com"));
		Assert.That(user.Bot, Is.Null);

		// The call was a signed GET of the user.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.UsersApiUrls.Retrieve(userId)));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The bot of an internal integration's token is read with the workspace as its owner.</summary>
	[Test]
	public async Task MeReadsABotOwnedByItsWorkspace() {
		// Notion answers with the recorded bot of an internal integration.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("MeResponse.json"));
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

		// The call was a signed GET of the token's own user.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.UsersApiUrls.Me()));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The bot of a user's token is read with that user as its owner.</summary>
	[Test]
	public async Task MeReadsABotOwnedByAUser() {
		// Notion answers with the recorded bot of a public integration that a user authorised.
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("MeUserLevelResponse.json"));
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
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.UsersApiUrls.Me()));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Reads a recorded reply of the user endpoints from the output folder.</summary>
	/// <param name="fileName">The name of the file under <c>V1\Data\users</c>.</param>
	private static Task<string> ReadDataAsync(string fileName)
		=> File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V1", "Data", "users", fileName));
}

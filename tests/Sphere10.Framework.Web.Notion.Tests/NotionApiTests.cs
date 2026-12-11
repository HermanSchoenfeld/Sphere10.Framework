// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Web.Notion.Tests;

/// <summary>Checks that the facade hands out the client of each API and ends the clients it owns.</summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class NotionApiTests {

	/// <summary>Checks that each client is created once, from its own options.</summary>
	[Test]
	public void EachClientIsCreatedOnceFromItsOptions() {
		// Two tokens, and addresses that no request is sent to.
		var options = new NotionApiOptions {
			V1 = { AuthToken = "secret_test_token", BaseUrl = "https://official.test/" },
			V3 = { TokenV2 = "v02-test-cookie", BaseUrl = "https://private.test/api/v3" }
		};
		using var notion = new NotionApi(options);

		// The same client answers every time it is asked for.
		Assert.That(notion.V1, Is.Not.Null.And.SameAs(notion.V1));
		Assert.That(notion.V3, Is.Not.Null.And.SameAs(notion.V3));
		Assert.That(notion.HasPrivateSession, Is.True);
	}

	/// <summary>Checks that the private API counts as signed only with the cookie of a user.</summary>
	/// <param name="tokenV2">The cookie given.</param>
	/// <param name="expected">Whether a private session is reported.</param>
	[TestCase("v02-test-cookie", true)]
	[TestCase(null, false)]
	[TestCase(" ", false)]
	public void APrivateSessionNeedsTheCookieOfAUser(string tokenV2, bool expected) {
		// No client is asked for, so none is created.
		using var notion = new NotionApi("secret_test_token", tokenV2);
		Assert.That(notion.HasPrivateSession, Is.EqualTo(expected));
	}

	/// <summary>Checks that clients made elsewhere end with the facade only when it owns them.</summary>
	/// <param name="ownsClients">Whether the facade owns the clients.</param>
	[TestCase(true)]
	[TestCase(false)]
	public async Task ClientsMadeElsewhereEndWithTheFacadeOnlyWhenItOwnsThem(bool ownsClients) {
		// Two clients that answer without a network, combined and then let go.
		using var official = new V1.ScriptedNotionClient().Answer("{\"object\":\"page\",\"id\":\"page-1\"}");
		using var privateClient = new V3.ScriptedNotionClient().Answer("{}");
		using (var notion = new NotionApi(official, privateClient, hasPrivateSession: true, ownsClients)) {
			Assert.That(notion.V1, Is.SameAs(official));
			Assert.That(notion.V3, Is.SameAs(privateClient));
		}

		// An owned client refuses the next call, and one left to its creator still answers.
		if (ownsClients) {
			Assert.That(async () => await official.Pages.RetrieveAsync("page-1"), Throws.InstanceOf<ObjectDisposedException>());
			Assert.That(async () => await privateClient.PostAsync<JObject>("getSpaces", new JObject()), Throws.InstanceOf<ObjectDisposedException>());
		} else {
			Assert.That((await official.Pages.RetrieveAsync("page-1")).Id, Is.EqualTo("page-1"));
			Assert.That(await privateClient.PostAsync<JObject>("getSpaces", new JObject()), Is.Not.Null);
		}
	}

	/// <summary>Checks that a facade whose clients were never asked for ends without creating them.</summary>
	[Test]
	public void AFacadeThatWasNeverUsedEndsQuietly() {
		// Disposing twice is as harmless as disposing once.
		var notion = new NotionApi("secret_test_token");
		Assert.That(notion.Dispose, Throws.Nothing);
		Assert.That(notion.Dispose, Throws.Nothing);
	}
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// The transport writes the source of a <see cref="SyncedBlockBlockRequest"/> in full. An original synced block states its missing
/// source as an explicit null, which the transport otherwise leaves out, and a copy names the block it is synced from. The cases
/// follow the synced block tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class SyncedBlockBlockRequestTests {

	/// <summary>A synced block without a source writes <c>synced_from</c> as null, although the transport leaves other nulls out.</summary>
	[Test]
	public void MissingSourceIsWrittenAsAnExplicitNull() {
		// An original synced block, which is synced from nothing.
		using var transport = new ScriptedNotionRestClient();
		var request = new SyncedBlockBlockRequest {
			SyncedBlock = new SyncedBlockBlockRequest.Data { SyncedFrom = null, Children = new List<ISyncedBlockChildrenRequest>() }
		};
		var json = JsonConvert.SerializeObject(request, transport.SerializerSettings);

		// The null is written.
		Assert.That(json, Does.Contain("\"synced_from\":null"));
	}

	/// <summary>A synced block that copies another writes the type and the ID of its source.</summary>
	[Test]
	public void SourceBlockIsWrittenWithItsTypeAndId() {
		// A copy that is synced from a block.
		using var transport = new ScriptedNotionRestClient();
		var request = new SyncedBlockBlockRequest {
			SyncedBlock = new SyncedBlockBlockRequest.Data {
				SyncedFrom = new SyncedBlockBlockRequest.Data.SyncedFromBlockId { Type = "block_id", BlockId = "abc123" },
				Children = new List<ISyncedBlockChildrenRequest>()
			}
		};
		var json = JsonConvert.SerializeObject(request, transport.SerializerSettings);

		// The source is an object with its type and block ID.
		Assert.That(json, Does.Contain("\"synced_from\":{"));
		Assert.That(json, Does.Contain("\"type\":\"block_id\""));
		Assert.That(json, Does.Contain("\"block_id\":\"abc123\""));
	}
}

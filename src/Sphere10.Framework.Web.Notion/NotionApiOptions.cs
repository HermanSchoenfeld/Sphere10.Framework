// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion;

/// <summary>What a <see cref="NotionApi"/> needs to reach Notion: the options of the client of each API.</summary>
public class NotionApiOptions {

	/// <summary>The options of the client of the official API, of which the token of the integration is needed to call it.</summary>
	public V1.NotionClientOptions V1 { get; set; } = new();

	/// <summary>
	/// The options of the client of the private API. Without the <c>token_v2</c> cookie of a user that client reads public pages only.
	/// </summary>
	public V3.NotionClientOptions V3 { get; set; } = new();
}

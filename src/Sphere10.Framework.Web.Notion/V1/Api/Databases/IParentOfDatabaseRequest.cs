// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The parent a database is created under or moved to, which is a page or the workspace.</summary>
public interface IParentOfDatabaseRequest {

	/// <summary>The kind of parent, which names the member that identifies it.</summary>
	[JsonProperty("type")]
	string Type { get; }
}

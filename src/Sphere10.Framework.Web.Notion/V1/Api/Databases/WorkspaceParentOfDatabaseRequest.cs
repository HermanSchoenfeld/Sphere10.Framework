// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names the workspace as the parent of a database, which puts the database at the top level.</summary>
public class WorkspaceParentOfDatabaseRequest : IParentOfDatabaseRequest {

	/// <summary>The kind of parent, always <c>workspace</c>.</summary>
	[JsonProperty("type")]
	public string Type => "workspace";

	/// <summary>Always true, as Notion expects for a workspace parent.</summary>
	[JsonProperty("workspace")]
	public bool Workspace => true;
}

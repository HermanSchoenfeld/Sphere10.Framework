// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The owner of an integration as a <see cref="RefreshTokenResponse"/> reports it, which is always the workspace.</summary>
public class Owner {

	/// <summary>Whether the workspace owns the integration.</summary>
	[JsonProperty("workspace")]
	public bool Workspace { get; set; }
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>An account outside Notion that a <see cref="CreateTokenRequest"/> names, by its key and its name.</summary>
public class ExternalAccount {

	/// <summary>The key of the external account.</summary>
	[JsonProperty("key")]
	public string Key { get; set; }

	/// <summary>The name of the external account.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }
}

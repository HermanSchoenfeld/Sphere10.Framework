// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>One choice of a select, multi-select or status column.</summary>
public class SelectOption {

	/// <summary>The ID of the choice.</summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>The colour of the choice.</summary>
	[JsonProperty("color")]
	public string Color { get; set; }

	/// <summary>The text of the choice.</summary>
	[JsonProperty("value")]
	public string Value { get; set; }
}

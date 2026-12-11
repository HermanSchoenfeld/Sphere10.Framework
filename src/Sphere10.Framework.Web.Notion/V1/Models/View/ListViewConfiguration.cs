// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The configuration of a list view.</summary>
public class ListViewConfiguration : ViewConfiguration {

	/// <inheritdoc />
	public override string Type => ViewType.ListValue;

	/// <summary>The properties shown on each line, in order. Null when the view has none of its own.</summary>
	[JsonProperty("properties")]
	public ViewPropertyConfiguration[] Properties { get; set; }
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The relation whose links a timeline view draws as arrows between bars.</summary>
public class ViewTimelineArrows {

	/// <summary>The ID of the relation property, or null for no arrows.</summary>
	[JsonProperty("property_id")]
	public string PropertyId { get; set; }
}

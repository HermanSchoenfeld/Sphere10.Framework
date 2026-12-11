// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     Relation property value object.
/// </summary>
public class RelationPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Relation;

	/// <summary>
	///     Array of page references
	/// </summary>
	[JsonProperty("relation")]
	public List<ObjectId> Relation { get; set; }
}

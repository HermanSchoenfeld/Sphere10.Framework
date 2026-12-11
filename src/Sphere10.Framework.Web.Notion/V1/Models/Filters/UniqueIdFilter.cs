// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class UniqueIdFilter : SinglePropertyFilter {
	public UniqueIdFilter(
		string propertyName,
		NumberFilter.Condition uniqueId) {
		Property = propertyName;
		UniqueId = uniqueId;
	}

	/// <summary>
	/// Gets or sets the unique id condition.
	/// </summary>
	[JsonProperty("unique_id")]
	public NumberFilter.Condition UniqueId { get; set; }
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedTimeFilter : SinglePropertyFilter {
	public CreatedTimeFilter(
		string propertyName,
		DateFilter.Condition createdTime) {
		Property = propertyName;
		CreatedTime = createdTime;
	}

	/// <summary>
	/// Gets or sets the created time condition.
	/// </summary>
	[JsonProperty("created_time")]
	public DateFilter.Condition CreatedTime { get; set; }
}

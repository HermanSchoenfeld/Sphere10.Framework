// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class PhoneNumberFilter : SinglePropertyFilter {
	public PhoneNumberFilter(
		string propertyName,
		string equal = null,
		string doesNotEqual = null,
		string contains = null,
		string doesNotContain = null,
		string startsWith = null,
		string endsWith = null,
		bool? isEmpty = null,
		bool? isNotEmpty = null) {
		Property = propertyName;
		Text = new TextFilter.Condition(
			equal,
			doesNotEqual,
			contains,
			doesNotContain,
			startsWith,
			endsWith,
			isEmpty,
			isNotEmpty
		);
	}

	[JsonProperty("phone_number")]
	public TextFilter.Condition Text { get; set; }
}

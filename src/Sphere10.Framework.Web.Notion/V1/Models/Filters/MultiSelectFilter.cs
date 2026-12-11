// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class MultiSelectFilter : SinglePropertyFilter, IRollupSubPropertyFilter {
	public MultiSelectFilter(
		string propertyName,
		string contains = null,
		string doesNotContain = null,
		bool? isEmpty = null,
		bool? isNotEmpty = null) {
		Property = propertyName;
		MultiSelect = new Condition(
			contains,
			doesNotContain,
			isEmpty,
			isNotEmpty
		);
	}

	[JsonProperty("multi_select")]
	public Condition MultiSelect { get; set; }

	public class Condition {
		public Condition(
			string contains = null,
			string doesNotContain = null,
			bool? isEmpty = null,
			bool? isNotEmpty = null) {
			Contains = contains;
			DoesNotContain = doesNotContain;
			IsEmpty = isEmpty;
			IsNotEmpty = isNotEmpty;
		}

		[JsonProperty("contains")]
		public string Contains { get; set; }

		[JsonProperty("does_not_contain")]
		public string DoesNotContain { get; set; }

		[JsonProperty("is_empty")]
		public bool? IsEmpty { get; set; }

		[JsonProperty("is_not_empty")]
		public bool? IsNotEmpty { get; set; }
	}
}

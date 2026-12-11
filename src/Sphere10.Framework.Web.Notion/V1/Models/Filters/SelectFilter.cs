// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class SelectFilter : SinglePropertyFilter, IRollupSubPropertyFilter {
	public SelectFilter(
		string propertyName,
		string equal = null,
		string doesNotEqual = null,
		bool? isEmpty = null,
		bool? isNotEmpty = null) {
		Property = propertyName;
		Select = new Condition(
			equal,
			doesNotEqual,
			isEmpty,
			isNotEmpty
		);
	}

	[JsonProperty("select")]
	public Condition Select { get; set; }

	public class Condition {
		public Condition(
			string equal = null,
			string doesNotEqual = null,
			bool? isEmpty = null,
			bool? isNotEmpty = null) {
			Equal = equal;
			DoesNotEqual = doesNotEqual;
			IsEmpty = isEmpty;
			IsNotEmpty = isNotEmpty;
		}

		[JsonProperty("equals")]
		public string Equal { get; set; }

		[JsonProperty("does_not_equal")]
		public string DoesNotEqual { get; set; }

		[JsonProperty("is_empty")]
		public bool? IsEmpty { get; set; }

		[JsonProperty("is_not_empty")]
		public bool? IsNotEmpty { get; set; }
	}
}

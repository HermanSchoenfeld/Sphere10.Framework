// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class RichTextFilter : SinglePropertyFilter, IRollupSubPropertyFilter {
	public RichTextFilter(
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
		RichText = new TextFilter.Condition(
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

	[JsonProperty("rich_text")]
	public TextFilter.Condition RichText { get; set; }
}

public static class TextFilter {
	public class Condition {
		public Condition(
			string equal = null,
			string doesNotEqual = null,
			string contains = null,
			string doesNotContain = null,
			string startsWith = null,
			string endsWith = null,
			bool? isEmpty = null,
			bool? isNotEmpty = null) {
			Equal = equal;
			DoesNotEqual = doesNotEqual;
			Contains = contains;
			DoesNotContain = doesNotContain;
			StartsWith = startsWith;
			EndsWith = endsWith;
			IsEmpty = isEmpty;
			IsNotEmpty = isNotEmpty;
		}

		[JsonProperty("equals")]
		public string Equal { get; set; }

		[JsonProperty("does_not_equal")]
		public string DoesNotEqual { get; set; }

		[JsonProperty("contains")]
		public string Contains { get; set; }

		[JsonProperty("does_not_contain")]
		public string DoesNotContain { get; set; }

		[JsonProperty("starts_with")]
		public string StartsWith { get; set; }

		[JsonProperty("ends_with")]
		public string EndsWith { get; set; }

		[JsonProperty("is_empty")]
		public bool? IsEmpty { get; set; }

		[JsonProperty("is_not_empty")]
		public bool? IsNotEmpty { get; set; }
	}
}

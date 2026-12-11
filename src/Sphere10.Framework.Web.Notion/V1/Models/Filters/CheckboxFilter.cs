// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CheckboxFilter : SinglePropertyFilter, IRollupSubPropertyFilter {
	public CheckboxFilter(
		string propertyName,
		bool? equal = null,
		bool? doesNotEqual = null) {
		Property = propertyName;
		Checkbox = new Condition(equal, doesNotEqual);
	}

	[JsonProperty("checkbox")]
	public Condition Checkbox { get; set; }

	public class Condition {
		public Condition(bool? equal = null, bool? doesNotEqual = null) {
			Equal = equal;
			DoesNotEqual = doesNotEqual;
		}

		[JsonProperty("equals")]
		public bool? Equal { get; set; }

		[JsonProperty("does_not_equal")]
		public bool? DoesNotEqual { get; set; }
	}
}

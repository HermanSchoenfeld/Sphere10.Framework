// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FormulaFilter : SinglePropertyFilter {
	public FormulaFilter(
		string propertyName,
		TextFilter.Condition @string = null,
		CheckboxFilter.Condition checkbox = null,
		NumberFilter.Condition number = null,
		DateFilter.Condition date = null) {
		Property = propertyName;
		Formula = new Condition(
			@string,
			checkbox,
			number,
			date
		);
	}

	[JsonProperty("formula")]
	public Condition Formula { get; set; }

	public class Condition {
		public Condition(
			TextFilter.Condition @string = null,
			CheckboxFilter.Condition checkbox = null,
			NumberFilter.Condition number = null,
			DateFilter.Condition date = null) {
			String = @string;
			Checkbox = checkbox;
			Number = number;
			Date = date;
		}

		[JsonProperty("string")]
		public TextFilter.Condition String { get; set; }

		[JsonProperty("checkbox")]
		public CheckboxFilter.Condition Checkbox { get; set; }

		[JsonProperty("number")]
		public NumberFilter.Condition Number { get; set; }

		[JsonProperty("date")]
		public DateFilter.Condition Date { get; set; }
	}
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FilesFilter : SinglePropertyFilter, IRollupSubPropertyFilter {
	public FilesFilter(
		string propertyName,
		bool? isEmpty = null,
		bool? isNotEmpty = null) {
		Property = propertyName;
		Files = new Condition(isEmpty, isNotEmpty);
	}

	[JsonProperty("files")]
	public Condition Files { get; set; }

	public class Condition {
		public Condition(
			bool? isEmpty = null,
			bool? isNotEmpty = null) {
			IsEmpty = isEmpty;
			IsNotEmpty = isNotEmpty;
		}

		[JsonProperty("is_empty")]
		public bool? IsEmpty { get; set; }

		[JsonProperty("is_not_empty")]
		public bool? IsNotEmpty { get; set; }
	}
}

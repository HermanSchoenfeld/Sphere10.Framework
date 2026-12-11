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

public class Filter {
}

public class SinglePropertyFilter : Filter {
	[JsonProperty("property")]
	public string Property { get; set; }
}

public class CompoundFilter : Filter {
	public CompoundFilter(List<Filter> or = null, List<Filter> and = null) {
		Or = or;
		And = and;
	}

	[JsonProperty("or")]
	public List<Filter> Or { get; set; }

	[JsonProperty("and")]
	public List<Filter> And { get; set; }
}

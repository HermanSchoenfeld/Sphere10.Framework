// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

internal class DateJsonObject {
	[JsonProperty("start")]
	public string Start { get; set; }

	[JsonProperty("end")]
	public string End { get; set; }

	[JsonProperty("time_zone")]
	public string TimeZone { get; set; }
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class CreatedTimePropertyItem : SimplePropertyItem {
	public override string Type => "created_time";

	[JsonProperty("created_time")]
	public DateTime CreatedTime { get; set; }
}

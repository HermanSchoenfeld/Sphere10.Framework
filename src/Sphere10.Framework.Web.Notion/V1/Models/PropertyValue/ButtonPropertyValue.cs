// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ButtonPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Button;

	[JsonProperty("button")]
	public ButtonValue Button { get; set; }

	public class ButtonValue { }
}

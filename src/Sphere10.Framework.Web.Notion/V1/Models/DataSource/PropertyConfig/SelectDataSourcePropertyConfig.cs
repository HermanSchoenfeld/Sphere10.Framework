// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public class SelectDataSourcePropertyConfig : DataSourcePropertyConfig {
	public override string Type => DataSourcePropertyTypes.Select;

	public OptionWrapper<SelectOptionResponse> Select { get; set; }
}

public class SelectOptionResponse {
	/// <summary>
	///     Name of the option as it appears in Notion.
	/// </summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>
	///     ID of the option.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	/// <summary>
	///     Color of the option. Possible values are: "default", "gray", "brown", "red", "orange", "yellow", "green", "blue",
	///     "purple", "pink". Defaults to "default".
	/// </summary>
	[JsonProperty("color")]
	public Color? Color { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}

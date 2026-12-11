// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The update of one property of a data source's schema, which gives the property a new name, a new configuration or both. It is
/// written as one flat JSON object, the name beside the members of the configuration.
/// </summary>
/// <typeparam name="T">The configuration of the property's type.</typeparam>
[JsonConverter(typeof(UpdatePropertyConfigurationRequestConverterFactory))]
public class UpdatePropertyConfigurationRequest<T> : IUpdatePropertyConfigurationRequest where T : DataSourcePropertyConfigRequest {

	/// <summary>The new name of the property, or null to keep its name.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>
	/// The new configuration of the property, or null to keep its configuration. Its members are written into the update itself, not
	/// under a member of their own.
	/// </summary>
	public T PropertyRequest { get; set; }
}

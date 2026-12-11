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
/// The update of one property of a data source's schema, whatever the type of the property. It lets the updates of properties of
/// different types stand in one collection, each an <see cref="UpdatePropertyConfigurationRequest{T}"/> of its own property type.
/// </summary>
[JsonConverter(typeof(UpdatePropertyConfigurationRequestConverterFactory))]
public interface IUpdatePropertyConfigurationRequest {

	/// <summary>The new name of the property, or null to keep its name.</summary>
	[JsonProperty("name")]
	string Name { get; set; }
}

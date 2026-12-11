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
/// Fallback deserialization target for <see cref="IObject"/> responses whose
/// <c>"object"</c> discriminator is not yet recognised by the library.
/// Preserves the <c>id</c> and <c>object</c> fields; all other properties are ignored.
/// </summary>
public class UnknownObject : IObject, ISearchResponseObject, IQueryDataSourceResponseObject {
	[JsonProperty("id")]
	public string Id { get; set; }

	[JsonProperty("object")]
	public ObjectType Object { get; set; }
}

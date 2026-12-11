// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// A result of a data source query. It is read as a <see cref="Page"/> or a <see cref="DataSource"/> by the <c>object</c> member of
/// its JSON, and as an <see cref="UnknownObject"/> when that names anything else.
/// </summary>
[JsonConverter(typeof(JsonSubTypeConverter), "object")]
[JsonSubType(typeof(Page), ObjectType.PageValue)]
[JsonSubType(typeof(DataSource), ObjectType.DataSourceValue)]
[JsonFallbackSubType(typeof(UnknownObject))]
public interface IQueryDataSourceResponseObject : IObject {
}

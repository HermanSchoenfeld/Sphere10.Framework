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
/// A result of a search, which is a <see cref="Page"/> or a <see cref="DataSource"/>. The <c>object</c> member of a result decides
/// which of the two it is read as, and a result of any other kind is read as an <see cref="UnknownObject"/>.
/// </summary>
[JsonConverter(typeof(JsonSubTypeConverter), "object")]
[JsonSubType(typeof(Page), ObjectType.PageValue)]
[JsonSubType(typeof(DataSource), ObjectType.DataSourceValue)]
[JsonFallbackSubType(typeof(UnknownObject))]
public interface ISearchResponseObject : IObject {
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// How a view presents its data source. Each layout has its own members, so the class of a configuration follows the <c>type</c>
/// Notion sends, and a layout this library does not know is read as an <see cref="UnknownViewConfiguration"/>.
/// </summary>
[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(TableViewConfiguration), ViewType.TableValue)]
[JsonSubType(typeof(BoardViewConfiguration), ViewType.BoardValue)]
[JsonSubType(typeof(CalendarViewConfiguration), ViewType.CalendarValue)]
[JsonSubType(typeof(TimelineViewConfiguration), ViewType.TimelineValue)]
[JsonSubType(typeof(GalleryViewConfiguration), ViewType.GalleryValue)]
[JsonSubType(typeof(ListViewConfiguration), ViewType.ListValue)]
[JsonSubType(typeof(MapViewConfiguration), ViewType.MapValue)]
[JsonSubType(typeof(FormViewConfiguration), ViewType.FormValue)]
[JsonSubType(typeof(ChartViewConfiguration), ViewType.ChartValue)]
[JsonSubType(typeof(DashboardViewConfiguration), ViewType.DashboardValue)]
[JsonFallbackSubType(typeof(UnknownViewConfiguration))]
public abstract class ViewConfiguration {

	/// <summary>The layout the configuration belongs to, which is the type of its view.</summary>
	[JsonProperty("type")]
	public abstract string Type { get; }

	/// <summary>The members Notion sent that this type does not name.</summary>
	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

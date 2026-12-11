using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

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
	[JsonProperty("type")]
	public abstract string Type { get; }
}

public class TableViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.TableValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class BoardViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.BoardValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class CalendarViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.CalendarValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class TimelineViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.TimelineValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class GalleryViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.GalleryValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class ListViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.ListValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class MapViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.MapValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class FormViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.FormValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class ChartViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.ChartValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class DashboardViewConfiguration : ViewConfiguration {
	public override string Type => ViewType.DashboardValue;

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

public class UnknownViewConfiguration : ViewConfiguration {
	public override string Type => "unknown";

	[JsonExtensionData]
	public IDictionary<string, JToken> AdditionalData { get; set; }
}

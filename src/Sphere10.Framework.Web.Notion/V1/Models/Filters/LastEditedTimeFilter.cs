using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class LastEditedTimeFilter : SinglePropertyFilter {
	public LastEditedTimeFilter(
		string propertyName,
		DateFilter.Condition lastEditedTime) {
		Property = propertyName;
		LastEditedTime = lastEditedTime;
	}

	/// <summary>
	/// Gets or sets the last edited time condition.
	/// </summary>
	[JsonProperty("last_edited_time")]
	public DateFilter.Condition LastEditedTime { get; set; }
}

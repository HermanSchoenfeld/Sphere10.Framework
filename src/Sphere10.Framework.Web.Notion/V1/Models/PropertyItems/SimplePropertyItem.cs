using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(NumberPropertyItem), "number")]
[JsonSubType(typeof(UrlPropertyItem), "url")]
[JsonSubType(typeof(SelectPropertyItem), "select")]
[JsonSubType(typeof(MultiSelectPropertyItem), "multi_select")]
[JsonSubType(typeof(StatusPropertyItem), "status")]
[JsonSubType(typeof(DatePropertyItem), "date")]
[JsonSubType(typeof(EmailPropertyItem), "email")]
[JsonSubType(typeof(PhoneNumberPropertyItem), "phone_number")]
[JsonSubType(typeof(CheckboxPropertyItem), "checkbox")]
[JsonSubType(typeof(FilesPropertyItem), "files")]
[JsonSubType(typeof(CreatedByPropertyItem), "created_by")]
[JsonSubType(typeof(CreatedTimePropertyItem), "created_time")]
[JsonSubType(typeof(LastEditedByPropertyItem), "last_edited_by")]
[JsonSubType(typeof(LastEditedTimePropertyItem), "last_edited_time")]
[JsonSubType(typeof(FormulaPropertyItem), "formula")]
[JsonSubType(typeof(TitlePropertyItem), "title")]
[JsonSubType(typeof(RichTextPropertyItem), "rich_text")]
[JsonSubType(typeof(PeoplePropertyItem), "people")]
[JsonSubType(typeof(RelationPropertyItem), "relation")]
[JsonSubType(typeof(RollupPropertyItem), "rollup")]
[JsonSubType(typeof(PlacePropertyItem), "place")]
[JsonFallbackSubType(typeof(SimplePropertyItem))]
[SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global")]
public abstract class SimplePropertyItem : IPropertyItemObject {
	public string Object => "property_item";

	public abstract string Type { get; }

	public string Id { get; set; }

	public string NextURL { get; set; }
}

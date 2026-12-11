using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "object")]
[JsonSubType(typeof(Page), ObjectType.PageValue)]
[JsonSubType(typeof(DataSource), ObjectType.DataSourceValue)]
[JsonFallbackSubType(typeof(UnknownObject))]
public interface IQueryDataSourceResponseObject : IObject {
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(CheckboxDataSourcePropertyConfig), DataSourcePropertyTypes.Checkbox)]
[JsonSubType(typeof(CreatedByDataSourcePropertyConfig), DataSourcePropertyTypes.CreatedBy)]
[JsonSubType(typeof(CreatedTimeDataSourcePropertyConfig), DataSourcePropertyTypes.CreatedTime)]
[JsonSubType(typeof(DateDataSourcePropertyConfig), DataSourcePropertyTypes.Date)]
[JsonSubType(typeof(EmailDataSourcePropertyConfig), DataSourcePropertyTypes.Email)]
[JsonSubType(typeof(FilesDataSourcePropertyConfig), DataSourcePropertyTypes.Files)]
[JsonSubType(typeof(FormulaDataSourcePropertyConfig), DataSourcePropertyTypes.Formula)]
[JsonSubType(typeof(LastEditedByDataSourcePropertyConfig), DataSourcePropertyTypes.LastEditedBy)]
[JsonSubType(typeof(LastEditedTimeDataSourcePropertyConfig), DataSourcePropertyTypes.LastEditedTime)]
[JsonSubType(typeof(MultiSelectDataSourcePropertyConfig), DataSourcePropertyTypes.MultiSelect)]
[JsonSubType(typeof(NumberDataSourcePropertyConfig), DataSourcePropertyTypes.Number)]
[JsonSubType(typeof(PeopleDataSourcePropertyConfig), DataSourcePropertyTypes.People)]
[JsonSubType(typeof(PhoneNumberDataSourcePropertyConfig), DataSourcePropertyTypes.PhoneNumber)]
[JsonSubType(typeof(RelationDataSourcePropertyConfig), DataSourcePropertyTypes.Relation)]
[JsonSubType(typeof(RichTextDataSourcePropertyConfig), DataSourcePropertyTypes.RichText)]
[JsonSubType(typeof(RollupDataSourcePropertyConfig), DataSourcePropertyTypes.Rollup)]
[JsonSubType(typeof(SelectDataSourcePropertyConfig), DataSourcePropertyTypes.Select)]
[JsonSubType(typeof(StatusDataSourcePropertyConfig), DataSourcePropertyTypes.Status)]
[JsonSubType(typeof(TitleDataSourcePropertyConfig), DataSourcePropertyTypes.Title)]
[JsonSubType(typeof(UrlDataSourcePropertyConfig), DataSourcePropertyTypes.Url)]
[JsonSubType(typeof(UniqueIdDataSourcePropertyConfig), DataSourcePropertyTypes.UniqueId)]
[JsonSubType(typeof(ButtonDataSourcePropertyConfig), DataSourcePropertyTypes.Button)]
[JsonSubType(typeof(PlaceDataSourcePropertyConfig), DataSourcePropertyTypes.Place)]
[JsonFallbackSubType(typeof(DataSourcePropertyConfig))]
public class DataSourcePropertyConfig {
	[JsonProperty("id")]
	public string Id { get; set; }

	[JsonProperty("type")]
	public virtual string Type { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }

	[JsonProperty("description")]
	public string Description { get; set; }

	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }
}

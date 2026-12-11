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

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(CheckboxProperty), PropertyType.CheckboxValue)]
[JsonSubType(typeof(CreatedByProperty), PropertyType.CreatedByValue)]
[JsonSubType(typeof(CreatedTimeProperty), PropertyType.CreatedTimeValue)]
[JsonSubType(typeof(DateProperty), PropertyType.DateValue)]
[JsonSubType(typeof(EmailProperty), PropertyType.EmailValue)]
[JsonSubType(typeof(FilesProperty), PropertyType.FilesValue)]
[JsonSubType(typeof(FormulaProperty), PropertyType.FormulaValue)]
[JsonSubType(typeof(LastEditedByProperty), PropertyType.LastEditedByValue)]
[JsonSubType(typeof(LastEditedTimeProperty), PropertyType.LastEditedTimeValue)]
[JsonSubType(typeof(MultiSelectProperty), PropertyType.MultiSelectValue)]
[JsonSubType(typeof(NumberProperty), PropertyType.NumberValue)]
[JsonSubType(typeof(PeopleProperty), PropertyType.PeopleValue)]
[JsonSubType(typeof(PhoneNumberProperty), PropertyType.PhoneNumberValue)]
[JsonSubType(typeof(RelationProperty), PropertyType.RelationValue)]
[JsonSubType(typeof(RichTextProperty), PropertyType.RichTextValue)]
[JsonSubType(typeof(RollupProperty), PropertyType.RollupValue)]
[JsonSubType(typeof(SelectProperty), PropertyType.SelectValue)]
[JsonSubType(typeof(StatusProperty), PropertyType.StatusValue)]
[JsonSubType(typeof(TitleProperty), PropertyType.TitleValue)]
[JsonSubType(typeof(UrlProperty), PropertyType.UrlValue)]
[JsonSubType(typeof(UniqueIdProperty), PropertyType.UniqueIdValue)]
[JsonSubType(typeof(ButtonProperty), PropertyType.ButtonValue)]
[JsonSubType(typeof(VerificationProperty), PropertyType.VerificationValue)]
[JsonSubType(typeof(PlaceProperty), PropertyType.PlaceValue)]
[JsonFallbackSubType(typeof(Property))]
public class Property {
	[JsonProperty("id")]
	public string Id { get; set; }

	[JsonProperty("type")]
	public virtual PropertyType Type { get; set; }

	[JsonProperty("name")]
	public string Name { get; set; }
}

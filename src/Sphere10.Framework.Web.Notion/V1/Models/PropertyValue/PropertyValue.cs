// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
///     An object describing the identifier, type, and value of a page property.
/// </summary>
[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(CheckboxPropertyValue), PropertyValueType.CheckboxValue)]
[JsonSubType(typeof(CreatedByPropertyValue), PropertyValueType.CreatedByValue)]
[JsonSubType(typeof(CreatedTimePropertyValue), PropertyValueType.CreatedTimeValue)]
[JsonSubType(typeof(DatePropertyValue), PropertyValueType.DateValue)]
[JsonSubType(typeof(EmailPropertyValue), PropertyValueType.EmailValue)]
[JsonSubType(typeof(FilesPropertyValue), PropertyValueType.FilesValue)]
[JsonSubType(typeof(FormulaPropertyValue), PropertyValueType.FormulaValue)]
[JsonSubType(typeof(LastEditedByPropertyValue), PropertyValueType.LastEditedByValue)]
[JsonSubType(typeof(LastEditedTimePropertyValue), PropertyValueType.LastEditedTimeValue)]
[JsonSubType(typeof(MultiSelectPropertyValue), PropertyValueType.MultiSelectValue)]
[JsonSubType(typeof(NumberPropertyValue), PropertyValueType.NumberValue)]
[JsonSubType(typeof(PeoplePropertyValue), PropertyValueType.PeopleValue)]
[JsonSubType(typeof(PhoneNumberPropertyValue), PropertyValueType.PhoneNumberValue)]
[JsonSubType(typeof(RelationPropertyValue), PropertyValueType.RelationValue)]
[JsonSubType(typeof(RichTextPropertyValue), PropertyValueType.RichTextValue)]
[JsonSubType(typeof(RollupPropertyValue), PropertyValueType.RollupValue)]
[JsonSubType(typeof(SelectPropertyValue), PropertyValueType.SelectValue)]
[JsonSubType(typeof(StatusPropertyValue), PropertyValueType.StatusValue)]
[JsonSubType(typeof(TitlePropertyValue), PropertyValueType.TitleValue)]
[JsonSubType(typeof(UrlPropertyValue), PropertyValueType.UrlValue)]
[JsonSubType(typeof(UniqueIdPropertyValue), PropertyValueType.UniqueIdValue)]
[JsonSubType(typeof(ButtonPropertyValue), PropertyValueType.ButtonValue)]
[JsonSubType(typeof(VerificationPropertyValue), PropertyValueType.VerificationValue)]
[JsonSubType(typeof(PlacePropertyValue), PropertyValueType.PlaceValue)]
[JsonFallbackSubType(typeof(PropertyValue))]
[SuppressMessage("ReSharper", "UnusedMember.Global")]
[SuppressMessage("ReSharper", "UnassignedGetOnlyAutoProperty")]
public class PropertyValue {
	/// <summary>
	///     Underlying identifier of the property.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }

	[JsonProperty("type")]
	public virtual PropertyValueType Type { get; }
}

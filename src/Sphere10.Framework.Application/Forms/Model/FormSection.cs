// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// A titled group of controls. A form is a list of sections, and a section may hold further sections. Its description may name
/// fields as <c>{FieldID}</c> tokens, which the binder replaces with their values.
/// </summary>
public class FormSection : FormControl, IFormContainer {

	/// <summary>The heading of the section.</summary>
	[XmlAttribute("title")]
	[JsonProperty("title", Order = -18, NullValueHandling = NullValueHandling.Ignore)]
	public string Title { get; set; }

	/// <summary>Text under the heading, which may hold <c>{FieldID}</c> tokens.</summary>
	[XmlAttribute("description")]
	[JsonProperty("description", Order = -17, NullValueHandling = NullValueHandling.Ignore)]
	public string Description { get; set; }

	/// <inheritdoc />
	[XmlArray("Fields")]
	[XmlArrayItem("Section", typeof(FormSection))]
	[XmlArrayItem("Columns", typeof(FormColumns))]
	[XmlArrayItem("FieldRepeater", typeof(FormFieldRepeater))]
	[XmlArrayItem("Label", typeof(FormLabel))]
	[XmlArrayItem("Image", typeof(FormImage))]
	[XmlArrayItem("HtmlBox", typeof(FormHtmlLink))]
	[XmlArrayItem("TextBox", typeof(FormTextBox))]
	[XmlArrayItem("EmailBox", typeof(FormEmailBox))]
	[XmlArrayItem("PhoneBox", typeof(FormPhoneBox))]
	[XmlArrayItem("UrlBox", typeof(FormUrlBox))]
	[XmlArrayItem("NumberBox", typeof(FormNumberBox))]
	[XmlArrayItem("HiddenField", typeof(FormHiddenField))]
	[XmlArrayItem("DateBox", typeof(FormDateBox))]
	[XmlArrayItem("TimeBox", typeof(FormTimeBox))]
	[XmlArrayItem("DateTimeBox", typeof(FormDateTimeBox))]
	[XmlArrayItem("CheckBox", typeof(FormCheckBox))]
	[XmlArrayItem("DropDownList", typeof(FormDropDownList))]
	[XmlArrayItem("RadioList", typeof(FormRadioList))]
	[XmlArrayItem("CheckList", typeof(FormCheckList))]
	[XmlArrayItem("PhotoBox", typeof(FormPhotoBox))]
	[XmlArrayItem("VideoBox", typeof(FormVideoBox))]
	[XmlArrayItem("AttachmentBox", typeof(FormAttachmentBox))]
	[JsonProperty("fields", Order = 95)]
	public FormControl[] Fields { get; set => field = value ?? Array.Empty<FormControl>(); } = Array.Empty<FormControl>();

	/// <summary>Whether <see cref="Fields"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeFields() => Fields.Length > 0;
}

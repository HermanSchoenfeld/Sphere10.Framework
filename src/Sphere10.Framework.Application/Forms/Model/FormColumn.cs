// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>One cell of a <see cref="FormColumns"/> row that holds several controls or has a width of its own.</summary>
public class FormColumn : FormControl, IFormContainer {

	/// <summary>The cell's width as a ratio against its siblings. Zero, the default, shares the row equally with the other such cells.</summary>
	[XmlAttribute("width")]
	[DefaultValue(0d)]
	[JsonProperty("width", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public double Width { get; set; }

	/// <summary>The controls of the cell, drawn one under the other.</summary>
	[XmlElement("Section", typeof(FormSection))]
	[XmlElement("FieldRepeater", typeof(FormFieldRepeater))]
	[XmlElement("Label", typeof(FormLabel))]
	[XmlElement("Image", typeof(FormImage))]
	[XmlElement("HtmlBox", typeof(FormHtmlLink))]
	[XmlElement("TextBox", typeof(FormTextBox))]
	[XmlElement("EmailBox", typeof(FormEmailBox))]
	[XmlElement("PhoneBox", typeof(FormPhoneBox))]
	[XmlElement("UrlBox", typeof(FormUrlBox))]
	[XmlElement("NumberBox", typeof(FormNumberBox))]
	[XmlElement("HiddenField", typeof(FormHiddenField))]
	[XmlElement("DateBox", typeof(FormDateBox))]
	[XmlElement("TimeBox", typeof(FormTimeBox))]
	[XmlElement("DateTimeBox", typeof(FormDateTimeBox))]
	[XmlElement("CheckBox", typeof(FormCheckBox))]
	[XmlElement("DropDownList", typeof(FormDropDownList))]
	[XmlElement("RadioList", typeof(FormRadioList))]
	[XmlElement("CheckList", typeof(FormCheckList))]
	[XmlElement("PhotoBox", typeof(FormPhotoBox))]
	[XmlElement("VideoBox", typeof(FormVideoBox))]
	[XmlElement("AttachmentBox", typeof(FormAttachmentBox))]
	[JsonProperty("fields", Order = 95)]
	public FormControl[] Fields { get; set => field = value ?? Array.Empty<FormControl>(); } = Array.Empty<FormControl>();

	/// <summary>Whether <see cref="Fields"/> is written, which both serializers ask by this method's name.</summary>
	public bool ShouldSerializeFields() => Fields.Length > 0;
}

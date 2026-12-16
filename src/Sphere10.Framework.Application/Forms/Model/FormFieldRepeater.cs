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
/// A template that the binder repeats once for every row of a data source. In each copy the tokens <c>{Value}</c> and
/// <c>{Text}</c>, the row's further columns and <c>{@}</c>, the row's index, are replaced in identifiers, labels, titles,
/// descriptions and data source names.
/// </summary>
public class FormFieldRepeater : FormControl, IFormContainer {

	/// <summary>The name of the data source whose rows the template is repeated over.</summary>
	[XmlAttribute("datasource")]
	[JsonProperty("dataSource", NullValueHandling = NullValueHandling.Ignore)]
	public string DataSource { get; set; }

	/// <summary>The template controls, copied for each row.</summary>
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

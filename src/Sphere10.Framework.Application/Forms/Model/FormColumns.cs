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
/// One row whose cells sit side by side on a wide page and stack on a narrow one. A control placed directly in the row is a cell
/// of its own, and a <see cref="FormColumn"/> is written only for a cell that holds several controls or needs a width.
/// </summary>
/// <remarks>A row takes up to <see cref="MaxCells"/> cells, and a row inside a row is not supported.</remarks>
public class FormColumns : FormControl, IFormContainer {

	/// <summary>The most cells one row may hold, which is the number of columns of the page grid.</summary>
	public const int MaxCells = 12;

	/// <summary>The cells of the row, each a <see cref="FormColumn"/> or a single control.</summary>
	[XmlElement("Section", typeof(FormSection))]
	[XmlElement("Column", typeof(FormColumn))]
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

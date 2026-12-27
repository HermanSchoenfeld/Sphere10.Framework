// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// A part of a form's definition: a field, a section, a repeater, a captcha, or text and pictures the form shows among them. In JSON each
/// block names its kind by its <c>type</c>; in markup each is the element of its name.
/// </summary>
/// <remarks>
/// The form's data model is its own. The Visual Renderer draws a form from the view its preparer builds from this model, and the text
/// and pictures of a form (<see cref="FormParagraph"/>, <see cref="FormImage"/> and the rest) are written as the renderer writes its own.
/// </remarks>
[JsonObject(MemberSerialization.OptIn)]
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(FormSection), "section")]
[JsonSubType(typeof(FormColumns), "columns")]
[JsonSubType(typeof(FormColumn), "column")]
[JsonSubType(typeof(FieldRepeater), "fieldRepeater")]
[JsonSubType(typeof(Label), "label")]
[JsonSubType(typeof(FormImage), "image")]
[JsonSubType(typeof(HtmlBox), "htmlBox")]
[JsonSubType(typeof(TextBox), "textBox")]
[JsonSubType(typeof(EmailBox), "emailBox")]
[JsonSubType(typeof(PhoneBox), "phoneBox")]
[JsonSubType(typeof(UrlBox), "urlBox")]
[JsonSubType(typeof(NumberBox), "numberBox")]
[JsonSubType(typeof(HiddenField), "hiddenField")]
[JsonSubType(typeof(DateBox), "dateBox")]
[JsonSubType(typeof(TimeBox), "timeBox")]
[JsonSubType(typeof(DateTimeBox), "dateTimeBox")]
[JsonSubType(typeof(CheckBox), "checkBox")]
[JsonSubType(typeof(DropDownList), "dropDownList")]
[JsonSubType(typeof(RadioList), "radioList")]
[JsonSubType(typeof(CheckList), "checkList")]
[JsonSubType(typeof(PhotoBox), "photoBox")]
[JsonSubType(typeof(VideoBox), "videoBox")]
[JsonSubType(typeof(AttachmentBox), "attachmentBox")]
[JsonSubType(typeof(SignatureBox), "signatureBox")]
[JsonSubType(typeof(CaptchaBlock), "captcha")]
[JsonSubType(typeof(FormParagraph), "paragraph")]
[JsonSubType(typeof(FormHeading), "heading")]
[JsonSubType(typeof(FormQuote), "quote")]
[JsonSubType(typeof(FormDivider), "divider")]
[JsonSubType(typeof(FormBulletedList), "bulletedList")]
[JsonSubType(typeof(FormNumberedList), "numberedList")]
[JsonSubType(typeof(FormListItem), "listItem")]
[JsonSubType(typeof(Success), "success")]
public abstract record FormBlock {

	/// <summary>The identifier of the block: a field's name in the answers, or an anchor of a section.</summary>
	[XmlAttribute("id")]
	[JsonProperty("id", Order = -20, NullValueHandling = NullValueHandling.Ignore)]
	public string Id { get; init; }

	/// <summary>The identifier of what the block was made from, which markup alone writes.</summary>
	[XmlAttribute("sourceId"), EditorBrowsable(EditorBrowsableState.Never)]
	public string SourceId { get; init; }

	/// <summary>The kind of what the block was made from, which markup alone writes.</summary>
	[XmlAttribute("sourceType"), EditorBrowsable(EditorBrowsableState.Never)]
	public string SourceType { get; init; }

	/// <summary>The kind of object the block was made from, which markup alone writes.</summary>
	[XmlAttribute("objectType"), DefaultValue("block"), EditorBrowsable(EditorBrowsableState.Never)]
	public string ObjectType { get; init; } = "block";

	/// <summary>The block's text without its markup, which markup alone writes.</summary>
	[XmlAttribute("plainText"), EditorBrowsable(EditorBrowsableState.Never)]
	public string PlainText { get; init; }
}

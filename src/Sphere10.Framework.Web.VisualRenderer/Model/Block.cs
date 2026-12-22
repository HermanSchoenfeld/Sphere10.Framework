// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Sphere10.Framework.Communications;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A block of a page: a paragraph, a heading, an image, a table, a form and every other element that stands on its own line.</summary>
/// <remarks>
/// JSON carries a form, so its <c>type</c> names the form's own elements and the text blocks that may stand among its fields or in its
/// success message. The other blocks are written in markup only.
/// </remarks>
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(Forms.Section), "section")]
[JsonSubType(typeof(Columns), "columns")]
[JsonSubType(typeof(Column), "column")]
[JsonSubType(typeof(FieldRepeater), "fieldRepeater")]
[JsonSubType(typeof(Label), "label")]
[JsonSubType(typeof(Image), "image")]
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
[JsonSubType(typeof(Paragraph), "paragraph")]
[JsonSubType(typeof(Heading), "heading")]
[JsonSubType(typeof(Quote), "quote")]
[JsonSubType(typeof(Divider), "divider")]
[JsonSubType(typeof(BulletedList), "bulletedList")]
[JsonSubType(typeof(NumberedList), "numberedList")]
[JsonSubType(typeof(ListItem), "listItem")]
[JsonSubType(typeof(Success), "success")]
public abstract record Block : Node;

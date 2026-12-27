// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A block of a page: a paragraph, a heading, an image, a table, a form and every other element that stands on its own line.</summary>
/// <remarks>
/// JSON names the blocks a form's content is drawn as, with the <c>type</c> names of the form's own records in
/// <c>Sphere10.Framework.Data.Forms</c>. The other blocks are written in markup only.
/// </remarks>
[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]
[JsonSubType(typeof(Columns), "columns")]
[JsonSubType(typeof(Column), "column")]
[JsonSubType(typeof(Image), "image")]
[JsonSubType(typeof(Paragraph), "paragraph")]
[JsonSubType(typeof(Heading), "heading")]
[JsonSubType(typeof(Quote), "quote")]
[JsonSubType(typeof(Divider), "divider")]
[JsonSubType(typeof(BulletedList), "bulletedList")]
[JsonSubType(typeof(NumberedList), "numberedList")]
[JsonSubType(typeof(ListItem), "listItem")]
public abstract record Block : Node;

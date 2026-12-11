// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;
using Sphere10.Framework.Communications;

namespace Sphere10.Framework.Web.Notion.V1;

[JsonConverter(typeof(JsonSubTypeConverter), "type")]
[JsonSubType(typeof(AudioBlock), BlockType.AudioValue)]
[JsonSubType(typeof(BookmarkBlock), BlockType.BookmarkValue)]
[JsonSubType(typeof(BreadcrumbBlock), BlockType.BreadcrumbValue)]
[JsonSubType(typeof(BulletedListItemBlock), BlockType.BulletedListItemValue)]
[JsonSubType(typeof(CalloutBlock), BlockType.CalloutValue)]
[JsonSubType(typeof(ChildPageBlock), BlockType.ChildPageValue)]
[JsonSubType(typeof(ChildDatabaseBlock), BlockType.ChildDatabaseValue)]
[JsonSubType(typeof(CodeBlock), BlockType.CodeValue)]
[JsonSubType(typeof(ColumnBlock), BlockType.ColumnValue)]
[JsonSubType(typeof(ColumnListBlock), BlockType.ColumnListValue)]
[JsonSubType(typeof(DividerBlock), BlockType.DividerValue)]
[JsonSubType(typeof(EmbedBlock), BlockType.EmbedValue)]
[JsonSubType(typeof(EquationBlock), BlockType.EquationValue)]
[JsonSubType(typeof(FileBlock), BlockType.FileValue)]
[JsonSubType(typeof(HeadingOneBlock), BlockType.Heading1Value)]
[JsonSubType(typeof(HeadingTwoBlock), BlockType.Heading2Value)]
[JsonSubType(typeof(HeadingThreeBlock), BlockType.Heading3Value)]
[JsonSubType(typeof(HeadingFourBlock), BlockType.Heading4Value)]
[JsonSubType(typeof(ImageBlock), BlockType.ImageValue)]
[JsonSubType(typeof(LinkPreviewBlock), BlockType.LinkPreviewValue)]
[JsonSubType(typeof(LinkToPageBlock), BlockType.LinkToPageValue)]
[JsonSubType(typeof(NumberedListItemBlock), BlockType.NumberedListItemValue)]
[JsonSubType(typeof(ParagraphBlock), BlockType.ParagraphValue)]
[JsonSubType(typeof(PDFBlock), BlockType.PDFValue)]
[JsonSubType(typeof(QuoteBlock), BlockType.QuoteValue)]
[JsonSubType(typeof(SyncedBlockBlock), BlockType.SyncedBlockValue)]
[JsonSubType(typeof(TableBlock), BlockType.TableValue)]
[JsonSubType(typeof(TableRowBlock), BlockType.TableRowValue)]
[JsonSubType(typeof(TableOfContentsBlock), BlockType.TableOfContentsValue)]
[JsonSubType(typeof(TemplateBlock), BlockType.TemplateValue)]
[JsonSubType(typeof(ToDoBlock), BlockType.ToDoValue)]
[JsonSubType(typeof(ToggleBlock), BlockType.ToggleValue)]
[JsonSubType(typeof(VideoBlock), BlockType.VideoValue)]
[JsonSubType(typeof(MeetingNotesBlock), BlockType.MeetingNotesValue)]
#pragma warning disable CS0618
[JsonSubType(typeof(TranscriptionBlock), BlockType.TranscriptionValue)]
#pragma warning restore CS0618
[JsonSubType(typeof(TabBlock), BlockType.TabValue)]
[JsonSubType(typeof(UnsupportedBlock), BlockType.UnsupportedValue)]
[JsonFallbackSubType(typeof(UnsupportedBlock))]
public interface IBlock : IObject, IObjectModificationData {
	[JsonProperty("type")]
	BlockType Type { get; set; }

	[JsonProperty("has_children")]
	bool HasChildren { get; set; }

	[JsonProperty("in_trash")]
	bool InTrash { get; set; }

	[JsonProperty("parent")]
	IParentOfBlock Parent { get; set; }
}

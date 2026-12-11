// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The kinds of block the private API knows, as the values of <see cref="Block.Type"/>. Notion adds kinds without notice.</summary>
public static class BlockType {

	/// <summary>The <c>page</c> block.</summary>
	public const string Page = "page";

	/// <summary>The <c>text</c> block.</summary>
	public const string Text = "text";

	/// <summary>The <c>bookmark</c> block.</summary>
	public const string Bookmark = "bookmark";

	/// <summary>The <c>bulleted_list</c> block.</summary>
	public const string BulletedList = "bulleted_list";

	/// <summary>The <c>numbered_list</c> block.</summary>
	public const string NumberedList = "numbered_list";

	/// <summary>The <c>header</c> block.</summary>
	public const string Header = "header";

	/// <summary>The <c>sub_header</c> block.</summary>
	public const string SubHeader = "sub_header";

	/// <summary>The <c>sub_sub_header</c> block.</summary>
	public const string SubSubHeader = "sub_sub_header";

	/// <summary>The <c>header_4</c> block.</summary>
	public const string Header4 = "header_4";

	/// <summary>The <c>quote</c> block.</summary>
	public const string Quote = "quote";

	/// <summary>The <c>equation</c> block.</summary>
	public const string Equation = "equation";

	/// <summary>The <c>to_do</c> block.</summary>
	public const string ToDo = "to_do";

	/// <summary>The <c>table_of_contents</c> block.</summary>
	public const string TableOfContents = "table_of_contents";

	/// <summary>The <c>divider</c> block.</summary>
	public const string Divider = "divider";

	/// <summary>The <c>column_list</c> block.</summary>
	public const string ColumnList = "column_list";

	/// <summary>The <c>column</c> block.</summary>
	public const string Column = "column";

	/// <summary>The <c>callout</c> block.</summary>
	public const string Callout = "callout";

	/// <summary>The <c>toggle</c> block.</summary>
	public const string Toggle = "toggle";

	/// <summary>The <c>image</c> block.</summary>
	public const string Image = "image";

	/// <summary>The <c>embed</c> block.</summary>
	public const string Embed = "embed";

	/// <summary>The <c>gist</c> block.</summary>
	public const string Gist = "gist";

	/// <summary>The <c>video</c> block.</summary>
	public const string Video = "video";

	/// <summary>The <c>figma</c> block.</summary>
	public const string Figma = "figma";

	/// <summary>The <c>typeform</c> block.</summary>
	public const string Typeform = "typeform";

	/// <summary>The <c>replit</c> block.</summary>
	public const string Replit = "replit";

	/// <summary>The <c>codepen</c> block.</summary>
	public const string Codepen = "codepen";

	/// <summary>The <c>excalidraw</c> block.</summary>
	public const string Excalidraw = "excalidraw";

	/// <summary>The <c>tweet</c> block.</summary>
	public const string Tweet = "tweet";

	/// <summary>The <c>maps</c> block.</summary>
	public const string Maps = "maps";

	/// <summary>The <c>pdf</c> block.</summary>
	public const string Pdf = "pdf";

	/// <summary>The <c>audio</c> block.</summary>
	public const string Audio = "audio";

	/// <summary>The <c>drive</c> block.</summary>
	public const string Drive = "drive";

	/// <summary>The <c>file</c> block.</summary>
	public const string File = "file";

	/// <summary>The <c>code</c> block.</summary>
	public const string Code = "code";

	/// <summary>The <c>collection_view</c> block.</summary>
	public const string CollectionView = "collection_view";

	/// <summary>The <c>collection_view_page</c> block.</summary>
	public const string CollectionViewPage = "collection_view_page";

	/// <summary>A synced block, the original that other pages mirror.</summary>
	public const string TransclusionContainer = "transclusion_container";

	/// <summary>The mirror of a synced block.</summary>
	public const string TransclusionReference = "transclusion_reference";

	/// <summary>A link to another page.</summary>
	public const string Alias = "alias";

	/// <summary>The <c>table</c> block.</summary>
	public const string Table = "table";

	/// <summary>The <c>table_row</c> block.</summary>
	public const string TableRow = "table_row";

	/// <summary>The <c>external_object_instance</c> block.</summary>
	public const string ExternalObjectInstance = "external_object_instance";

	/// <summary>The <c>breadcrumb</c> block.</summary>
	public const string Breadcrumb = "breadcrumb";

	/// <summary>The <c>button</c> block.</summary>
	public const string Button = "button";

	/// <summary>The <c>miro</c> block.</summary>
	public const string Miro = "miro";

	/// <summary>The <c>tab</c> block.</summary>
	public const string Tab = "tab";
}

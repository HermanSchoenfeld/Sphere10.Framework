// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// Maps the content of a form's data model, the text, pictures, lists and rows of columns a form shows among its fields and in its success
/// message, to the visual blocks the renderer draws. A field, a section, a repeater or a captcha is not content: <see cref="FormPreparer"/>
/// builds its view.
/// </summary>
/// <remarks>
/// The form model and the visual model are distinct, even where they are alike: the form model is what a form is, the visual model what a page
/// draws. A product that draws a kind of content differently overrides the map of its kind.
/// </remarks>
public class FormContentMapper {

	/// <summary>Maps content, leaving out every block that is not content.</summary>
	/// <param name="blocks">The blocks of the form model.</param>
	public Block[] Map(IEnumerable<FormBlock> blocks)
		=> (blocks ?? []).Select(Map).Where(block => block != null).ToArray();

	/// <summary>Maps one block of content with the content it holds, or returns null for a block that is not content.</summary>
	/// <param name="block">The block of the form model.</param>
	public Block Map(FormBlock block)
		=> block switch {
			null => null,
			FormContainer container => Map(block, Map(container.Children)),
			_ => Map(block, [])
		};

	/// <summary>Maps one block of content whose blocks are already drawn, or returns null for a block that is not content.</summary>
	/// <param name="block">The block of the form model.</param>
	/// <param name="children">The visual blocks of the blocks it holds, which the caller built, such as a preparer with fields among them.</param>
	public virtual Block Map(FormBlock block, Block[] children)
		=> block switch {
			FormParagraph paragraph => MapParagraph(paragraph, children),
			FormHeading heading => MapHeading(heading, children),
			FormQuote quote => MapQuote(quote, children),
			FormListItem item => MapListItem(item, children),
			FormBulletedList list => MapBulletedList(list),
			FormNumberedList list => MapNumberedList(list),
			FormDivider divider => MapDivider(divider),
			FormImage image => MapImage(image),
			FormColumns columns => MapColumns(columns, children),
			FormColumn column => MapColumn(column, children),
			_ => null
		};

	/// <summary>Maps text with its inline elements.</summary>
	/// <param name="content">Strings and inline elements of the form model.</param>
	public virtual object[] MapContent(object[] content)
		=> content?.Select(item => item switch {
			FormInline inline => (object)MapInline(inline),
			_ => item
		}).Where(item => item != null).ToArray();

	/// <summary>Maps one inline element, or returns null for an element the renderer has no counterpart of.</summary>
	/// <param name="inline">The inline element of the form model.</param>
	protected virtual Inline MapInline(FormInline inline)
		=> inline switch {
			FormBold bold => new Bold { PlainText = bold.PlainText, Content = MapContent(bold.Content) },
			FormItalic italic => new Italic { PlainText = italic.PlainText, Content = MapContent(italic.Content) },
			FormUnderline underline => new Underline { PlainText = underline.PlainText, Content = MapContent(underline.Content) },
			FormStrikethrough strikethrough => new Strikethrough { PlainText = strikethrough.PlainText, Content = MapContent(strikethrough.Content) },
			FormCode code => new Code { PlainText = code.PlainText, Content = MapContent(code.Content) },
			FormHighlight highlight => new Highlight { PlainText = highlight.PlainText, Color = MapColor(highlight.Color), Content = MapContent(highlight.Content) },
			FormLink link => new Link { PlainText = link.PlainText, Url = link.Url, Content = MapContent(link.Content) },
			FormBreak @break => new Break { PlainText = @break.PlainText },
			_ => null
		};

	/// <summary>Maps a paragraph.</summary>
	protected virtual Paragraph MapParagraph(FormParagraph paragraph, Block[] children)
		=> Node(paragraph, new Paragraph { Themes = paragraph.Themes, Color = MapColor(paragraph.Color), Content = MapContent(paragraph.Content), Children = children });

	/// <summary>Maps a heading.</summary>
	protected virtual Heading MapHeading(FormHeading heading, Block[] children)
		=> Node(heading, new Heading {
			Themes = heading.Themes,
			Color = MapColor(heading.Color),
			Level = heading.Level,
			Toggleable = heading.Toggleable,
			Open = heading.Open,
			Content = MapContent(heading.Content),
			Children = children
		});

	/// <summary>Maps a quote.</summary>
	protected virtual Quote MapQuote(FormQuote quote, Block[] children)
		=> Node(quote, new Quote { Themes = quote.Themes, Color = MapColor(quote.Color), Content = MapContent(quote.Content), Children = children });

	/// <summary>Maps an item of a list.</summary>
	protected virtual ListItem MapListItem(FormListItem item, Block[] children)
		=> Node(item, new ListItem { Themes = item.Themes, Color = MapColor(item.Color), Content = MapContent(item.Content), Children = children });

	/// <summary>Maps a bulleted list with its items.</summary>
	protected virtual BulletedList MapBulletedList(FormBulletedList list)
		=> Node(list, new BulletedList { Color = MapColor(list.Color), Items = MapItems(list.Items) });

	/// <summary>Maps a numbered list with its items.</summary>
	protected virtual NumberedList MapNumberedList(FormNumberedList list)
		=> Node(list, new NumberedList { Start = list.Start, Color = MapColor(list.Color), Items = MapItems(list.Items) });

	/// <summary>Maps a divider.</summary>
	protected virtual Divider MapDivider(FormDivider divider) => Node(divider, new Divider());

	/// <summary>Maps a picture with its caption.</summary>
	protected virtual Image MapImage(FormImage image)
		=> Node(image, new Image {
			Url = image.Url ?? string.Empty,
			Alt = image.Alt ?? string.Empty,
			FileName = image.FileName ?? string.Empty,
			Size = image.Size,
			Width = image.Width,
			Height = image.Height,
			AspectRatio = image.AspectRatio,
			PreserveScale = image.PreserveScale,
			Align = Enum.Parse<MediaAlignment>(image.Align.ToString()),
			Span = Enum.Parse<MediaSpan>(image.Span.ToString()),
			DisplaySource = image.DisplaySource,
			Provider = Enum.Parse<EmbedProvider>(image.Provider.ToString()),
			ProviderId = image.ProviderId,
			Caption = new RichText { Content = MapContent(image.Caption?.Content) ?? [] }
		});

	/// <summary>Maps a row of columns, whose cells the caller built.</summary>
	protected virtual Columns MapColumns(FormColumns columns, Block[] children)
		=> Node(columns, new Columns { Themes = columns.Themes, Children = children });

	/// <summary>Maps a cell of a row of columns.</summary>
	protected virtual Column MapColumn(FormColumn column, Block[] children)
		=> Node(column, new Column { Themes = column.Themes, Width = column.Width, Children = children });

	/// <summary>Maps a colour of text.</summary>
	protected static Color MapColor(FormColor color) => Enum.Parse<Color>(color.ToString());

	// The items of a list, each with the content it holds. An item the map leaves out, or maps to a block that is no list item, is not drawn.
	private ListItem[] MapItems(FormListItem[] items)
		=> (items ?? [])
			.Select(item => (Written: item, Mapped: item == null ? null : Map(item) as ListItem))
			.Where(item => item.Written == null || item.Mapped != null)
			.Select(item => item.Mapped)
			.ToArray();

	// What every node carries from the block it was mapped from.
	private static T Node<T>(FormBlock source, T node) where T : Block
		=> node with { Id = source.Id, SourceId = source.SourceId, SourceType = source.SourceType, ObjectType = source.ObjectType, PlainText = source.PlainText };
}

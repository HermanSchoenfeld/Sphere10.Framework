// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// Writes content that speaks of a submission, such as a form's <c>&lt;Success&gt;</c> or the body of the email a submission sends.
/// Each <c>{Field}</c> token in the content's text and links is filled with that field's answer, as the form shows it when read, and the
/// content is then drawn as HTML or as plain text. A form's own content is of its data model, which <see cref="Mapper"/> maps to the
/// visual blocks that are filled and drawn. An answer always goes in as text, so what a visitor typed is never read as markup;
/// in a link it is escaped as a part of an address. A host that has tokens of its own, such as the address of the page, adds them to the
/// answers it passes. A token that names nothing stays as it was written. The registered token resolvers are not asked, because the
/// content is often written by strangers, who must not read the values of the host, such as its folders, through a token.
/// </summary>
/// <example>
/// <code>
/// var form = binder.Bind(FormMarkup.Read(text), new FormBindContext { Values = values });
/// var successHtml = writer.WriteSuccessHtml(form);
/// </code>
/// </example>
public class FormContentWriter {

	// A token is whatever stands between two braces, without the white space around it. The match never backtracks, so a long text costs
	// no more than its length.
	private static readonly Regex Token = new("\\{([^{}]*)\\}", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

	private readonly ThemeCatalog _themes;

	/// <summary>Creates a writer that draws with the themes of the started Framework.</summary>
	public FormContentWriter()
		: this(null) {
	}

	/// <summary>Creates a writer that draws HTML with the themes of a catalog.</summary>
	/// <param name="themes">The catalog, or null for the themes of the started Framework.</param>
	public FormContentWriter(ThemeCatalog themes) {
		_themes = themes;
	}

	/// <summary>Maps a form's content, such as its success message, to the visual blocks that are filled and drawn.</summary>
	public FormContentMapper Mapper { get; init; } = new();

	/// <summary>Writes the success message of a bound form as an HTML snippet, or returns null when the form has none.</summary>
	/// <param name="form">The form, bound with the answers its tokens are filled with.</param>
	public virtual string WriteSuccessHtml(Form form) {
		Guard.ArgumentNotNull(form, nameof(form));
		return form.Success?.Children is { Length: > 0 } content ? WriteHtml(content, form) : null;
	}

	/// <summary>Writes the success message of a bound form as plain text, or returns null when the form has none.</summary>
	/// <param name="form">The form, bound with the answers its tokens are filled with.</param>
	public virtual string WriteSuccessText(Form form) {
		Guard.ArgumentNotNull(form, nameof(form));
		return form.Success?.Children is { Length: > 0 } content ? WriteText(content, form) : null;
	}

	/// <summary>Fills the tokens of a form's own content, such as the blocks of its <c>&lt;Success&gt;</c>, and draws it as an HTML snippet.</summary>
	/// <param name="content">The blocks of the form model.</param>
	/// <param name="form">The form, bound with the answers the tokens are filled with.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public string WriteHtml(IEnumerable<FormBlock> content, Form form, RenderOptions options = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		return WriteHtml(content, GetAnswers(form), options);
	}

	/// <summary>Fills the tokens of a form's own content from answers and draws it as an HTML snippet.</summary>
	/// <param name="content">The blocks of the form model.</param>
	/// <param name="answers">The text each token is filled with, by its name.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public string WriteHtml(IEnumerable<FormBlock> content, IReadOnlyDictionary<string, string> answers, RenderOptions options = null) {
		Guard.ArgumentNotNull(content, nameof(content));
		return WriteHtml(Mapper.Map(content), answers, options);
	}

	/// <summary>Fills the tokens of a form's own content and draws it as plain text, one block after another.</summary>
	/// <param name="content">The blocks of the form model.</param>
	/// <param name="form">The form, bound with the answers the tokens are filled with.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public string WriteText(IEnumerable<FormBlock> content, Form form, RenderOptions options = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		return WriteText(content, GetAnswers(form), options);
	}

	/// <summary>Fills the tokens of a form's own content from answers and draws it as plain text, one block after another.</summary>
	/// <param name="content">The blocks of the form model.</param>
	/// <param name="answers">The text each token is filled with, by its name.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public string WriteText(IEnumerable<FormBlock> content, IReadOnlyDictionary<string, string> answers, RenderOptions options = null) {
		Guard.ArgumentNotNull(content, nameof(content));
		return WriteText(Mapper.Map(content), answers, options);
	}

	/// <summary>Fills the tokens of some content and draws it as an HTML snippet.</summary>
	/// <param name="content">The blocks, such as the children of an email's implicit page.</param>
	/// <param name="form">The form, bound with the answers the tokens are filled with.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public string WriteHtml(IEnumerable<Block> content, Form form, RenderOptions options = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		return WriteHtml(content, GetAnswers(form), options);
	}

	/// <summary>Fills the tokens of some content from answers and draws it as an HTML snippet.</summary>
	/// <param name="content">The blocks.</param>
	/// <param name="answers">The text each token is filled with, by its name: a field's answer as it is read, or a value of the host's.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public virtual string WriteHtml(IEnumerable<Block> content, IReadOnlyDictionary<string, string> answers, RenderOptions options = null)
		=> DrawHtml(Fill(content, answers), options);

	/// <summary>Fills the tokens of some content and draws it as plain text, one block after another.</summary>
	/// <param name="content">The blocks.</param>
	/// <param name="form">The form, bound with the answers the tokens are filled with.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public string WriteText(IEnumerable<Block> content, Form form, RenderOptions options = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		return WriteText(content, GetAnswers(form), options);
	}

	/// <summary>Fills the tokens of some content from answers and draws it as plain text, one block after another.</summary>
	/// <param name="content">The blocks.</param>
	/// <param name="answers">The text each token is filled with, by its name.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public virtual string WriteText(IEnumerable<Block> content, IReadOnlyDictionary<string, string> answers, RenderOptions options = null)
		=> DrawText(Fill(content, answers), options);

	/// <summary>
	/// Draws content whose tokens are already filled as an HTML snippet. A host that puts blocks of its own among filled content, which
	/// must not be filled again, draws the result with this.
	/// </summary>
	/// <param name="content">The blocks, as they are to be drawn.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public virtual string DrawHtml(IEnumerable<Block> content, RenderOptions options = null) {
		Guard.ArgumentNotNull(content, nameof(content));
		var renderer = CreateHtmlRenderer();
		return string.Concat(content.Select(block => renderer.RenderSnippet(block, options).Html));
	}

	/// <summary>Draws content whose tokens are already filled as plain text, one block after another with an empty line between.</summary>
	/// <param name="content">The blocks, as they are to be drawn.</param>
	/// <param name="options">The rendering options, or null for the renderer's.</param>
	public virtual string DrawText(IEnumerable<Block> content, RenderOptions options = null) {
		Guard.ArgumentNotNull(content, nameof(content));
		var renderer = CreateTextRenderer();
		return string.Join(Environment.NewLine + Environment.NewLine, content.Select(block => renderer.RenderSnippet(block, options).Trim()).Where(text => text.Length > 0));
	}

	/// <summary>
	/// Returns a form's own content, such as the blocks of its success message, as visual blocks with every token in its text and links
	/// filled from the answers of the bound form. The form is left as it was written.
	/// </summary>
	/// <param name="content">The blocks of the form model.</param>
	/// <param name="form">The form, bound with its answers.</param>
	public Block[] Fill(IEnumerable<FormBlock> content, Form form) {
		Guard.ArgumentNotNull(content, nameof(content));
		Guard.ArgumentNotNull(form, nameof(form));
		return Fill(Mapper.Map(content), GetAnswers(form));
	}

	/// <summary>Returns the content with every token in its text and links filled from the answers of a bound form.</summary>
	/// <param name="content">The blocks.</param>
	/// <param name="form">The form, bound with its answers.</param>
	public Block[] Fill(IEnumerable<Block> content, Form form) {
		Guard.ArgumentNotNull(form, nameof(form));
		return Fill(content, GetAnswers(form));
	}

	/// <summary>Returns the content with every token in its text and links filled from answers. The content is left as it was written.</summary>
	/// <param name="content">The blocks.</param>
	/// <param name="answers">The text each token is filled with, by its name.</param>
	public virtual Block[] Fill(IEnumerable<Block> content, IReadOnlyDictionary<string, string> answers) {
		Guard.ArgumentNotNull(content, nameof(content));
		Guard.ArgumentNotNull(answers, nameof(answers));
		return content.Select(block => FillBlock(block, answers)).ToArray();
	}

	/// <summary>The answers the tokens are filled with, by field identifier, as the form shows them when read.</summary>
	/// <param name="form">The bound form.</param>
	public virtual IReadOnlyDictionary<string, string> GetAnswers(Form form) {
		var answers = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (var field in form.GetAllFields().Where(field => !string.IsNullOrEmpty(field.Id)))
			answers[field.Id] = GetAnswer(field);
		return answers;
	}

	/// <summary>The answer of one field as the form shows it when read: a choice by the text of its options, a check box by its words.</summary>
	/// <param name="field">The bound field.</param>
	protected virtual string GetAnswer(Field field)
		=> field switch {
			CheckBox checkBox => CheckBoxChecker.GetDisplayText(checkBox),
			ChoiceField choice => string.Join(", ", CheckList.Split(choice.Value)
				.Where(value => value.Length > 0)
				.Select(value => (choice.Options ?? []).FirstOrDefault(option => option.Value == value)?.Text ?? value)),
			_ => string.IsNullOrEmpty(field.Value) ? string.Empty : FieldCheckers.For(field).FormatForReading(field, field.Value)
		};

	/// <summary>Fills the tokens of one text. A token that names no answer stays as written, and an answer is not read again.</summary>
	/// <param name="text">The text, as the content writes it.</param>
	/// <param name="answers">The answers by field identifier.</param>
	/// <param name="inAddress">Whether the text is an address, in which an answer is escaped.</param>
	protected virtual string FillText(string text, IReadOnlyDictionary<string, string> answers, bool inAddress)
		=> string.IsNullOrEmpty(text) || !text.Contains('{')
			? text
			: Token.Replace(text, token => answers.TryGetValue(token.Groups[1].Value.Trim(), out var answer) ? inAddress ? Uri.EscapeDataString(answer) : answer : token.Value);

	/// <summary>Creates the renderer the HTML is drawn with.</summary>
	protected virtual HtmlRenderer CreateHtmlRenderer() => new(_themes);

	/// <summary>Creates the renderer the plain text is drawn with.</summary>
	protected virtual TextRenderer CreateTextRenderer() => new();

	// A block with its text, links, list items, table cells, captions and children filled.
	private Block FillBlock(Block block, IReadOnlyDictionary<string, string> answers)
		=> block switch {
			null => null,
			TextBlock text => text with { Content = FillContent(text.Content, answers), Children = FillBlocks(text.Children, answers) },
			BulletedList list => list with { Items = FillItems(list.Items, answers) },
			NumberedList list => list with { Items = FillItems(list.Items, answers) },
			Media media => media with {
				Url = FillText(media.Url, answers, true),
				Alt = FillText(media.Alt, answers, false),
				Caption = media.Caption is null ? null : media.Caption with { Content = FillContent(media.Caption.Content, answers) }
			},
			Table table => table with {
				Rows = table.Rows?.Select(row => row with { Cells = row.Cells?.Select(cell => cell with { Content = FillContent(cell.Content, answers) }).ToArray() }).ToArray()
			},
			Container container => container with { Children = FillBlocks(container.Children, answers) },
			_ => block
		};

	private Block[] FillBlocks(Block[] blocks, IReadOnlyDictionary<string, string> answers)
		=> blocks?.Select(block => FillBlock(block, answers)).ToArray();

	private ListItem[] FillItems(ListItem[] items, IReadOnlyDictionary<string, string> answers)
		=> items?.Select(item => (ListItem)FillBlock(item, answers)).ToArray();

	// Mixed content: text and the inline elements that hold more of it.
	private object[] FillContent(object[] content, IReadOnlyDictionary<string, string> answers)
		=> content?.Select(item => item switch {
			string text => FillText(text, answers, false),
			Link link => link with { Url = FillText(link.Url, answers, true), Content = FillContent(link.Content, answers) },
			InlineContainer inline => inline with { Content = FillContent(inline.Content, answers) },
			_ => item
		}).ToArray();
}

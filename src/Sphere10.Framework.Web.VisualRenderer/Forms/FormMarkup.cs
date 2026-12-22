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

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// Reads and writes a <see cref="Form"/> as markup or as JSON. Markup is the visual markup of <see cref="VisualMarkup"/> with a
/// <c>&lt;Form&gt;</c> at its root; JSON names each block by its <c>type</c>. Both read every shape forms were written in before and
/// turn the old shapes into the current ones, so a form written now holds only current elements.
/// </summary>
public static class FormMarkup {

	/// <summary>Reads a form in either syntax, telling markup from JSON by its first character.</summary>
	/// <param name="text">The form as markup or JSON.</param>
	/// <param name="options">How to read markup; <see cref="VisualMarkupOptions.Full"/> when null.</param>
	/// <exception cref="FormatException">The text holds no form that can be read.</exception>
	public static Form Read(string text, VisualMarkupOptions options = null) {
		Guard.ArgumentNotNullOrWhitespace(text, nameof(text));
		var trimmed = text.TrimStart();
		if (!trimmed.StartsWith('<'))
			return ReadJson(trimmed);
		var result = ReadXml(trimmed, options);
		return result.Root as Form ?? throw new FormatException(
			"The markup holds no form. " + string.Join(" ", result.Problems.Where(problem => problem.Severity == VisualMarkupSeverity.Error).Select(problem => problem.ToString()))
		);
	}

	/// <summary>Reads a form written as markup, naming every problem with its place.</summary>
	/// <param name="markup">The markup, whose root is <c>&lt;Form&gt;</c>.</param>
	/// <param name="options">How to read it; <see cref="VisualMarkupOptions.Full"/> when null.</param>
	/// <param name="upgrade">Whether old shapes are turned into current ones, as <see cref="Upgrade"/> does. False keeps the form as it was written.</param>
	/// <returns>The read, whose root is the form, or null when the markup holds no form.</returns>
	public static VisualMarkupResult ReadXml(string markup, VisualMarkupOptions options = null, bool upgrade = true) {
		ArgumentNullException.ThrowIfNull(markup);
		var result = VisualMarkup.Read(markup, options);
		var problems = result.Problems.ToList();

		// A form is read as content, inside the page made for markup with no page at its root, and has to stand there alone.
		var form = result.Root is Page { Children: [Form only] } && result.IsImplicit ? Unwrap(only) : null;
		if (result.Root != null && form == null)
			problems.Add(new VisualMarkupProblem(VisualMarkupSeverity.Error, 1, 1, "The markup holds no form: its root has to be one <Form>."));
		return result with { Root = form == null ? null : upgrade ? Upgrade(form) : form, IsImplicit = false, Problems = problems.ToArray() };
	}

	/// <summary>Reads a form written as JSON.</summary>
	/// <param name="json">The JSON text.</param>
	/// <param name="upgrade">Whether old shapes are turned into current ones, as <see cref="Upgrade"/> does. False keeps the form as it was written.</param>
	public static Form ReadJson(string json, bool upgrade = true) {
		Guard.ArgumentNotNullOrWhitespace(json, nameof(json));
		var form = Tools.Json.ReadFromString<Form>(json);
		return form == null || !upgrade ? form : Upgrade(form);
	}

	/// <summary>Writes a form as markup.</summary>
	/// <param name="form">The form.</param>
	/// <param name="vocabulary">The elements to write; <see cref="VisualMarkupVocabulary.Full"/> when null.</param>
	public static string WriteXml(Form form, VisualMarkupVocabulary vocabulary = null) {
		ArgumentNullException.ThrowIfNull(form);
		return VisualMarkup.WriteContent([form], vocabulary);
	}

	/// <summary>Writes a form as indented JSON.</summary>
	/// <param name="form">The form.</param>
	public static string WriteJson(Form form) {
		ArgumentNullException.ThrowIfNull(form);
		return Tools.Json.WriteToString(form);
	}

	// Adds the blocks that old shapes wrote inside a wrapper element to the blocks of their container, after those written directly in it.
	private static Form Unwrap(Form form)
		=> form with { Sections = (form.Sections ?? []).Select(section => section == null ? null : (Section)Unwrap((Block)section)).ToArray() };

	private static Block Unwrap(Block block) {
		if (block is not Container container)
			return block;
		var children = (container.Children ?? []).Concat(container.WrappedChildren ?? []).Select(child => child == null ? null : Unwrap(child)).ToArray();
		return container with { Children = children, WrappedChildren = null };
	}

	/// <summary>
	/// Turns the old shapes of a form into current ones: a <see cref="Label"/> becomes a <see cref="Paragraph"/>, an <see cref="HtmlBox"/>
	/// a paragraph holding a <see cref="Link"/>. One that was hidden is left out, and one shown only with a value is put in an untitled
	/// section that is shown only with a value.
	/// </summary>
	/// <param name="form">The form as it was read.</param>
	public static Form Upgrade(Form form) {
		ArgumentNullException.ThrowIfNull(form);
		return FormTree.Rewrite(form, UpgradeBlock);
	}

	private static IEnumerable<Block> UpgradeBlock(Block block) {
		var (paragraph, display) = block switch {
			Label label => (new Paragraph { Id = label.Id, Content = string.IsNullOrEmpty(label.Text) ? [] : [label.Text] }, label.Display),
			HtmlBox link => (new Paragraph { Id = link.Id, Content = LinkContent(link) }, link.Display),
			_ => (null, FormDisplayPolicy.Always)
		};
		if (paragraph == null)
			return [block];
		return display switch {
			FormDisplayPolicy.Hidden => [],
			FormDisplayPolicy.HiddenWhenEmpty => [new Section { Display = FormDisplayPolicy.HiddenWhenEmpty, Children = [paragraph] }],
			_ => [paragraph]
		};
	}

	private static object[] LinkContent(HtmlBox link) {
		var text = string.IsNullOrEmpty(link.Text) ? link.Url ?? string.Empty : link.Text;
		if (string.IsNullOrEmpty(link.Url))
			return text.Length == 0 ? [] : [text];
		return [new Link { Url = link.Url, Content = [text] }];
	}
}

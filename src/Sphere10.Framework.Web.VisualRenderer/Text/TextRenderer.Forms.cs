// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;
using System;
using System.Linq;

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

// The forms part: writes a FormView as text. A form to fill in is its title, its section headings and the labels of its fields, and a
// form drawn as answers is each label with its answer, which is the "all answers" body of a notification.
public partial class TextRenderer {

	#region Forms

	protected override string Render(FormView form)
		=> Line(form.Title) + Line(form.Description) + RenderChildPageItems();

	protected override string Render(FormSectionView section)
		=> Line(section.Title) + Line(section.Description) + RenderChildPageItems();

	protected override string Render(InputView input)
		=> input.Kind == FormInputKind.Hidden ? string.Empty : RenderField(input, input.DisplayValue ?? input.Value);

	protected override string Render(ChoiceView choice) {
		var chosen = choice.Kind == FormChoiceKind.Check ? CheckList.Split(choice.Value) : [choice.Value ?? string.Empty];
		var texts = chosen.Where(value => value.Length > 0).Select(value => choice.Options.FirstOrDefault(option => option.Value == value)?.Text ?? value);
		return RenderField(choice, texts.ToDelimittedString(", "));
	}

	protected override string Render(CheckBoxView checkBox) => RenderField(checkBox, checkBox.DisplayText);

	// A captcha is passed in a browser, and text has nothing to show of it.
	protected override string Render(CaptchaView captcha) => string.Empty;

	protected override string Render(FileView file)
		=> RenderField(file, file.Value.IsNullOrEmpty() ? null :
			file.Kind == FormFileKind.Signature ? SignatureBoxChecker.DescribeSigned(file.SignedUtc, file.SignedZone) :
			file.FileName.IsNullOrWhiteSpace() ? "Attached file" : file.FileName);

	/// <summary>Writes a field: its label alone in a form to fill in, and its label with its answer in a form drawn as answers.</summary>
	/// <param name="field">The field.</param>
	/// <param name="answer">The answer as it reads, or null for none.</param>
	protected virtual string RenderField(FieldView field, string answer) {
		var isView = RenderingContext.RenderingStack.OfType<FormView>().LastOrDefault()?.Mode == FormMode.View;
		if (!isView)
			return field.Label + (field.Required ? " *" : string.Empty) + Environment.NewLine;
		return field.Label + ": " + (answer.IsNullOrEmpty() ? "Not answered" : answer.ReplaceLineEndings(Environment.NewLine + "  ")) + Environment.NewLine;
	}

	private static string Line(string text) => text.IsNullOrWhiteSpace() ? string.Empty : text + Environment.NewLine;

	#endregion
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Data.Forms;

/// <summary>
/// Names everything an author has to fix before a form can be bound: a field without an identifier, an identifier used twice, a row with too
/// many cells, a rule whose parameters make no sense and the like. <see cref="FormInspector"/> gives the same problems at their lines.
/// </summary>
public static class FormChecker {

	/// <summary>The most cells one row of columns may hold in a form, which is the number of columns of the page grid.</summary>
	public const int MaxCells = 12;

	/// <summary>Checks that a form can be bound. The result's messages are those of <see cref="GetProblems"/>.</summary>
	/// <param name="form">The form.</param>
	public static Result Validate(Form form) {
		var result = Result.Default;
		foreach (var problem in GetProblems(form))
			result.Add(problem.Severity, problem.Message);
		return result;
	}

	/// <summary>Names every problem of a form, each with the block, data source or set of rules it concerns.</summary>
	/// <param name="form">The form.</param>
	/// <returns>The problems, each an error, or none for a form that can be bound.</returns>
	public static FormProblem[] GetProblems(Form form) {
		Guard.ArgumentNotNull(form, nameof(form));

		// Collect the blocks once, since every check reads them.
		var problems = new List<FormProblem>();
		var blocks = form.GetAllBlocks().ToArray();
		var containers = blocks.OfType<FormContainer>().ToArray();
		if ((form.Sections ?? []).Contains(null))
			problems.Add(FormProblem.About(null, "A list of sections or fields holds an empty entry"));
		foreach (var container in containers.Where(container => (container.Children ?? []).Contains(null)))
			problems.Add(FormProblem.About(container, "A list of sections or fields holds an empty entry"));

		// A field is stored under its identifier, so each needs one, and no two blocks may share one. The second to use one is named.
		foreach (var field in blocks.OfType<Field>().Where(field => string.IsNullOrWhiteSpace(field.Id)))
			problems.Add(FormProblem.About(field, $"The {field.GetType().Name} labelled '{field.Label}' has no id"));
		foreach (var duplicates in blocks.Where(block => !string.IsNullOrWhiteSpace(block.Id)).GroupBy(block => block.Id).Where(group => group.Count() > 1))
			problems.Add(FormProblem.About(duplicates.ElementAt(1), $"The id '{duplicates.Key}' is used by {duplicates.Count()} blocks"));

		// A data source and a set of validation rules are found by name, so each needs one of its own.
		foreach (var declarations in new[] {
			(form.DataSources ?? []).Select(source => (Declaration: (object)source, source?.Name)),
			(form.ValidationRules ?? []).Select(rules => (Declaration: (object)rules, rules?.Name))
		}) {
			foreach (var unnamed in declarations.Where(declaration => string.IsNullOrWhiteSpace(declaration.Name)))
				problems.Add(FormProblem.About(unnamed.Declaration, "A data source or a set of validation rules has no name"));
			foreach (var duplicates in declarations.Where(declaration => !string.IsNullOrWhiteSpace(declaration.Name)).GroupBy(declaration => declaration.Name)
				.Where(group => group.Count() > 1))
				problems.Add(FormProblem.About(duplicates.ElementAt(1).Declaration, $"The name '{duplicates.Key}' is declared {duplicates.Count()} times"));
		}

		// A row holds a limited number of cells and no further row, and a cell exists only in a row.
		foreach (var row in blocks.OfType<FormColumns>()) {
			if ((row.Children ?? []).Length > MaxCells)
				problems.Add(FormProblem.About(row, $"A row of columns holds {row.Children.Length} cells, and the most is {MaxCells}"));
			if (FormTree.SelfAndDescendants(row).Skip(1).OfType<FormColumns>().FirstOrDefault() is { } inner)
				problems.Add(FormProblem.About(inner, "A row of columns holds another row of columns, which is not supported"));
		}
		foreach (var column in containers.Where(container => container is not FormColumns).SelectMany(container => (container.Children ?? []).OfType<FormColumn>()))
			problems.Add(FormProblem.About(column, "A column stands outside a row of columns"));

		// A repeater has to name the source whose rows it is repeated for.
		foreach (var repeater in blocks.OfType<FieldRepeater>().Where(repeater => string.IsNullOrWhiteSpace(repeater.DataSource)))
			problems.Add(FormProblem.About(repeater, $"The FieldRepeater '{repeater.Id}' names no data source"));

		// A form inside a form has no receiver of its own, and the success message shows text, not fields.
		foreach (var inner in blocks.OfType<Form>())
			problems.Add(FormProblem.About(inner, "A form holds another form, which is not supported"));
		foreach (var misplaced in FormTree.SelfAndDescendants(form.Success).Where(block => block is Field or FieldRepeater or Form or CaptchaBlock))
			problems.Add(FormProblem.About(misplaced, $"The success message holds a {FormMarkup.ElementNameOf(misplaced.GetType())}, and it may hold text and pictures only"));

		// A form shows one captcha, which a repeater would show once for each row and a hidden section never, and one that names a submit
		// button stands beside the button of that name.
		var captchas = blocks.OfType<CaptchaBlock>().ToArray();
		foreach (var extra in captchas.Skip(1))
			problems.Add(FormProblem.About(extra, $"The form holds {captchas.Length} captchas, and it shows one"));
		foreach (var repeated in blocks.OfType<FieldRepeater>().SelectMany(repeater => FormTree.SelfAndDescendants(repeater).OfType<CaptchaBlock>()).Distinct())
			problems.Add(FormProblem.About(repeated, "A FieldRepeater holds the captcha, which the form shows once"));
		foreach (var hidden in blocks.OfType<FormSection>().Where(section => section.Display == FormDisplayPolicy.Hidden).SelectMany(section => FormTree.SelfAndDescendants(section).OfType<CaptchaBlock>()).Distinct())
			problems.Add(FormProblem.About(hidden, "A hidden section holds the captcha, which the form would never show"));
		foreach (var captcha in captchas.Where(captcha => !string.IsNullOrWhiteSpace(captcha.Submit) && captcha.Submit != form.Submit?.Name))
			problems.Add(FormProblem.About(captcha, $"The captcha names the submit button '{captcha.Submit}', which the form does not have"));

		// A signature is always a PNG image, so it names no kinds of file.
		foreach (var signature in blocks.OfType<SignatureBox>().Where(signature => !string.IsNullOrEmpty(signature.Accept)))
			problems.Add(FormProblem.About(signature, $"The SignatureBox '{signature.Id}' names the files it accepts, and a signature is always a PNG image"));

		// Each rule checks its own parameters, whether it is written in a field or in a shared set, and is named after what holds it.
		var rules = blocks.OfType<Field>().SelectMany(field => (field.Rules ?? []).Select(rule => (Rule: rule, Owner: (object)field)))
			.Concat((form.ValidationRules ?? []).Where(set => set != null).SelectMany(set => (set.Rules ?? []).Select(rule => (Rule: rule, Owner: (object)set))))
			.ToArray();
		foreach (var (rule, owner) in rules) {
			var mistake = rule == null ? "A list of rules holds an empty entry" : RuleCheckers.For(rule).GetDefinitionError(rule);
			if (mistake != null)
				problems.Add(FormProblem.About(rule, mistake, owner));
		}

		// A rule that compares with another field has to name a field of this form.
		var fieldIds = blocks.OfType<Field>().Select(field => field.Id).ToHashSet();
		foreach (var (rule, owner) in rules.Where(item => item.Rule is EqualToRule compared && !fieldIds.Contains(compared.Field)))
			problems.Add(FormProblem.About(rule, $"An EqualTo rule names the field '{((EqualToRule)rule).Field}', which the form does not have", owner));
		return problems.ToArray();
	}
}

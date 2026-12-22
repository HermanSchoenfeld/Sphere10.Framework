// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using File = System.IO.File;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>
/// <see cref="FormValidator"/> decides on the server what a page decides in the browser. The cases of
/// <c>Forms/Fixtures/validation-cases.json</c> state a form, the values and the messages expected, and are written to be run by
/// the forms script's own tests as well, so that the two sides cannot drift apart unnoticed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormValidatorTests {

	/// <summary>The shared cases, each named by what it shows.</summary>
	public static IEnumerable<TestCaseData> SharedCases
		=> JArray.Parse(FormFixtures.ReadText("validation-cases.json")).Cast<JObject>().Select(item => new TestCaseData(item).SetArgDisplayNames((string)item["name"]));

	/// <summary>A shared case yields exactly the messages it states, one for each failing field.</summary>
	[TestCaseSource(nameof(SharedCases))]
	public async Task ASharedCaseYieldsItsMessages(JObject item) {
		// Bind the case's form with its values and every source fetched, as a processor does.
		using var services = FormFixtures.CreateServices();
		var definition = FormMarkup.ReadJson(item["form"].ToString());
		var context = new FormBindContext { Values = item["values"].ToObject<FormValues>(), ResolveAllSources = true };
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition, context);

		// Validate it with the uploads the case brings.
		var result = services.GetRequiredService<FormValidator>().Validate(bound, item["uploads"]?.ToObject<FormFileUpload[]>());
		var expected = item["messages"].ToObject<Dictionary<string, string>>();

		// The failing fields and their messages are the case's, and the result fails when any field does.
		Assert.That(result.Value.ToDictionary(message => message.Field, message => message.Message), Is.EqualTo(expected));
		Assert.That(result.IsFailure, Is.EqualTo(expected.Count > 0));
		Assert.That(result.ErrorMessages, Is.EquivalentTo(expected.Values));
	}

	/// <summary>The shared cases use every kind of rule a page knows and every kind of field that implies a check.</summary>
	[Test]
	public void TheSharedCasesCoverEveryRuleAPageKnows() {
		// Collect the types the cases use.
		var types = JArray.Parse(FormFixtures.ReadText("validation-cases.json")).Descendants().OfType<JProperty>().Where(property => property.Name == "type")
			.Select(property => (string)property.Value).ToHashSet();

		// A custom rule is the server's alone, so it is the only kind left out.
		Assert.That(types, Is.SupersetOf(new[] { "length", "pattern", "range", "count", "equalTo", "file" }));
		Assert.That(
			types,
			Is.SupersetOf(new[] {
				"emailBox", "urlBox", "phoneBox", "numberBox", "dateBox", "timeBox", "dateTimeBox", "checkBox", "dropDownList", "radioList", "checkList", "photoBox"
			})
		);
		Assert.That(types, Does.Not.Contain("custom"));
	}

	/// <summary>A custom rule is decided by the evaluator the host registered under its name.</summary>
	[TestCase("ada@example.test", null)]
	[TestCase("ada@elsewhere.test", "Email is not valid")]
	public async Task ACustomRuleAsksTheEvaluatorOfItsName(string value, string expected) {
		// A host with an evaluator that takes addresses of one domain.
		using var services = FormFixtures.CreateServices(collection => collection.AddNamedSingleton<IFormRuleEvaluator>("company-domain", _ => new DomainEvaluator()));
		var rule = new CustomRule { Name = "company-domain", Argument = "example.test" };
		var definition = FormFixtures.Form(new EmailBox { Id = "Email", Label = "Email", Rules = [rule] });
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(definition, new FormBindContext { Values = new FormValues { ["Email"] = value } });

		// The evaluator's answer decides, with the default message for a rule nobody can describe.
		var result = services.GetRequiredService<FormValidator>().Validate(bound);
		Assert.That(result.Value.Select(message => message.Message), expected == null ? Is.Empty : Is.EqualTo(new[] { expected }));
	}

	/// <summary>A custom rule without an evaluator is a fault of the host and not a message for the visitor.</summary>
	[Test]
	public void ACustomRuleWithoutAnEvaluatorIsAFault() {
		// A rule whose name nobody registered, once with services and once without.
		using var services = FormFixtures.CreateServices();
		var form = FormFixtures.Form(new TextBox { Id = "A", Value = "x", Rules = [new CustomRule { Name = "unknown" }] });

		// Both say which name is missing.
		Assert.That(() => services.GetRequiredService<FormValidator>().Validate(form),
			Throws.InvalidOperationException.With.Message.Contains("'unknown' has no evaluator"));
		Assert.That(() => new FormValidator().Validate(form), Throws.InvalidOperationException.With.Message.Contains("'unknown' has no evaluator"));
	}

	/// <summary>A file field that keeps an earlier file holds its key, and is not checked against rules about a new upload.</summary>
	[TestCase("0f8fad5b-d9cb-469f-a165-70867728950e", null)]
	[TestCase("not-a-key", "Upload the file again")]
	public void AFileFieldThatKeepsAnEarlierFileHoldsItsKey(string value, string expected) {
		// A photo box with a value and no upload.
		var rule = new FileRule { Accept = "image/*", MaxSize = "1KB" };
		var form = FormFixtures.Form(new PhotoBox { Id = "Photo", Label = "Photo", Value = value, Rules = [rule] });
		var result = new FormValidator().Validate(form);

		// A key passes, and anything else asks for the file again.
		Assert.That(result.Value.Select(message => message.Message), expected == null ? Is.Empty : Is.EqualTo(new[] { expected }));
	}

	/// <summary>A pattern matches a value as a whole, as a browser's pattern attribute does, and a phone number is checked the same way.</summary>
	[TestCase("a|b", "a", true)]
	[TestCase("a|b", "ab", false)]
	[TestCase(@"\d{4}", "4000", true)]
	[TestCase(@"\d{4}", "x4000", false)]
	[TestCase(@"\d{4}", "40001", false)]
	[TestCase(PhoneBox.Pattern, "+61 7 3000 0000", true)]
	[TestCase(PhoneBox.Pattern, "call me", false)]
	public void APatternMatchesAValueAsAWhole(string pattern, string value, bool expected)
		=> Assert.That(PatternRuleChecker.IsWholeMatch(value, pattern), Is.EqualTo(expected));

	/// <summary>
	/// A pattern that takes time without bound on a value fails that value once <see cref="PatternRuleChecker.MatchTimeout"/> has passed,
	/// and the validator answers with the rule's message instead of an exception or a hang.
	/// </summary>
	[TestCase("(a+)+")]
	[TestCase("(a|aa)+")]
	[TestCase("([a-z]+)*")]
	public void APatternThatRunsOutOfTimeFailsTheValue(string pattern) {
		// A long run of letters that the pattern can split in countless ways, ended by a character that fits none of them.
		var rule = new PatternRule { Value = pattern, Message = "Letters only" };
		var form = FormFixtures.Form(new TextBox { Id = "A", Label = "Code", Value = new string('a', 60) + "!", Rules = [rule] });
		var watch = Stopwatch.StartNew();
		var result = new FormValidator().Validate(form);
		watch.Stop();

		// The value fails with the rule's message. The match was cut off, since it took about the time allowed and nowhere near the
		// years it would have run.
		Assert.That(result.Value, Is.EqualTo(new[] { new FormFieldMessage("A", "Letters only") }));
		Assert.That(watch.Elapsed, Is.GreaterThan(PatternRuleChecker.MatchTimeout / 2).And.LessThan(TimeSpan.FromSeconds(10)));
		Assert.That(new PatternRuleChecker().GetDefinitionError(rule), Is.Null);
	}

	/// <summary>A validator without messages or services of its own uses the defaults, also on a form no binder prepared.</summary>
	[Test]
	public void WithoutABinderTheDefaultMessagesApply() {
		// A written form with an empty required field and a value that breaks a rule.
		var form = FormFixtures.Form(
			new TextBox { Id = "A", Label = "Name", Required = true },
			new TextBox { Id = "B", Label = "Code", Value = "toolong", Rules = [new LengthRule { Max = 3 }] },
			new TextBox { Id = "C", Label = "Fine", Value = "ok" }
		);
		var result = new FormValidator().Validate(form);

		// Each failing field has its message, in the order of the form.
		Assert.That(result.Value, Is.EqualTo(new[] { new FormFieldMessage("A", "Name is required"), new FormFieldMessage("B", "Code must be 3 characters or fewer") }));
	}

	#region Inner Types

	/// <summary>An evaluator that takes email addresses of the domain its rule gives as the argument.</summary>
	private sealed class DomainEvaluator : IFormRuleEvaluator {

		/// <summary>Whether the value ends with the rule's domain.</summary>
		/// <param name="rule">The rule, whose argument is the domain.</param>
		/// <param name="context">The field and its value.</param>
		public bool IsSatisfiedBy(CustomRule rule, FormRuleContext context) => context.Value.EndsWith("@" + rule.Argument);
	}

	#endregion
}

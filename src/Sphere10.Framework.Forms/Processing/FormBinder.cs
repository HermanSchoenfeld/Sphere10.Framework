// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms;

/// <summary>
/// Turns a form as its author wrote it into a bound form, which a renderer can draw without asking for anything. The binder repeats each
/// repeater over the rows of its source, fills in the values, fetches the options of the choice fields, copies the shared validation
/// rules into the fields that name them, resolves every message and section description, and applies the display policies.
/// </summary>
/// <remarks>
/// The data source providers, the host's data sources and the host's shared validation rules are found by name among the named
/// registrations of the services. A host without a container derives and overrides <see cref="GetDataSourceProvider"/> and
/// <see cref="GetValidationRules"/>. A form is immutable, so the one passed in is never changed.
/// </remarks>
public class FormBinder {

	/// <summary>How deep repeaters may be nested in the templates of other repeaters.</summary>
	public const int MaxRepeaterDepth = 8;

	/// <summary>The token a repeater's template uses for the index of the row it is repeated for.</summary>
	public const string RowIndexToken = "@";

	private readonly IServiceProvider _services;

	/// <summary>Creates a binder.</summary>
	/// <param name="services">The services whose named registrations supply providers, host data sources and shared validation rules.</param>
	/// <param name="messages">The message texts the binder writes into the bound form.</param>
	public FormBinder(IServiceProvider services, FormMessages messages) {
		Guard.ArgumentNotNull(services, nameof(services));
		Guard.ArgumentNotNull(messages, nameof(messages));
		_services = services;
		Messages = messages;
	}

	/// <summary>The message texts the binder writes into the bound form.</summary>
	public FormMessages Messages { get; }

	/// <summary>Binds a form, reading its data sources synchronously.</summary>
	/// <param name="form">The form as its author wrote it.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty new form.</param>
	/// <returns>The bound form.</returns>
	public Form Bind(Form form, FormBindContext context = null) {
		// Each pass of the repeaters reads the sources it repeats over before it expands them.
		context = BeginBind(form, context);
		form = FormMarkup.Upgrade(form);
		var sources = new Dictionary<string, Option[]>(StringComparer.Ordinal);
		for (var pass = 0; TryGetRepeaterSources(form, pass, out var names); pass++) {
			foreach (var name in names)
				ReadSource(form, name, context.Values, sources);
			form = ExpandRepeaters(form, sources);
		}

		// The choice fields' sources are read once the repeaters have made every field.
		foreach (var name in GetChoiceSources(form, context))
			ReadSource(form, name, context.Values, sources);
		return EndBind(form, context, sources);
	}

	/// <summary>Binds a form.</summary>
	/// <param name="form">The form as its author wrote it.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty new form.</param>
	/// <param name="cancellationToken">Cancels the fetching of the data sources.</param>
	/// <returns>The bound form.</returns>
	public async Task<Form> BindAsync(Form form, FormBindContext context = null, CancellationToken cancellationToken = default) {
		// A bind that is already cancelled fetches nothing. Each pass of the repeaters reads the sources it repeats over before it expands them.
		cancellationToken.ThrowIfCancellationRequested();
		context = BeginBind(form, context);
		form = FormMarkup.Upgrade(form);
		var sources = new Dictionary<string, Option[]>(StringComparer.Ordinal);
		for (var pass = 0; TryGetRepeaterSources(form, pass, out var names); pass++) {
			foreach (var name in names)
				await ReadSourceAsync(form, name, context.Values, sources, cancellationToken);
			form = ExpandRepeaters(form, sources);
		}

		// The choice fields' sources are read once the repeaters have made every field.
		foreach (var name in GetChoiceSources(form, context))
			await ReadSourceAsync(form, name, context.Values, sources, cancellationToken);
		return EndBind(form, context, sources);
	}

	/// <summary>The data source provider registered under a name, or null when there is none.</summary>
	/// <param name="name">The provider's name, such as <see cref="DataSource.HostProvider"/>.</param>
	protected virtual IFormDataSourceProvider GetDataSourceProvider(string name) => _services.GetNamedService<IFormDataSourceProvider>(name);

	/// <summary>The shared validation rules the host registered under a name, or null when there are none.</summary>
	/// <param name="name">The name a field's <c>validation</c> attribute uses.</param>
	protected virtual ValidationRules GetValidationRules(string name) => _services.GetNamedService<ValidationRules>(name);

	// Refuses a form its author has to fix.
	private static FormBindContext BeginBind(Form form, FormBindContext context) {
		Guard.ArgumentNotNull(form, nameof(form));
		FormChecker.Validate(form).ThrowOnFailure();
		return context ?? new FormBindContext();
	}

	// The repeaters outside every template, in the order they are written.
	private static FieldRepeater[] GetOuterRepeaters(Form form) {
		var found = new List<FieldRepeater>();
		FormTree.Rewrite(form, block => {
			if (block is FieldRepeater repeater)
				found.Add(repeater);
			return [block];
		}, container => container is not FieldRepeater);
		return found.ToArray();
	}

	// The sources of the repeaters that the next pass expands. A form without repeaters has none.
	private static bool TryGetRepeaterSources(Form form, int pass, out string[] names) {
		names = GetOuterRepeaters(form).Select(repeater => repeater.DataSource ?? string.Empty).Distinct().ToArray();
		if (names.Length == 0)
			return false;
		Guard.Ensure(pass < MaxRepeaterDepth, $"The form's repeaters are nested more than {MaxRepeaterDepth} deep");
		return true;
	}

	// The names of the sources whose rows become the options of the choice fields. A source the page fetches for itself is left to the page.
	private static string[] GetChoiceSources(Form form, FormBindContext context)
		=> form.GetAllFields()
			.OfType<ChoiceField>()
			.Where(choice => !string.IsNullOrWhiteSpace(choice.DataSource))
			.Where(choice => context.ResolveAllSources
				|| (form.DataSources ?? []).FirstOrDefault(source => source.Name == choice.DataSource) is not { Resolve: FormDataSourceResolve.Load })
			.Select(choice => choice.DataSource)
			.Distinct()
			.ToArray();

	// Repeats each template of one pass over the rows of its source, which were read already. A copy may hold a repeater of its own,
	// which the next pass expands.
	private static Form ExpandRepeaters(Form form, Dictionary<string, Option[]> sources)
		=> FormTree.Rewrite(
			form,
			block => block is FieldRepeater repeater ? Expand(repeater, sources[repeater.DataSource ?? string.Empty]) : [block],
			container => container is not FieldRepeater
		);

	// Each row yields one copy of the template, with the row's tokens replaced wherever a template may use them.
	private static IEnumerable<Block> Expand(FieldRepeater repeater, Option[] rows) {
		var copies = new List<Block>();
		for (var index = 0; index < rows.Length; index++) {
			var row = rows[index];
			var rowIndex = index.ToString(CultureInfo.InvariantCulture);
			Func<string, string> resolve = token => token switch {
				RowIndexToken => rowIndex,
				nameof(Option.Value) => row.Value,
				nameof(Option.Text) => row.Text,
				_ => row.Data != null && row.Data.TryGetValue(token, out var column) ? column ?? string.Empty : null
			};
			foreach (var template in repeater.Children ?? [])
				copies.AddRange(FormTree.Rewrite(template, item => [ResolveRowTokens(item, resolve)]));
		}
		return copies;
	}

	// Replaces a row's tokens in the parts of a block that a template may write them in.
	private static Block ResolveRowTokens(Block block, Func<string, string> resolve) {
		var resolved = block with { Id = Format(block.Id, resolve) };
		return resolved switch {
			ChoiceField choice => choice with { Label = Format(choice.Label, resolve), DataSource = Format(choice.DataSource, resolve) },
			Field field => field with { Label = Format(field.Label, resolve) },
			FieldRepeater nested => nested with { DataSource = Format(nested.DataSource, resolve) },
			Section section => section with { Title = Format(section.Title, resolve), Description = Format(section.Description, resolve) },
			TextBlock text => text with { Content = FormatContent(text.Content, resolve) },
			_ => resolved
		};
	}

	// Finishes a bind whose sources were read, giving the fields their values, options, rules and messages, and applying the section
	// descriptions and display policies.
	private Form EndBind(Form form, FormBindContext context, Dictionary<string, Option[]> sources) {
		// The copies bring identifiers of their own, which have to be as unique as the written ones.
		FormChecker.Validate(form).ThrowOnFailure();
		var choiceSources = GetChoiceSources(form, context).ToHashSet(StringComparer.Ordinal);

		// Give each field its value, options, rules and messages.
		var withFields = FormTree.Rewrite(form, block => [block is Field field ? BindField(form, field, context, sources, choiceSources) : block]);

		// Replace the tokens of each section description, innermost section first, so that a section can quote one inside it.
		var descriptions = ResolveDescriptions(withFields);
		var described = withFields with { Sections = (withFields.Sections ?? []).Select(section => (Section)Describe(section, descriptions)).ToArray() };

		// Apply the display policies, then mark everything as always shown, since nothing is left to decide.
		return ApplyDisplay(described, context.Mode == FormMode.View);
	}

	// Gives one field its value, the rows of its source, the rules it names and resolved messages.
	private Field BindField(Form form, Field field, FormBindContext context, Dictionary<string, Option[]> sources, HashSet<string> choiceSources) {
		// The value is the submitted one, or else the form's default with the host's tokens replaced.
		var bound = field with {
			Value = context.Values.TryGetValue(field.Id, out var submitted)
				? submitted
				: Format(field.Value, token => context.Tokens.TryGetValue(token, out var tokenValue) ? tokenValue : null)
		};

		// A choice field takes the rows of its source after the options written in it, and an option written without a value has its
		// text as its value, as it has in a page.
		if (bound is ChoiceField choice) {
			var rows = choiceSources.Contains(choice.DataSource ?? string.Empty) ? sources[choice.DataSource] : [];
			bound = choice with {
				Options = (choice.Options ?? [])
					.Concat(rows.Select(row => new Option(row.Value, row.Text) { Data = row.Data }))
					.Select(option => option.Value == null ? option with { Value = option.Text } : option)
					.ToArray()
			};
		}

		// The rules it names come first, then those its kind implies, then its own, each with its message resolved, so that a renderer
		// and a page see plain rules only.
		var rules = new List<Rule>();
		foreach (var name in (bound.Validation ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
			var shared = (form.ValidationRules ?? []).FirstOrDefault(set => set.Name == name) ?? GetValidationRules(name);
			if (shared == null)
				throw new InvalidOperationException($"The field '{bound.Id}' names the validation rules '{name}', which neither the form nor the host declares");
			rules.AddRange(shared.Rules ?? []);
		}
		if (bound is FileField file && (FileFieldChecker.GetAccept(file) != null || file.MaxSize != null))
			rules.Add(new FileRule { Accept = FileFieldChecker.GetAccept(file), MaxSize = file.MaxSize });
		rules.AddRange(bound.Rules ?? []);
		var ruleContext = new FormRuleContext(form, bound, Messages, _services);
		var invalidMessage = bound.InvalidMessage ?? FieldCheckers.For(bound).GetInvalidMessage(bound, Messages);
		return bound with {
			Rules = rules.Select(rule => rule with { Message = RuleCheckers.GetMessage(rule, ruleContext) }).ToArray(),
			Validation = null,
			RequiredMessage = bound.Required ? Messages.Resolve(bound.RequiredMessage ?? Messages.Required, bound) : bound.RequiredMessage,
			InvalidMessage = invalidMessage == null ? null : Messages.Resolve(invalidMessage, bound)
		};
	}

	// The description of each section with its tokens replaced. A token names a field, which gives its value, or a section, which gives
	// its own resolved description; the sections are resolved innermost and last first.
	private static Dictionary<Section, string> ResolveDescriptions(Form form) {
		var blocks = form.GetAllBlocks().ToArray();
		var named = blocks.Where(block => !string.IsNullOrEmpty(block.Id)).GroupBy(block => block.Id).ToDictionary(group => group.Key, group => group.First());
		var resolved = new Dictionary<Section, string>(ReferenceEqualityComparer.Instance);
		foreach (var section in blocks.OfType<Section>().Reverse())
			resolved[section] = Format(
				section.Description,
				token => named.TryGetValue(token, out var block)
					? block switch {
						Field field => string.IsNullOrEmpty(field.Value) ? "?" : field.Value,
						Section inner => resolved.TryGetValue(inner, out var text) ? text ?? string.Empty : inner.Description ?? string.Empty,
						_ => null
					}
					: null
			);
		return resolved;
	}

	// Gives each section its resolved description, looking each up before it is copied, since the descriptions are keyed by the sections read.
	private static Block Describe(Block block, Dictionary<Section, string> descriptions) {
		if (block is not Container container)
			return block;
		var children = (container.Children ?? []).Select(child => Describe(child, descriptions)).ToArray();
		return container is Section section && descriptions.TryGetValue(section, out var text)
			? section with { Description = text, Children = children }
			: container with { Children = children };
	}

	// A read-only view leaves out what is hidden or empty, and a form to fill in keeps a hidden field's value in a hidden field.
	private static Form ApplyDisplay(Form form, bool isView) {
		var shown = FormTree.Rewrite(form, block => {
			var display = GetDisplay(block);
			if (!isView) {
				if (display != FormDisplayPolicy.Hidden)
					return [block];
				return block switch {
					HiddenField => [block],
					Field field => [new HiddenField { Id = field.Id, Value = field.Value }],
					_ => []
				};
			}
			if (block is HiddenField || display == FormDisplayPolicy.Hidden)
				return [];
			if (display == FormDisplayPolicy.HiddenWhenEmpty && !FormTree.SelfAndDescendants(block).OfType<Field>().Any(field => !string.IsNullOrEmpty(field.Value)))
				return [];
			return [block];
		});
		return FormTree.Rewrite(shown, block => [block switch {
			Field field => field with { Display = FormDisplayPolicy.Always },
			Section section => section with { Display = FormDisplayPolicy.Always },
			_ => block
		}]);
	}

	private static FormDisplayPolicy GetDisplay(Block block)
		=> block switch {
			Field field => field.Display,
			Section section => section.Display,
			FieldRepeater repeater => repeater.Display,
			_ => FormDisplayPolicy.Always
		};

	// Replaces the tokens a resolver knows and leaves the others as they are written. A replaced value is not read again for tokens,
	// so that text a visitor typed can never be taken for a token. A formatter of its own asks the resolver alone, so that the
	// process's tokens, such as the folder it runs from, never reach a form.
	private static string Format(string text, Func<string, string> resolver)
		=> string.IsNullOrEmpty(text) ? text : new StringFormatter(new ActionTokenResolver(resolver)).Format(text);

	// Replaces the tokens in the strings of text, and in the strings and addresses inside its inline elements.
	private static object[] FormatContent(object[] content, Func<string, string> resolver)
		=> content?.Select(item => item switch {
			string text => Format(text, resolver),
			Link link => link with { Url = Format(link.Url, resolver), Content = FormatContent(link.Content, resolver) },
			InlineContainer inline => inline with { Content = FormatContent(inline.Content, resolver) },
			_ => item
		}).ToArray();

	// Reads the rows of one source of a form, once for a bind however many blocks name it.
	private void ReadSource(Form form, string name, FormValues values, Dictionary<string, Option[]> sources) {
		if (!sources.ContainsKey(name ?? string.Empty))
			sources[name ?? string.Empty] = CreateSourceReader(form, name, values) is { } source ? Tools.DataSources.ReadAll(source) : [];
	}

	// Reads the rows of one source of a form, once for a bind however many blocks name it.
	private async Task ReadSourceAsync(Form form, string name, FormValues values, Dictionary<string, Option[]> sources, CancellationToken cancellationToken) {
		if (!sources.ContainsKey(name ?? string.Empty))
			sources[name ?? string.Empty] = CreateSourceReader(form, name, values) is { } source ? await Tools.DataSources.ReadAllAsync(source, cancellationToken) : [];
	}

	// The data source of one source of a form, or null for a source that has no rows until a field it depends on has a value.
	private IDataSource<Option> CreateSourceReader(Form form, string name, FormValues values) {
		// A source the form does not declare is the host's source of that name.
		var declared = (form.DataSources ?? []).FirstOrDefault(source => source.Name == name) ?? new DataSource { Name = name };

		// A source whose locator names a field depends on it, and has no rows until that field has a value.
		var awaitsField = !string.IsNullOrEmpty(declared.Source) &&
			form.GetAllFields().Any(field => declared.Source.Contains($"{{{field.Id}}}")
				&& (!values.TryGetValue(field.Id, out var value) || string.IsNullOrEmpty(value)));
		if (awaitsField)
			return null;
		var provider = GetDataSourceProvider(declared.EffectiveProvider);
		if (provider == null)
			throw new InvalidOperationException($"The form data source '{name}' uses the provider '{declared.EffectiveProvider}', which is not registered");
		return provider.CreateDataSource(declared, values);
	}
}

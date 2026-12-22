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

namespace Sphere10.Framework.Application;

/// <summary>
/// Turns a definition into a bound form, which is a definition of its own that a renderer can draw without asking for anything.
/// The binder repeats each repeater over the rows of its source, fills in the values, fetches the options of the choice fields,
/// copies the shared validation rules into the fields that name them, resolves every message and section description, and applies
/// the display policies.
/// </summary>
/// <remarks>
/// The data source providers, the host's data sources and the host's shared validation rules are found by name among the named
/// registrations of the services. A host without a container derives and overrides <see cref="GetDataSourceProvider"/> and
/// <see cref="GetValidationRules"/>. The definition passed in is never changed.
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

	/// <summary>Binds a definition, reading its data sources synchronously.</summary>
	/// <param name="definition">The definition, which is left unchanged.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty new form.</param>
	/// <returns>The bound form.</returns>
	public FormDefinition Bind(FormDefinition definition, FormBindContext context = null) {
		// Each pass of the repeaters reads the sources it repeats over before it expands them.
		var (form, sources) = BeginBind(definition, ref context);
		for (var pass = 0; TryGetRepeaterSources(form, pass, out var names); pass++) {
			foreach (var name in names)
				ReadSource(form, name, context.Values, sources);
			ExpandRepeaters(form, sources);
		}

		// The choice fields' sources are read once the repeaters have made every field.
		foreach (var name in GetChoiceSources(form, context))
			ReadSource(form, name, context.Values, sources);
		return EndBind(form, context, sources);
	}

	/// <summary>Binds a definition.</summary>
	/// <param name="definition">The definition, which is left unchanged.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty new form.</param>
	/// <param name="cancellationToken">Cancels the fetching of the data sources.</param>
	/// <returns>The bound form.</returns>
	public async Task<FormDefinition> BindAsync(FormDefinition definition, FormBindContext context = null, CancellationToken cancellationToken = default) {
		// Each pass of the repeaters reads the sources it repeats over before it expands them.
		var (form, sources) = BeginBind(definition, ref context);
		for (var pass = 0; TryGetRepeaterSources(form, pass, out var names); pass++) {
			foreach (var name in names)
				await ReadSourceAsync(form, name, context.Values, sources, cancellationToken);
			ExpandRepeaters(form, sources);
		}

		// The choice fields' sources are read once the repeaters have made every field.
		foreach (var name in GetChoiceSources(form, context))
			await ReadSourceAsync(form, name, context.Values, sources, cancellationToken);
		return EndBind(form, context, sources);
	}

	/// <summary>The data source provider registered under a name, or null when there is none.</summary>
	/// <param name="name">The provider's name, such as <see cref="FormDataSource.HostProvider"/>.</param>
	protected virtual IFormDataSourceProvider GetDataSourceProvider(string name) => _services.GetNamedService<IFormDataSourceProvider>(name);

	/// <summary>The shared validation rules the host registered under a name, or null when there are none.</summary>
	/// <param name="name">The name a field's <c>validation</c> attribute uses.</param>
	protected virtual FormValidationRules GetValidationRules(string name) => _services.GetNamedService<FormValidationRules>(name);

	// Refuses a definition its author has to fix and returns a copy to bind, so that the caller's definition stays as it was written.
	private static (FormDefinition Form, Dictionary<string, FormOption[]> Sources) BeginBind(FormDefinition definition, ref FormBindContext context) {
		Guard.ArgumentNotNull(definition, nameof(definition));
		context ??= new FormBindContext();
		definition.Validate().ThrowOnFailure();
		return (FormDefinition.ReadJson(definition.WriteJson()), new Dictionary<string, FormOption[]>());
	}

	// The sources of the repeaters that the next pass expands, which are those outside any template. A form without repeaters has none.
	private static bool TryGetRepeaterSources(FormDefinition form, int pass, out string[] names) {
		names = GetRepeaterOwners(form).SelectMany(owner => owner.Fields.OfType<FormFieldRepeater>()).Select(repeater => repeater.DataSource).Distinct().ToArray();
		if (names.Length == 0)
			return false;
		Guard.Ensure(pass < MaxRepeaterDepth, $"The form's repeaters are nested more than {MaxRepeaterDepth} deep");
		return true;
	}

	// The containers outside every template that hold a repeater.
	private static IFormContainer[] GetRepeaterOwners(FormDefinition form) {
		var templates = form.GetAllControls().OfType<FormFieldRepeater>().SelectMany(repeater => repeater.SelfAndDescendants()).ToHashSet();
		return form.GetAllControls()
			.Where(control => !templates.Contains(control))
			.OfType<IFormContainer>()
			.Where(owner => owner.Fields.Any(control => control is FormFieldRepeater))
			.ToArray();
	}

	// The names of the sources whose rows become the options of the choice fields. A source the page fetches for itself is left to the page.
	private static string[] GetChoiceSources(FormDefinition form, FormBindContext context)
		=> form.GetAllFields()
			.OfType<FormChoiceField>()
			.Where(choice => !string.IsNullOrWhiteSpace(choice.DataSource))
			.Where(choice => context.ResolveAllSources
				|| form.DataSources.FirstOrDefault(source => source.Name == choice.DataSource) is not { Resolve: FormDataSourceResolve.Load })
			.Select(choice => choice.DataSource)
			.Distinct()
			.ToArray();

	// Repeats each template of one pass over the rows of its source, which were read already. A copy may hold a repeater of its own,
	// which the next pass expands.
	private static void ExpandRepeaters(FormDefinition form, Dictionary<string, FormOption[]> sources) {
		foreach (var owner in GetRepeaterOwners(form)) {
			var expanded = new List<FormControl>();
			foreach (var control in owner.Fields) {
				// Anything but a repeater stays where it is.
				if (control is not FormFieldRepeater repeater) {
					expanded.Add(control);
					continue;
				}

				// Each row yields one copy of the template, with the row's tokens replaced wherever a template may use them.
				var rows = sources[repeater.DataSource ?? string.Empty];
				for (var index = 0; index < rows.Length; index++) {
					var row = rows[index];
					var rowIndex = index.ToString(CultureInfo.InvariantCulture);
					Func<string, string> resolve = token => token switch {
						RowIndexToken => rowIndex,
						nameof(FormOption.Value) => row.Value,
						nameof(FormOption.Text) => row.Text,
						_ => row.Data != null && row.Data.TryGetValue(token, out var column) ? column ?? string.Empty : null
					};
					foreach (var copy in repeater.Fields.Select(template => Tools.Json.ReadFromString<FormControl>(Tools.Json.WriteToString(template)))) {
						foreach (var item in copy.SelfAndDescendants()) {
							item.ID = Format(item.ID, resolve);
							if (item is FormField field)
								field.Label = Format(field.Label, resolve);
							if (item is FormChoiceField choice)
								choice.DataSource = Format(choice.DataSource, resolve);
							if (item is FormFieldRepeater nested)
								nested.DataSource = Format(nested.DataSource, resolve);
							if (item is FormSection section) {
								section.Title = Format(section.Title, resolve);
								section.Description = Format(section.Description, resolve);
							}
						}
						expanded.Add(copy);
					}
				}
			}
			owner.Fields = expanded.ToArray();
		}
	}

	// Finishes a bind whose sources were read, giving the fields their values, options, rules and messages, and applying the section
	// descriptions and display policies.
	private FormDefinition EndBind(FormDefinition form, FormBindContext context, Dictionary<string, FormOption[]> sources) {
		// The copies bring identifiers of their own, which have to be as unique as the written ones.
		var values = context.Values;
		form.Validate().ThrowOnFailure();

		// Give each field its value, which is the submitted one or else the definition's default with the host's tokens replaced.
		foreach (var field in form.GetAllFields())
			field.Value = values.TryGetValue(field.ID, out var submitted)
				? submitted
				: Format(field.Value, token => context.Tokens.TryGetValue(token, out var tokenValue) ? tokenValue : null);

		// Each choice field takes the rows of its source after the options written in it.
		var choices = GetChoiceSources(form, context).ToHashSet();
		foreach (var choice in form.GetAllFields().OfType<FormChoiceField>().Where(choice => choices.Contains(choice.DataSource ?? string.Empty))) {
			var rows = sources[choice.DataSource];
			choice.Options = choice.Options.Concat(rows.Select(row => new FormOption(row.Value, row.Text) { Data = row.Data })).ToArray();
		}

		// An option written without a value has its text as its value, as it has in a page.
		foreach (var option in form.GetAllFields().OfType<FormChoiceField>().SelectMany(choice => choice.Options).Where(option => option.Value == null))
			option.Value = option.Text;

		// Give each field the rules it names and then its own, and resolve every message, so that a renderer and a page see plain rules only.
		foreach (var field in form.GetAllFields()) {
			var rules = new List<FormRule>();
			foreach (var name in (field.Validation ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
				var shared = form.ValidationRules.FirstOrDefault(set => set.Name == name) ?? GetValidationRules(name);
				if (shared == null)
					throw new InvalidOperationException($"The field '{field.ID}' names the validation rules '{name}', which neither the form nor the host declares");
				rules.AddRange(shared.Rules.Select(rule => Tools.Json.ReadFromString<FormRule>(Tools.Json.WriteToString(rule))));
			}
			if (field is FormFileField file && ((file.Accept ?? file.DefaultAccept) != null || file.MaxSize != null))
				rules.Add(new FormFileRule { Accept = file.Accept ?? file.DefaultAccept, MaxSize = file.MaxSize });
			field.Rules = rules.Concat(field.Rules).ToArray();
			field.Validation = null;
			var ruleContext = new FormRuleContext(form, field, Messages, _services);
			foreach (var rule in field.Rules)
				rule.Message = rule.GetMessage(ruleContext);
			if (field.Required)
				field.RequiredMessage = Messages.Resolve(field.RequiredMessage ?? Messages.Required, field);
			var invalidMessage = field.InvalidMessage ?? field.GetInvalidMessage(Messages);
			if (invalidMessage != null)
				field.InvalidMessage = Messages.Resolve(invalidMessage, field);
		}

		// Replace the tokens of each section description, innermost section first, so that a section can quote one inside it.
		var named = form.GetAllControls().Where(control => !string.IsNullOrEmpty(control.ID)).ToDictionary(control => control.ID);
		foreach (var section in form.GetAllControls().OfType<FormSection>().Reverse())
			section.Description = Format(
				section.Description,
				token => named.TryGetValue(token, out var control)
					? control switch {
						FormField field => string.IsNullOrEmpty(field.Value) ? "?" : field.Value,
						FormSection inner => inner.Description ?? string.Empty,
						_ => null
					}
					: null
			);

		// Apply the display policies. A read-only view leaves out what is hidden or empty, and a form to fill in keeps a hidden field's value.
		var isView = context.Mode == FormMode.View;
		Func<FormControl, bool> isShown = control =>
			!isView ? control.DisplayPolicy != FormDisplayPolicy.Hidden || control is FormField :
			control is FormHiddenField || control.DisplayPolicy == FormDisplayPolicy.Hidden ? false :
			control.DisplayPolicy != FormDisplayPolicy.HiddenWhenEmpty
			|| control.SelfAndDescendants().OfType<FormField>().Any(field => !string.IsNullOrEmpty(field.Value));
		form.Sections = form.Sections.Where(section => isShown(section)).ToArray();
		foreach (var container in form.GetAllControls().OfType<IFormContainer>().ToArray())
			container.Fields = container.Fields
				.Where(isShown)
				.Select(control => control is FormField { DisplayPolicy: FormDisplayPolicy.Hidden } and not FormHiddenField
					? new FormHiddenField { ID = control.ID, Value = ((FormField)control).Value }
					: control)
				.ToArray();
		foreach (var control in form.GetAllControls())
			control.DisplayPolicy = FormDisplayPolicy.Always;
		return form;
	}

	// Replaces the tokens a resolver knows and leaves the others as they are written. A replaced value is not read again for tokens,
	// so that text a visitor typed can never be taken for a token. A formatter of its own asks the resolver alone, so that the
	// process's tokens, such as the folder it runs from, never reach a form.
	private static string Format(string text, Func<string, string> resolver)
		=> string.IsNullOrEmpty(text) ? text : new StringFormatter(new ActionTokenResolver(resolver)).Format(text);

	// Reads the rows of one source of a form, once for a bind however many controls name it.
	private void ReadSource(FormDefinition form, string name, FormValues values, Dictionary<string, FormOption[]> sources) {
		if (!sources.ContainsKey(name ?? string.Empty))
			sources[name ?? string.Empty] = CreateSourceReader(form, name, values) is { } source ? Tools.DataSources.ReadAll(source) : [];
	}

	// Reads the rows of one source of a form, once for a bind however many controls name it.
	private async Task ReadSourceAsync(
		FormDefinition form,
		string name,
		FormValues values,
		Dictionary<string, FormOption[]> sources,
		CancellationToken cancellationToken
	) {
		if (!sources.ContainsKey(name ?? string.Empty))
			sources[name ?? string.Empty] = CreateSourceReader(form, name, values) is { } source ? await Tools.DataSources.ReadAllAsync(source, cancellationToken) : [];
	}

	// The data source of one source of a form, or null for a source that has no rows until a field it depends on has a value.
	private IDataSource<FormOption> CreateSourceReader(FormDefinition form, string name, FormValues values) {
		// A source the form does not declare is the host's source of that name.
		var declared = form.DataSources.FirstOrDefault(source => source.Name == name) ?? new FormDataSource { Name = name };

		// A source whose locator names a field depends on it, and has no rows until that field has a value.
		var awaitsField = !string.IsNullOrEmpty(declared.Source) &&
			form.GetAllFields().Any(field => declared.Source.Contains($"{{{field.ID}}}")
				&& (!values.TryGetValue(field.ID, out var value) || string.IsNullOrEmpty(value)));
		if (awaitsField)
			return null;
		var provider = GetDataSourceProvider(declared.EffectiveProvider);
		if (provider == null)
			throw new InvalidOperationException($"The form data source '{name}' uses the provider '{declared.EffectiveProvider}', which is not registered");
		return provider.CreateDataSource(declared, values);
	}
}

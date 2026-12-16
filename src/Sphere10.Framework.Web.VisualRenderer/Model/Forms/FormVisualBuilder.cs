// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Turns a bound form into the <see cref="FormBlock"/> the renderer draws. A section becomes a <see cref="FormSectionBlock"/>, a row of
/// columns the <see cref="ColumnListBlock"/> that a Notion column list becomes, a label or a link a <see cref="ParagraphBlock"/>, an
/// image a <see cref="MediaBlock"/>, and each field the record of its kind with its rules and messages.
/// </summary>
/// <remarks>
/// The builder reads a form that <see cref="FormBinder"/> has bound, which has no repeaters, no display policies and no unresolved
/// messages left. A product changes how a control is drawn by overriding the build step of its kind.
/// </remarks>
public class FormVisualBuilder {

	private static readonly Regex TokenPattern = new(@"\{([^{}]+)\}", RegexOptions.CultureInvariant);

	/// <summary>Creates a builder with the message texts of a form's own sentences.</summary>
	/// <param name="messages">The texts, normally the binder's.</param>
	public FormVisualBuilder(FormMessages messages = null) {
		Messages = messages ?? new FormMessages();
	}

	/// <summary>The texts of the form's own sentences, such as the summary heading and the message of a sent form.</summary>
	public FormMessages Messages { get; }

	/// <summary>Binds a definition, reading its sources synchronously, and builds its block with the hash of the definition as it was written.</summary>
	/// <param name="definition">The definition as its author wrote it.</param>
	/// <param name="binder">The binder that fetches its sources and fills in its values.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty form to fill in.</param>
	/// <param name="options">The page and receiver details, or null for none.</param>
	public FormBlock Build(FormDefinition definition, FormBinder binder, FormBindContext context = null, FormVisualOptions options = null) {
		Guard.ArgumentNotNull(definition, nameof(definition));
		Guard.ArgumentNotNull(binder, nameof(binder));
		context ??= new FormBindContext();
		var bound = binder.Bind(definition, context);
		return Build(bound, context.Mode, (options ?? new FormVisualOptions()) with { Hash = definition.GetHash() });
	}

	/// <summary>Binds a definition and builds its block, with the hash of the definition as it was written.</summary>
	/// <param name="definition">The definition as its author wrote it.</param>
	/// <param name="binder">The binder that fetches its sources and fills in its values.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty form to fill in.</param>
	/// <param name="options">The page and receiver details, or null for none.</param>
	/// <param name="cancellationToken">Stops the fetching of sources.</param>
	public async Task<FormBlock> BuildAsync(
		FormDefinition definition,
		FormBinder binder,
		FormBindContext context = null,
		FormVisualOptions options = null,
		CancellationToken cancellationToken = default
	) {
		Guard.ArgumentNotNull(definition, nameof(definition));
		Guard.ArgumentNotNull(binder, nameof(binder));
		context ??= new FormBindContext();
		var bound = await binder.BindAsync(definition, context, cancellationToken);
		return Build(bound, context.Mode, (options ?? new FormVisualOptions()) with { Hash = definition.GetHash() });
	}

	/// <summary>Builds the block of a bound form.</summary>
	/// <param name="form">The form as <see cref="FormBinder"/> bound it.</param>
	/// <param name="mode">The mode the form was bound for.</param>
	/// <param name="options">The page and receiver details, or null for none.</param>
	public virtual FormBlock Build(FormDefinition form, FormMode mode, FormVisualOptions options = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		options ??= new FormVisualOptions();
		return new FormBlock {
			Name = form.Name ?? string.Empty,
			Version = form.Version,
			Hash = options.Hash,
			Title = form.Title,
			Description = form.Description,
			Mode = mode,
			Action = options.Action,
			SubmitText = string.IsNullOrWhiteSpace(form.Submit?.Text) ? "Submit" : form.Submit.Text,
			SubmittedMessage = string.IsNullOrWhiteSpace(form.Submit?.Message) ? Messages.Submitted : form.Submit.Message,
			Redirect = form.Submit?.Redirect,
			NeedsAttentionMessage = Messages.NeedsAttention,
			SubmitFailedMessage = Messages.SubmitFailed,
			KeepDraft = form.Submit?.KeepDraft ?? false,
			CaptchaSiteKey = options.CaptchaSiteKey,
			CaptchaFrameUrl = options.CaptchaFrameUrl,
			ReceiverState = options.ReceiverState,
			// A message that names no field of the form concerns the form as a whole.
			Errors = options.Errors
				.Where(error => string.IsNullOrEmpty(error.Field) || !form.GetAllFields().Any(field => field.ID == error.Field))
				.Select(error => error.Message)
				.ToArray(),
			Children = form.Sections.Select(section => BuildControl(section, form, mode, options)).ToArray()
		};
	}

	/// <summary>Builds the visual node of one control, dispatching on its kind.</summary>
	/// <param name="control">The control.</param>
	/// <param name="form">The bound form it belongs to.</param>
	/// <param name="mode">The mode the form was bound for.</param>
	/// <param name="options">The page and receiver details.</param>
	protected virtual VisualNode BuildControl(FormControl control, FormDefinition form, FormMode mode, FormVisualOptions options)
		=> control switch {
			FormSection section => BuildSection(section, form, mode, options),
			FormColumns columns => BuildColumns(columns, form, mode, options),
			FormColumn column => BuildColumn(column, form, mode, options),
			FormLabel label => new ParagraphBlock { Text = [new TextInline { Text = label.Text ?? string.Empty }] },
			FormHtmlLink link => new ParagraphBlock { Text = [new TextInline { Text = link.Text ?? link.Url ?? string.Empty, Url = link.Url }] },
			FormImage image => new MediaBlock { Type = MediaType.Image, Url = image.Url ?? image.File ?? string.Empty, AltText = image.Alt ?? string.Empty },
			FormField field => BuildField(field, form, mode, options),
			FormFieldRepeater repeater => throw new InvalidOperationException($"The FieldRepeater '{repeater.ID}' was not expanded. Build a form the binder has bound."),
			_ => throw new NotSupportedException($"A form control of type {control.GetType().Name} has no visual node")
		};

	/// <summary>Builds a section with the nodes of its controls.</summary>
	protected virtual FormSectionBlock BuildSection(FormSection section, FormDefinition form, FormMode mode, FormVisualOptions options)
		=> new() {
			Title = section.Title,
			Description = section.Description,
			Children = section.Fields.Select(control => BuildControl(control, form, mode, options)).ToArray()
		};

	/// <summary>Builds a row of columns, where a control written directly in the row is a cell of its own.</summary>
	protected virtual ColumnListBlock BuildColumns(FormColumns columns, FormDefinition form, FormMode mode, FormVisualOptions options)
		=> new() {
			Columns = columns.Fields
				.Select(control => control as FormColumn ?? new FormColumn { Fields = [control] })
				.Select(column => BuildColumn(column, form, mode, options))
				.ToArray()
		};

	/// <summary>Builds one cell of a row, whose width is its share of the row, or the theme's choice when it has none.</summary>
	protected virtual ColumnBlock BuildColumn(FormColumn column, FormDefinition form, FormMode mode, FormVisualOptions options)
		=> new() {
			Width = column.Width > 0 ? column.Width : null,
			Children = column.Fields.Select(control => BuildControl(control, form, mode, options)).ToArray()
		};

	/// <summary>Builds a field as the record of its kind, with what every field shares.</summary>
	protected virtual FormFieldBlock BuildField(FormField field, FormDefinition form, FormMode mode, FormVisualOptions options) {
		FormFieldBlock block = field switch {
			FormChoiceField choice => BuildChoice(choice, form, options),
			FormCheckBox checkBox => new FormCheckBoxBlock { Checked = checkBox.Checked, DisplayText = checkBox.DisplayText },
			FormFileField file => BuildFile(file, options),
			_ => new FormInputBlock { Kind = GetInputKind(field), DisplayValue = field.FormatForReading(field.Value ?? string.Empty) }
		};
		return block with {
			Name = field.ID,
			Label = field.Label ?? field.ID,
			Help = field.Help,
			Placeholder = field.Placeholder,
			Required = field.Required,
			RequiredMessage = field.RequiredMessage,
			InvalidMessage = field.InvalidMessage,
			Value = field.Value,
			Rules = field.Rules.Select(BuildRule).ToArray(),
			Error = options.Errors.FirstOrDefault(error => error.Field == field.ID)?.Message
		};
	}

	/// <summary>
	/// Builds a choice field with its options. Its options are fetched by the page when its source is marked to load or names a field
	/// whose value it takes.
	/// </summary>
	protected virtual FormChoiceBlock BuildChoice(FormChoiceField choice, FormDefinition form, FormVisualOptions options) {
		var declared = form.DataSources.FirstOrDefault(source => source.Name == choice.DataSource);
		var dependsOn = declared?.Source == null
			? Array.Empty<string>()
			: TokenPattern.Matches(declared.Source).Select(match => match.Groups[1].Value)
				.Where(token => form.GetAllFields().Any(field => field.ID == token)).Distinct().ToArray();
		var fetched = declared != null && (declared.Resolve == FormDataSourceResolve.Load || dependsOn.Length > 0);
		return new FormChoiceBlock {
			Kind = choice switch {
				FormRadioList => FormChoiceKind.Radio,
				FormCheckList => FormChoiceKind.Check,
				_ => FormChoiceKind.DropDown
			},
			Options = choice.Options.Select(option => new FormOptionData { Value = option.Value ?? string.Empty,
				Text = option.Text ?? option.Value ?? string.Empty }).ToArray(),
			Source = fetched ? BuildSource(declared, dependsOn, options) : null
		};
	}

	/// <summary>
	/// Returns where the page fetches a source from: a <c>url</c> source from its own address, and any other from the receiver's
	/// address of named sources. A source the page cannot reach returns null and keeps the options the page was drawn with.
	/// </summary>
	protected virtual FormSourceData BuildSource(FormDataSource source, string[] dependsOn, FormVisualOptions options) {
		if (source.EffectiveProvider == FormDataSource.UrlProvider)
			return new FormSourceData {
				Url = source.Source ?? string.Empty,
				ValueField = source.ValueField ?? "value",
				TextField = source.TextField ?? "text",
				DependsOn = dependsOn
			};
		if (string.IsNullOrWhiteSpace(options.SourceUrl))
			return null;

		// The receiver reads the values the source depends on from the query, and its rows are already options.
		var address = options.SourceUrl.Replace("{Name}", Uri.EscapeDataString(source.Name ?? string.Empty), StringComparison.Ordinal);
		var query = dependsOn.Select(field => Uri.EscapeDataString(field) + "={" + field + "}").ToDelimittedString("&");
		return new FormSourceData {
			Url = query.Length == 0 ? address : address + (address.Contains('?') ? "&" : "?") + query,
			DependsOn = dependsOn
		};
	}

	/// <summary>Builds a file field, which a form drawn as answers shows by the name of the file it holds.</summary>
	protected virtual FormFileBlock BuildFile(FormFileField file, FormVisualOptions options) {
		var stored = options.Files.FirstOrDefault(candidate => candidate.Field == file.ID || candidate.Key.ToString() == file.Value);
		return new FormFileBlock {
			Kind = file switch {
				FormPhotoBox => FormFileKind.Photo,
				FormVideoBox => FormFileKind.Video,
				_ => FormFileKind.Attachment
			},
			Accept = file.Accept ?? file.DefaultAccept,
			FileName = stored?.FileName,
			FileUrl = string.IsNullOrEmpty(file.Value) || string.IsNullOrWhiteSpace(options.FileUrl)
				? null
				: options.FileUrl.Replace("{Value}", Uri.EscapeDataString(file.Value), StringComparison.Ordinal)
		};
	}

	/// <summary>Builds a rule with its resolved message and the parameters of its kind.</summary>
	protected virtual FormRuleData BuildRule(FormRule rule)
		=> rule switch {
			FormLengthRule length => new FormRuleData { Type = "length", Min = Count(length.Min), Max = Count(length.Max) },
			FormRangeRule range => new FormRuleData { Type = "range", Min = NullIfEmpty(range.Min), Max = NullIfEmpty(range.Max) },
			FormPatternRule pattern => new FormRuleData { Type = "pattern", Pattern = pattern.Value },
			FormCountRule count => new FormRuleData { Type = "count", Min = Count(count.Min), Max = Count(count.Max) },
			FormEqualToRule equalTo => new FormRuleData { Type = "equalTo", Field = equalTo.Field },
			FormFileRule file => new FormRuleData {
				Type = "file",
				Accept = NullIfEmpty(file.Accept),
				MaxBytes = FormFileRule.TryParseSize(file.MaxSize, out var bytes) ? bytes : null
			},
			FormCustomRule custom => new FormRuleData { Type = "custom", Name = custom.Name },
			_ => new FormRuleData { Type = "custom", Name = rule.GetType().Name }
		} with {
			Message = rule.Message ?? string.Empty
		};

	/// <summary>Returns the kind of input of a field that is neither a choice, a check box nor a file.</summary>
	protected static FormInputKind GetInputKind(FormField field)
		=> field switch {
			FormTextBox { Multiline: true } => FormInputKind.Multiline,
			FormEmailBox => FormInputKind.Email,
			FormPhoneBox => FormInputKind.Phone,
			FormUrlBox => FormInputKind.Url,
			FormNumberBox => FormInputKind.Number,
			FormDateBox => FormInputKind.Date,
			FormTimeBox => FormInputKind.Time,
			FormDateTimeBox => FormInputKind.DateTime,
			FormHiddenField => FormInputKind.Hidden,
			_ => FormInputKind.Text
		};

	private static string Count(int value) => value > 0 ? value.ToString(CultureInfo.InvariantCulture) : null;

	private static string NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;
}

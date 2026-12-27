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
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// Prepares a <see cref="Form"/> for drawing: it binds the form and turns the bound form into the <see cref="FormView"/> the renderer draws.
/// A section becomes a <see cref="FormSectionView"/>, each field the view of its kind with its rules and messages, and every other block,
/// such as a paragraph, a picture or a row of columns, stays the block it is with the fields inside it prepared.
/// </summary>
/// <remarks>
/// The form is the data model of <see cref="Sphere10.Framework.Data.Forms"/>, and the view is the renderer's: the preparer is where one
/// becomes the other. As a <see cref="VisualNodePreparerBase{TNode}"/> it prepares the forms a page holds as <see cref="EmbeddedForm"/>
/// blocks through <see cref="VisualPagePreparer"/>, reading the <see cref="FormBindContext"/> and the <see cref="FormViewOptions"/> of the
/// <see cref="VisualPrepareContext"/>. A product changes how a block is drawn by overriding the build step of its kind.
/// </remarks>
public class FormPreparer : VisualNodePreparerBase<Form> {

	private static readonly Regex TokenPattern = new(@"\{([^{}]+)\}", RegexOptions.CultureInvariant);

	/// <summary>Creates a preparer.</summary>
	/// <param name="binder">The binder that fetches a form's sources and fills in its values.</param>
	public FormPreparer(FormBinder binder) {
		Guard.ArgumentNotNull(binder, nameof(binder));
		Binder = binder;
	}

	/// <summary>The binder that fetches a form's sources and fills in its values.</summary>
	public FormBinder Binder { get; }

	/// <summary>The texts of the form's own sentences, such as the summary heading and the message of a sent form, which are the binder's.</summary>
	public FormMessages Messages => Binder.Messages;

	/// <summary>Binds a form, reading its sources synchronously, and builds its view with the hash of the form as it was written.</summary>
	/// <param name="form">The form as its author wrote it.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty form to fill in.</param>
	/// <param name="options">The page and receiver details, or null for none.</param>
	public FormView Prepare(Form form, FormBindContext context = null, FormViewOptions options = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		context ??= new FormBindContext();
		var bound = Binder.Bind(form, context);
		return Build(bound, context.Mode, (options ?? new FormViewOptions()) with { Hash = form.GetHash() });
	}

	/// <summary>Binds a form and builds its view, with the hash of the form as it was written.</summary>
	/// <param name="form">The form as its author wrote it.</param>
	/// <param name="context">The values, the mode and the host's tokens, or null for an empty form to fill in.</param>
	/// <param name="options">The page and receiver details, or null for none.</param>
	/// <param name="cancellationToken">Stops the fetching of sources.</param>
	public async Task<FormView> PrepareAsync(Form form, FormBindContext context, FormViewOptions options = null, CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(form, nameof(form));
		context ??= new FormBindContext();
		var bound = await Binder.BindAsync(form, context, cancellationToken);
		return Build(bound, context.Mode, (options ?? new FormViewOptions()) with { Hash = form.GetHash() });
	}

	/// <inheritdoc />
	public override async Task<Block> PrepareAsync(Form node, VisualPrepareContext context, CancellationToken cancellationToken = default)
		=> await PrepareAsync(node, context?.Get<FormBindContext>(), context?.Get<FormViewOptions>(), cancellationToken);

	/// <summary>Builds the view of a bound form.</summary>
	/// <param name="form">The form as <see cref="FormBinder"/> bound it.</param>
	/// <param name="mode">The mode the form was bound for.</param>
	/// <param name="options">The page and receiver details, or null for none.</param>
	public virtual FormView Build(Form form, FormMode mode, FormViewOptions options = null) {
		Guard.ArgumentNotNull(form, nameof(form));
		options ??= new FormViewOptions();
		return new FormView {
			Id = form.Id,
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
				.Where(error => string.IsNullOrEmpty(error.Field) || !form.GetAllFields().Any(field => field.Id == error.Field))
				.Select(error => error.Message)
				.ToArray(),
			Children = (form.Sections ?? []).Select(section => BuildBlock(section, form, mode, options)).ToArray()
		};
	}

	/// <summary>Builds the visual node of one block, dispatching on its kind.</summary>
	/// <param name="block">The block.</param>
	/// <param name="form">The bound form it belongs to.</param>
	/// <param name="mode">The mode the form was bound for.</param>
	/// <param name="options">The page and receiver details.</param>
	protected virtual Block BuildBlock(Block block, Form form, FormMode mode, FormViewOptions options)
		=> block switch {
			Section section => BuildSection(section, form, mode, options),
			Columns columns => BuildColumns(columns, form, mode, options),
			Field field => BuildField(field, form, mode, options),
			FieldRepeater repeater => throw new InvalidOperationException($"The FieldRepeater '{repeater.Id}' was not expanded. Build a form the binder has bound."),
			Container container => container with { Children = (container.Children ?? []).Select(child => BuildBlock(child, form, mode, options)).ToArray() },
			_ => block
		};

	/// <summary>Builds a section with the nodes of its blocks.</summary>
	protected virtual FormSectionView BuildSection(Section section, Form form, FormMode mode, FormViewOptions options)
		=> new() {
			Id = section.Id,
			Title = section.Title,
			Description = section.Description,
			Children = (section.Children ?? []).Select(block => BuildBlock(block, form, mode, options)).ToArray()
		};

	/// <summary>
	/// Builds a row of columns, where a block written directly in the row is a cell of its own. Widths stay as written: they are weights
	/// of the row, which the renderer shares out.
	/// </summary>
	protected virtual Columns BuildColumns(Columns columns, Form form, FormMode mode, FormViewOptions options)
		=> columns with {
			Children = (columns.Children ?? [])
				.Select(block => block as Column ?? new Column { Children = [block] })
				.Select(cell => cell with { Children = (cell.Children ?? []).Select(child => BuildBlock(child, form, mode, options)).ToArray() })
				.ToArray<Block>()
		};

	/// <summary>Builds a field as the view of its kind, with what every field shares.</summary>
	protected virtual FieldView BuildField(Field field, Form form, FormMode mode, FormViewOptions options) {
		FieldView view = field switch {
			ChoiceField choice => BuildChoice(choice, form, options),
			CheckBox checkBox => new CheckBoxView { Checked = checkBox.Checked, DisplayText = CheckBoxChecker.GetDisplayText(checkBox) },
			FileField file => BuildFile(file, options),
			_ => new InputView { Kind = GetInputKind(field), DisplayValue = FieldCheckers.For(field).FormatForReading(field, field.Value ?? string.Empty) }
		};
		return view with {
			Name = field.Id,
			Label = field.Label ?? field.Id,
			Help = field.Help,
			Placeholder = field.Placeholder,
			Required = field.Required,
			RequiredMessage = field.RequiredMessage,
			InvalidMessage = field.InvalidMessage,
			Value = field.Value,
			Rules = (field.Rules ?? []).Select(BuildRule).ToArray(),
			Error = options.Errors.FirstOrDefault(error => error.Field == field.Id)?.Message
		};
	}

	/// <summary>
	/// Builds a choice field with its options. Its options are fetched by the page when its source is marked to load or names a field
	/// whose value it takes.
	/// </summary>
	protected virtual ChoiceView BuildChoice(ChoiceField choice, Form form, FormViewOptions options) {
		var declared = (form.DataSources ?? []).FirstOrDefault(source => source.Name == choice.DataSource);
		var dependsOn = declared?.Source == null
			? Array.Empty<string>()
			: TokenPattern.Matches(declared.Source).Select(match => match.Groups[1].Value)
				.Where(token => form.GetAllFields().Any(field => field.Id == token)).Distinct().ToArray();
		var fetched = declared != null && (declared.Resolve == FormDataSourceResolve.Load || dependsOn.Length > 0);
		return new ChoiceView {
			Kind = choice switch {
				RadioList => FormChoiceKind.Radio,
				CheckList => FormChoiceKind.Check,
				_ => FormChoiceKind.DropDown
			},
			Options = (choice.Options ?? []).Select(option => new FormOptionData { Value = option.Value ?? string.Empty,
				Text = option.Text ?? option.Value ?? string.Empty }).ToArray(),
			Source = fetched ? BuildSource(declared, dependsOn, options) : null
		};
	}

	/// <summary>
	/// Returns where the page fetches a source from: a <c>url</c> source from its own address, and any other from the receiver's
	/// address of named sources. A source the page cannot reach returns null and keeps the options the page was drawn with.
	/// </summary>
	protected virtual FormSourceData BuildSource(DataSource source, string[] dependsOn, FormViewOptions options) {
		if (source.EffectiveProvider == DataSource.UrlProvider)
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
	protected virtual FileView BuildFile(FileField file, FormViewOptions options) {
		var stored = options.Files.FirstOrDefault(candidate => candidate.Field == file.Id || candidate.Key.ToString() == file.Value);
		return new FileView {
			Kind = file switch {
				PhotoBox => FormFileKind.Photo,
				VideoBox => FormFileKind.Video,
				_ => FormFileKind.Attachment
			},
			Accept = FileFieldChecker.GetAccept(file),
			FileName = stored?.FileName,
			FileUrl = string.IsNullOrEmpty(file.Value) || string.IsNullOrWhiteSpace(options.FileUrl)
				? null
				: options.FileUrl.Replace("{Value}", Uri.EscapeDataString(file.Value), StringComparison.Ordinal)
		};
	}

	/// <summary>Builds a rule with its resolved message and the parameters of its kind.</summary>
	protected virtual FormRuleData BuildRule(Rule rule)
		=> rule switch {
			LengthRule length => new FormRuleData { Type = "length", Min = Count(length.Min), Max = Count(length.Max) },
			RangeRule range => new FormRuleData { Type = "range", Min = NullIfEmpty(range.Min), Max = NullIfEmpty(range.Max) },
			PatternRule pattern => new FormRuleData { Type = "pattern", Pattern = pattern.Value },
			CountRule count => new FormRuleData { Type = "count", Min = Count(count.Min), Max = Count(count.Max) },
			EqualToRule equalTo => new FormRuleData { Type = "equalTo", Field = equalTo.Field },
			FileRule file => new FormRuleData {
				Type = "file",
				Accept = NullIfEmpty(file.Accept),
				MaxBytes = FileRuleChecker.TryParseSize(file.MaxSize, out var bytes) ? bytes : null
			},
			CustomRule custom => new FormRuleData { Type = "custom", Name = custom.Name },
			_ => new FormRuleData { Type = "custom", Name = rule.GetType().Name }
		} with {
			Message = rule.Message ?? string.Empty
		};

	/// <summary>Returns the kind of input of a field that is neither a choice, a check box nor a file.</summary>
	protected static FormInputKind GetInputKind(Field field)
		=> field switch {
			TextBox { Multiline: true } => FormInputKind.Multiline,
			EmailBox => FormInputKind.Email,
			PhoneBox => FormInputKind.Phone,
			UrlBox => FormInputKind.Url,
			NumberBox => FormInputKind.Number,
			DateBox => FormInputKind.Date,
			TimeBox => FormInputKind.Time,
			DateTimeBox => FormInputKind.DateTime,
			HiddenField => FormInputKind.Hidden,
			_ => FormInputKind.Text
		};

	private static string Count(int value) => value > 0 ? value.ToString(CultureInfo.InvariantCulture) : null;

	private static string NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;
}

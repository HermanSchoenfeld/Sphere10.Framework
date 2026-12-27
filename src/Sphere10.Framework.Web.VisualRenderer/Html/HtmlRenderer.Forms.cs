// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

// The forms part: draws a FormView as a complete HTML form from the form_* templates of the theme. A form to fill in is a real <form>
// with its native constraint attributes, a specification of each field for the forms script, its messages in their slots and the spam
// trap, and it asks the main part to load the forms runtime once per page. A form drawn as answers is plain text under its labels.
public partial class HtmlRenderer {

	private const string FormsRuntimeMarker = "<!--sphere10-forms-runtime-->";
	private const string SignatureRuntimeMarker = "<!--sphere10-forms-signature-runtime-->";

	#region Forms

	/// <summary>Renders a form, as a form to fill in or edit, or as the answers of a submission.</summary>
	/// <param name="form">The form.</param>
	protected override string Render(FormView form) {
		var heading = form.Title.IsNullOrWhiteSpace() && form.Description.IsNullOrWhiteSpace()
			? string.Empty
			: RenderTemplate(
				"form_heading",
				new RenderTokens {
					["title"] = Render(form.Title),
					["description"] = form.Description.IsNullOrWhiteSpace()
						? string.Empty
						: RenderTemplate("form_description", new RenderTokens { ["text"] = Render(form.Description) })
				}
			);
		if (form.Mode == FormMode.View)
			return RenderTemplate("form_view", new RenderTokens(form) { ["heading"] = heading, ["contents"] = RenderChildPageItems() });

		// The summary lists the fields whose messages the form was drawn with, and stays hidden until the page or the script fills it.
		var anchor = RenderingContext.GetAnchor(form);
		var fields = VisualTraversalOf(form).OfType<FieldView>().ToArray();
		var failing = fields.Where(field => !field.Error.IsNullOrEmpty()).ToArray();
		var hasFiles = fields.OfType<FileView>().Any();
		var attributes = new StringBuilder();
		AppendAttribute(attributes, "data-ln-form-submitted-message", form.SubmittedMessage);
		AppendAttribute(attributes, "data-ln-form-failed-message", form.SubmitFailedMessage);
		AppendAttribute(attributes, "data-ln-form-redirect", form.Redirect);
		AppendAttribute(attributes, "data-ln-form-receiver-state", form.ReceiverState);
		if (form.KeepDraft)
			attributes.Append(" data-ln-form-keep-draft");
		if (form.Action.IsNullOrWhiteSpace())
			attributes.Append(" data-ln-form-preview");
		return RenderTemplate(
			"form",
			new RenderTokens(form) {
				["mode"] = form.Mode.ToString().ToLowerInvariant(),
				["heading"] = heading,
				["action"] = Encode(form.Action ?? string.Empty, true, false, false),
				["enctype"] = hasFiles ? "multipart/form-data" : "application/x-www-form-urlencoded",
				["name"] = Encode(form.Name, true, false, false),
				["version"] = Encode(form.Version ?? string.Empty, true, false, false),
				["hash"] = Encode(form.Hash ?? string.Empty, true, false, false),
				["form_attributes"] = attributes.ToString(),
				["needs_attention"] = Render(form.NeedsAttentionMessage),
				["summary_hidden"] = failing.Length == 0 ? " hidden" : string.Empty,
				["summary"] = Merge(failing.Select(field => RenderTemplate(
					"form_summary_item",
					new RenderTokens { ["control_id"] = GetControlId(anchor, field), ["text"] = Render(field.Error) }
				))),
				["contents"] = RenderChildPageItems(),
				["captcha"] = form.SubmitCaptcha == null ? string.Empty : RenderCaptcha(form.SubmitCaptcha),
				["errors_hidden"] = form.Errors.Length == 0 ? " hidden" : string.Empty,
				["errors"] = form.Errors.Select(Render).ToDelimittedString("<br />"),
				["submit"] = RenderTemplate(
					"form_submit",
					new RenderTokens { ["text"] = Render(form.SubmitText), ["attributes"] = form.Action.IsNullOrWhiteSpace() ? " disabled" : string.Empty }
				),
				["submitted_message"] = Render(form.SubmittedMessage),
				["runtime"] = FormsRuntimeMarker
			}
		);
	}

	/// <summary>Renders a section with its heading, its description and its controls.</summary>
	/// <param name="section">The section.</param>
	protected override string Render(FormSectionView section)
		=> RenderTemplate(
			"form_section",
			new RenderTokens(section) {
				["title"] = section.Title.IsNullOrWhiteSpace()
					? string.Empty
					: RenderTemplate("form_section_title", new RenderTokens { ["text"] = Render(section.Title) }),
				["description"] = section.Description.IsNullOrWhiteSpace()
					? string.Empty
					: RenderTemplate("form_section_description", new RenderTokens { ["text"] = Render(section.Description) }),
				["contents"] = RenderChildPageItems()
			}
		);

	/// <summary>Renders a captcha that stands among the fields, where its author wrote it. A form drawn as answers shows none.</summary>
	/// <param name="captcha">The captcha.</param>
	protected override string Render(CaptchaView captcha) => IsFormView() ? string.Empty : RenderCaptcha(captcha);

	/// <summary>
	/// Renders the holder of a captcha, which the forms runtime fills with the captcha or with the receiver's frame, or nothing when the host
	/// supplied no captcha. It is drawn among the fields or, for the form's <see cref="FormView.SubmitCaptcha"/>, after the submit button.
	/// </summary>
	/// <param name="captcha">The captcha.</param>
	protected virtual string RenderCaptcha(CaptchaView captcha)
		=> !captcha.IsShown
			? string.Empty
			: RenderTemplate(
				"form_captcha",
				new RenderTokens {
					["site_key"] = Encode(captcha.SiteKey ?? string.Empty, true, false, false),
					["frame_url"] = Encode(captcha.FrameUrl ?? string.Empty, true, false, false)
				}
			);

	/// <summary>Renders a typed input: a line, a text area or a hidden value, with the native constraints of its kind and rules.</summary>
	/// <param name="input">The input.</param>
	protected override string Render(InputView input) {
		if (IsFormView())
			return RenderFormValue(input, input.Value.IsNullOrEmpty() ? null : Encode(input.DisplayValue ?? input.Value, true, false, true));
		if (input.Kind == FormInputKind.Hidden)
			return RenderTemplate("form_input_hidden",
				new RenderTokens { ["name"] = Encode(input.Name, true, false, false), ["value"] = Encode(input.Value, true, false, false) });

		// The native constraints repeat what the rules say, for a browser that runs no script.
		var anchor = GetFormAnchor();
		var attributes = GetCommonAttributes(anchor, input);
		AppendAttribute(attributes, "placeholder", input.Placeholder);
		var lengths = input.Rules.Where(rule => rule.Type == "length").ToArray();
		AppendAttribute(attributes, "minlength",
			lengths.Select(rule => ToInteger(rule.Min)).Where(value => value > 0).Max(value => value as int?)?.ToString(CultureInfo.InvariantCulture));
		AppendAttribute(attributes, "maxlength",
			lengths.Select(rule => ToInteger(rule.Max)).Where(value => value > 0).Min(value => value as int?)?.ToString(CultureInfo.InvariantCulture));
		var range = input.Rules.FirstOrDefault(rule => rule.Type == "range");
		AppendAttribute(attributes, "min", range?.Min);
		AppendAttribute(attributes, "max", range?.Max);
		AppendAttribute(attributes, "pattern",
			input.Rules.FirstOrDefault(rule => rule.Type == "pattern")?.Pattern ?? (input.Kind == FormInputKind.Phone ? PhoneBox.Pattern : null));
		attributes.Append(input.Kind switch {
			FormInputKind.Number => " step=\"any\" inputmode=\"decimal\"",
			FormInputKind.Email => " autocomplete=\"email\"",
			FormInputKind.Phone => " autocomplete=\"tel\"",
			_ => string.Empty
		});
		var control = input.Kind == FormInputKind.Multiline
			? RenderTemplate("form_input_multiline", GetControlTokens(anchor, input, attributes))
			: RenderTemplate(
				"form_input",
				new RenderTokens(GetControlTokens(anchor, input, attributes)) {
					["input_type"] = input.Kind switch {
						FormInputKind.Email => "email",
						FormInputKind.Phone => "tel",
						FormInputKind.Url => "url",
						FormInputKind.Number => "number",
						FormInputKind.Date => "date",
						FormInputKind.Time => "time",
						FormInputKind.DateTime => "datetime-local",
						_ => "text"
					}
				}
			);
		return RenderFormField(anchor, input, control, true);
	}

	/// <summary>Renders a drop-down, radio list or check list with its options, and the source the page fetches them from when it has one.</summary>
	/// <param name="choice">The choice field.</param>
	protected override string Render(ChoiceView choice) {
		var chosen = choice.Kind == FormChoiceKind.Check ? CheckList.Split(choice.Value).ToHashSet(StringComparer.Ordinal) : [choice.Value ?? string.Empty];
		if (IsFormView()) {
			// An answer shows the text of its option, and a value no option has any longer shows as it was submitted.
			var texts = chosen.Where(value => value.Length > 0)
				.Select(value => choice.Options.FirstOrDefault(option => option.Value == value)?.Text ?? value)
				.ToArray();
			return RenderFormValue(choice, texts.Length == 0 ? null : texts.Select(Render).ToDelimittedString("<br />"));
		}

		var anchor = GetFormAnchor();
		var controlId = GetControlId(anchor, choice);
		var attributes = GetCommonAttributes(anchor, choice);
		if (choice.Source != null)
			AppendAttribute(attributes, "data-ln-form-source", new JsonObject {
				["url"] = choice.Source.Url,
				["valueField"] = choice.Source.ValueField,
				["textField"] = choice.Source.TextField,
				["dependsOn"] = new JsonArray(choice.Source.DependsOn.Select(field => (JsonNode)field).ToArray())
			}.ToJsonString());
		string control;
		switch (choice.Kind) {
			case FormChoiceKind.Radio:
				// A radio group is required through each of its buttons, and its own element only carries the state.
				attributes.Replace(" required", string.Empty);
				control = RenderTemplate("form_choice_radio", new RenderTokens(GetControlTokens(anchor, choice, attributes)) {
					["options"] = Merge(choice.Options.Select((option, index) => RenderTemplate(
						"form_choice_radio_item",
						new RenderTokens {
							["item_id"] = controlId + "-" + (index + 1).ToString(CultureInfo.InvariantCulture),
							["name"] = Encode(choice.Name, true, false, false),
							["value"] = Encode(option.Value, true, false, false),
							["text"] = Render(option.Text),
							["checked"] = chosen.Contains(option.Value) ? " checked" : string.Empty,
							["item_attributes"] = choice.Required ? " required" : string.Empty
						}
					)))
				});
				break;
			case FormChoiceKind.Check:
				attributes.Replace(" required", string.Empty);
				control = RenderTemplate("form_choice_check", new RenderTokens(GetControlTokens(anchor, choice, attributes)) {
					["options"] = Merge(choice.Options.Select((option, index) => RenderTemplate(
						"form_choice_check_item",
						new RenderTokens {
							["item_id"] = controlId + "-" + (index + 1).ToString(CultureInfo.InvariantCulture),
							["name"] = Encode(choice.Name, true, false, false),
							["value"] = Encode(option.Value, true, false, false),
							["text"] = Render(option.Text),
							["checked"] = chosen.Contains(option.Value) ? " checked" : string.Empty
						}
					)))
				});
				break;
			default:
				// The first option is the empty choice, which a required list does not accept.
				var empty = RenderTemplate("form_choice_option", new RenderTokens {
					["value"] = string.Empty,
					["selected"] = chosen.Contains(string.Empty) ? " selected" : string.Empty,
					["text"] = Render(choice.Placeholder ?? string.Empty)
				});
				control = RenderTemplate("form_choice_dropdown", new RenderTokens(GetControlTokens(anchor, choice, attributes)) {
					["options"] = empty + Merge(choice.Options.Select(option => RenderTemplate(
						"form_choice_option",
						new RenderTokens {
							["value"] = Encode(option.Value, true, false, false),
							["selected"] = option.Value.Length > 0 && chosen.Contains(option.Value) ? " selected" : string.Empty,
							["text"] = Render(option.Text)
						}
					)))
				});
				break;
		}
		return RenderFormField(anchor, choice, control, choice.Kind == FormChoiceKind.DropDown);
	}

	/// <summary>Renders a single check box, whose label stands beside the box.</summary>
	/// <param name="checkBox">The check box.</param>
	protected override string Render(CheckBoxView checkBox) {
		if (IsFormView())
			return RenderFormValue(checkBox, Render(checkBox.DisplayText));
		var anchor = GetFormAnchor();
		var control = RenderTemplate(
			"form_check_box",
			new RenderTokens(GetControlTokens(anchor, checkBox, GetCommonAttributes(anchor, checkBox))) {
				["checked"] = checkBox.Checked ? " checked" : string.Empty,
				["text"] = Render(checkBox.Label),
				["required_mark"] = checkBox.Required ? RenderTemplate("form_required_mark") : string.Empty
			}
		);
		return RenderFormField(anchor, checkBox, control, null);
	}

	/// <summary>Renders a file field, which offers the accepted types in the file chooser, or a signature's box.</summary>
	/// <param name="file">The file field.</param>
	protected override string Render(FileView file) {
		if (file.Kind == FormFileKind.Signature)
			return RenderSignature(file);
		if (IsFormView()) {
			var text = Render(file.FileName.IsNullOrWhiteSpace() ? "Attached file" : file.FileName);
			return RenderFormValue(
				file,
				file.Value.IsNullOrEmpty() ? null :
				file.FileUrl.IsNullOrWhiteSpace() || !Tools.Url.IsNavigable(file.FileUrl) ? text :
				RenderTemplate("form_value_file", new RenderTokens { ["url"] = Encode(file.FileUrl, true, false, false), ["text"] = text })
			);
		}
		var anchor = GetFormAnchor();
		var attributes = GetCommonAttributes(anchor, file);
		AppendAttribute(attributes, "accept", file.Accept);
		if (file.Kind == FormFileKind.Photo)
			attributes.Append(" capture=\"environment\"");
		return RenderFormField(anchor, file, RenderTemplate("form_file", GetControlTokens(anchor, file, attributes)), true);
	}

	/// <summary>
	/// Renders a signature: a box to draw in as with a pen, with Redo, Finish, which signs it, and Type instead, each named after the field for
	/// screen readers, and the line that shows when it was signed. The signature script, which the page loads
	/// only when it holds a signature, brings it to life, and the forms script posts it as it posts any attachment. A form drawn as answers
	/// shows the stored drawing, when the host gives its address, and when it was signed.
	/// </summary>
	/// <param name="signature">The signature field.</param>
	protected virtual string RenderSignature(FileView signature) {
		if (IsFormView()) {
			var text = Render(SignatureBoxChecker.DescribeSigned(signature.SignedUtc, signature.SignedZone));
			return RenderFormValue(
				signature,
				signature.Value.IsNullOrEmpty() ? null :
				signature.FileUrl.IsNullOrWhiteSpace() || !Tools.Url.IsNavigable(signature.FileUrl) ? text :
				RenderTemplate("form_value_signature", new RenderTokens {
					["url"] = Encode(signature.FileUrl, true, false, false),
					["alt"] = Encode(signature.Label ?? signature.Name, true, false, false),
					["text"] = text
				})
			);
		}
		var anchor = GetFormAnchor();
		var attributes = GetCommonAttributes(anchor, signature).Replace(" required", " aria-required=\"true\"");
		var tokens = GetControlTokens(anchor, signature, attributes);
		tokens["placeholder"] = Render(signature.Placeholder.IsNullOrWhiteSpace() ? "Sign here" : signature.Placeholder);
		tokens["runtime"] = SignatureRuntimeMarker;
		return RenderFormField(anchor, signature, RenderTemplate("form_signature", tokens), false);
	}

	/// <summary>Renders the frame of a field to fill in: its label, its control, its help and the slot of its message.</summary>
	/// <param name="anchor">The identifier of the form.</param>
	/// <param name="field">The field.</param>
	/// <param name="control">The rendered control.</param>
	/// <param name="labelFor">True for a label of the control, false for the label of a group, and null for none.</param>
	protected virtual string RenderFormField(string anchor, FieldView field, string control, bool? labelFor) {
		var controlId = GetControlId(anchor, field);
		var labelTokens = new RenderTokens {
			["control_id"] = controlId,
			["text"] = Render(field.Label),
			["required_mark"] = field.Required ? RenderTemplate("form_required_mark") : string.Empty
		};
		return RenderTemplate(
			"form_field",
			new RenderTokens {
				["name"] = Encode(field.Name, true, false, false),
				["kind"] = GetFieldKind(field),
				["spec"] = Encode(GetFieldSpecification(field).ToJsonString(), true, false, false),
				["control_id"] = controlId,
				["label"] = labelFor switch {
					true => RenderTemplate("form_label", labelTokens),
					false => RenderTemplate("form_group_label", labelTokens),
					_ => string.Empty
				},
				["control"] = control,
				["help"] = field.Help.IsNullOrWhiteSpace()
					? string.Empty
					: RenderTemplate("form_help", new RenderTokens { ["control_id"] = controlId, ["text"] = Render(field.Help) }),
				["message_class"] = field.Error.IsNullOrEmpty() ? string.Empty : " d-block",
				["message"] = Render(field.Error ?? string.Empty)
			}
		);
	}

	/// <summary>Renders a field of a form drawn as answers: its label and its value, or a note that it was not answered.</summary>
	/// <param name="field">The field.</param>
	/// <param name="value">The rendered value, or null for none.</param>
	protected virtual string RenderFormValue(FieldView field, string value)
		=> RenderTemplate(
			"form_value",
			new RenderTokens {
				["name"] = Encode(field.Name, true, false, false),
				["label"] = Render(field.Label),
				["value"] = value.IsNullOrEmpty() ? RenderTemplate("form_value_empty") : value
			}
		);

	/// <summary>
	/// Returns what the forms script knows of a field: its kind, whether it is required, its messages, its rules and the values of its
	/// options. The script checks a value with it exactly as the server's validator does.
	/// </summary>
	/// <param name="field">The field.</param>
	protected virtual JsonObject GetFieldSpecification(FieldView field) {
		var specification = new JsonObject {
			["name"] = field.Name,
			["label"] = field.Label,
			["kind"] = GetFieldKind(field),
			["required"] = field.Required
		};
		// The forms script posts a signature as it posts any attachment: the drawing as the field's file, the moment in its hidden value.
		if (field is FileView { Kind: FormFileKind.Signature }) {
			specification["kind"] = "attachment";
			specification["signature"] = true;
		}
		// A phone number is checked against the server's own expression, so the two sides cannot accept different numbers.
		if (field is InputView { Kind: FormInputKind.Phone })
			specification["pattern"] = PhoneBox.Pattern;
		if (field.RequiredMessage != null)
			specification["requiredMessage"] = field.RequiredMessage;
		if (field.InvalidMessage != null)
			specification["invalidMessage"] = field.InvalidMessage;
		if (field.Rules.Length > 0)
			specification["rules"] = new JsonArray(field.Rules.Select(rule => {
				var item = new JsonObject { ["type"] = rule.Type, ["message"] = rule.Message };
				foreach (var (name, value) in new[] { ("min", rule.Min), ("max", rule.Max), ("pattern", rule.Pattern), ("field", rule.Field),
					("accept", rule.Accept), ("name", rule.Name) })
					if (value != null)
						item[name] = value;
				if (rule.MaxBytes != null)
					item["maxBytes"] = rule.MaxBytes.Value;
				return (JsonNode)item;
			}).ToArray());
		if (field is ChoiceView choice)
			specification["options"] = new JsonArray(choice.Options.Select(option => (JsonNode)option.Value).ToArray());
		return specification;
	}

	/// <summary>Returns the kind of a field as the forms script and the stylesheet name it.</summary>
	/// <param name="field">The field.</param>
	protected static string GetFieldKind(FieldView field)
		=> field switch {
			InputView input => input.Kind == FormInputKind.DateTime ? "dateTime" : input.Kind.ToString().ToLowerInvariant(),
			ChoiceView choice => choice.Kind == FormChoiceKind.DropDown ? "dropDown" : choice.Kind.ToString().ToLowerInvariant(),
			CheckBoxView => "checkBox",
			FileView file => file.Kind.ToString().ToLowerInvariant(),
			_ => "field"
		};

	/// <summary>Returns the identifier of a field's control, which is unique in the page because it starts with the form's own.</summary>
	/// <param name="anchor">The identifier of the form.</param>
	/// <param name="field">The field.</param>
	protected static string GetControlId(string anchor, FieldView field) {
		// An identifier keeps the letters and digits of the field's name, so that a fragment and a selector can name it.
		var name = new StringBuilder(field.Name.Length);
		foreach (var character in field.Name)
			name.Append(char.IsAsciiLetterOrDigit(character) || character is '-' or '_' ? character : '-');
		return HtmlEncodeText(anchor + "-" + name);
	}

	private RenderTokens GetControlTokens(string anchor, FieldView field, StringBuilder attributes)
		=> new() {
			["control_id"] = GetControlId(anchor, field),
			["name"] = Encode(field.Name, true, false, false),
			["value"] = Encode(field.Value ?? string.Empty, true, false, false),
			["invalid_class"] = field.Error.IsNullOrEmpty() ? string.Empty : " is-invalid",
			["attributes"] = attributes.ToString()
		};

	// The attributes every control shares: whether it is required, what describes it and whether it was drawn with a message.
	private static StringBuilder GetCommonAttributes(string anchor, FieldView field) {
		var controlId = GetControlId(anchor, field);
		var attributes = new StringBuilder();
		if (field.Required)
			attributes.Append(" required");
		var describedBy = (field.Help.IsNullOrWhiteSpace() ? string.Empty : controlId + "-help ") + controlId + "-message";
		attributes.Append(" aria-describedby=\"").Append(describedBy).Append('"');
		if (!field.Error.IsNullOrEmpty())
			attributes.Append(" aria-invalid=\"true\"");
		return attributes;
	}

	private static void AppendAttribute(StringBuilder attributes, string name, string value) {
		if (value != null)
			attributes.Append(' ').Append(name).Append("=\"").Append(HtmlEncodeText(value)).Append('"');
	}

	private static int ToInteger(string value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;

	// A field is drawn as an answer when the form it is in is drawn as answers.
	private bool IsFormView() => RenderingContext.RenderingStack.OfType<FormView>().LastOrDefault()?.Mode == FormMode.View;

	// The identifier of the form being rendered, which the identifiers of its controls start with.
	private string GetFormAnchor() => RenderingContext.RenderingStack.OfType<FormView>().LastOrDefault() is { } form ? RenderingContext.GetAnchor(form) : "form";

	// Every node of a form, in the order it is drawn, so that the form can list its fields before rendering them.
	private static IEnumerable<Node> VisualTraversalOf(Node node) {
		yield return node;
		var children = node switch {
			Container container => container.Children,
			_ => Array.Empty<Block>()
		};
		foreach (var descendant in children.SelectMany(VisualTraversalOf))
			yield return descendant;
	}

	#endregion
}

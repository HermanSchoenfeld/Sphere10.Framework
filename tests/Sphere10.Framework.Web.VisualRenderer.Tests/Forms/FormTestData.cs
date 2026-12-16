// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// The forms the renderer's tests draw. The gallery holds every kind of control, columns with and without widths, shared and own rules,
/// a list written into the page and one the page fetches when the country changes.
/// </summary>
internal static class FormTestData {

	/// <summary>The address the gallery posts to in the tests.</summary>
	public const string Action = "https://forms.example.test/api/forms/v1/gallery/submissions";

	/// <summary>The gallery form, in JSON.</summary>
	public const string GalleryJson = """
		{
		  "name": "gallery", "version": "1", "title": "Gallery", "description": "Every control a form can hold.",
		  "dataSources": [
		    { "name": "Budgets", "options": [ { "value": "under-10k", "text": "Under $10,000" }, { "value": "over-10k", "text": "$10,000 and over" } ] },
		    { "name": "Countries", "options": [ { "value": "AU", "text": "Australia" }, { "value": "NZ", "text": "New Zealand" } ] },
		    { "name": "States", "provider": "url", "source": "/api/forms/v1/gallery/sources/States?country={Country}",
		      "valueField": "code", "textField": "name", "resolve": "load" }
		  ],
		  "validationRules": [
		    { "name": "PersonName", "rules": [
		      { "type": "length", "min": 2, "max": 80 },
		      { "type": "pattern", "value": "[A-Za-z '\\-]+", "message": "{Label} may contain letters, spaces, hyphens and apostrophes only" } ] }
		  ],
		  "sections": [
		    { "type": "section", "id": "About", "title": "About you", "description": "Tell us who you are.", "fields": [
		      { "type": "columns", "fields": [
		        { "type": "textBox", "id": "FirstName", "label": "First name", "required": true, "validation": "PersonName" },
		        { "type": "textBox", "id": "LastName", "label": "Last name", "required": true, "validation": "PersonName" } ] },
		      { "type": "columns", "fields": [
		        { "type": "emailBox", "id": "Email", "label": "Email", "required": true },
		        { "type": "emailBox", "id": "ConfirmEmail", "label": "Confirm email", "required": true,
		          "rules": [ { "type": "equalTo", "field": "Email", "message": "The two email addresses differ" } ] } ] },
		      { "type": "columns", "fields": [
		        { "type": "phoneBox", "id": "Phone", "label": "Phone number" },
		        { "type": "urlBox", "id": "Website", "label": "Website", "placeholder": "https://" } ] },
		      { "type": "columns", "fields": [
		        { "type": "column", "width": 2, "fields": [
		          { "type": "dropDownList", "id": "Country", "label": "Country", "dataSource": "Countries", "required": true, "placeholder": "Choose a country" } ] },
		        { "type": "column", "width": 1, "fields": [
		          { "type": "dropDownList", "id": "State", "label": "State", "dataSource": "States" },
		          { "type": "textBox", "id": "Postcode", "label": "Postcode",
		            "rules": [ { "type": "pattern", "value": "\\d{4}", "message": "Enter a four digit postcode" } ] } ] } ] }
		    ] },
		    { "type": "section", "id": "Project", "title": "Your project", "fields": [
		      { "type": "label", "id": "ProjectIntro", "text": "A few questions about the work." },
		      { "type": "radioList", "id": "Budget", "label": "Estimated budget", "dataSource": "Budgets", "required": true },
		      { "type": "checkList", "id": "Interests", "label": "Interested in",
		        "options": [ { "value": "web", "text": "Websites" }, { "value": "apps", "text": "Applications" }, { "value": "games", "text": "Games" } ],
		        "rules": [ { "type": "count", "min": 1, "max": 2 } ] },
		      { "type": "numberBox", "id": "Seats", "label": "Seats", "rules": [ { "type": "range", "min": "1", "max": "500" } ] },
		      { "type": "columns", "fields": [
		        { "type": "dateBox", "id": "Start", "label": "Start date", "rules": [ { "type": "range", "min": "2026-01-01" } ] },
		        { "type": "timeBox", "id": "CallTime", "label": "Best time to call", "rules": [ { "type": "range", "min": "09:00", "max": "17:00" } ] },
		        { "type": "dateTimeBox", "id": "Meeting", "label": "Meeting" } ] },
		      { "type": "textBox", "id": "Question", "label": "Your question", "multiline": true, "required": true, "help": "At least 20 characters.",
		        "rules": [ { "type": "length", "min": 20, "max": 2000 } ] },
		      { "type": "columns", "fields": [
		        { "type": "attachmentBox", "id": "Brief", "label": "Brief", "accept": ".pdf, .docx", "maxSize": "5MB" },
		        { "type": "photoBox", "id": "Photo", "label": "Photo" },
		        { "type": "videoBox", "id": "Video", "label": "Video" } ] },
		      { "type": "checkBox", "id": "Consent", "label": "I agree to be contacted", "required": true },
		      { "type": "htmlBox", "text": "Read our privacy policy", "url": "https://sphere10.com/privacy" },
		      { "type": "hiddenField", "id": "Source", "value": "{PageUrl}" }
		    ] }
		  ],
		  "submit": { "text": "Send enquiry", "message": "Thank you. We will be in touch.", "keepDraft": true }
		}
		""";

	/// <summary>The values of a gallery that was filled in completely and correctly.</summary>
	public static FormValues CreateGalleryValues()
		=> new() {
			["FirstName"] = "Ada",
			["LastName"] = "Lovelace",
			["Email"] = "ada@example.test",
			["ConfirmEmail"] = "ada@example.test",
			["Phone"] = "+61 7 3000 0000",
			["Website"] = "https://example.test",
			["Country"] = "AU",
			["Postcode"] = "4000",
			["Budget"] = "over-10k",
			["Interests"] = "web\napps",
			["Seats"] = "12",
			["Start"] = "2026-03-01",
			["CallTime"] = "10:30",
			["Meeting"] = "2026-03-02T14:00",
			["Question"] = "We would like a website with <b>forms</b> & \"quotes\".\nAnd a second line.",
			["Consent"] = "1"
		};

	/// <summary>Creates the services a form is bound with.</summary>
	public static ServiceProvider CreateServices() => new ServiceCollection().AddFormServices().BuildServiceProvider();

	/// <summary>Binds a definition and builds its visual block.</summary>
	/// <param name="json">The definition.</param>
	/// <param name="context">The values and the mode, or null for an empty form to fill in.</param>
	/// <param name="options">The page and receiver details, or null for the gallery's action.</param>
	public static async Task<FormBlock> BuildAsync(string json, FormBindContext context = null, FormVisualOptions options = null) {
		using var services = CreateServices();
		var binder = services.GetRequiredService<FormBinder>();
		return await new FormVisualBuilder(binder.Messages)
			.BuildAsync(FormDefinition.ReadJson(json), binder, context, options ?? new FormVisualOptions { Action = Action });
	}

	/// <summary>
	/// Creates, from the visual records alone, a form to fill in and a form drawn as answers. Between them they ask for every form template,
	/// the summary of a failed submission and the captcha among them.
	/// </summary>
	public static FormBlock[] CreateVisualForms() {
		FormRuleData[] required = [new FormRuleData { Type = "length", Min = "2", Message = "Name must be at least 2 characters" }];
		VisualNode[] fields = [
			new FormInputBlock { Name = "Name", Label = "Name", Required = true, RequiredMessage = "Name is required", Help = "Your full name",
				Rules = required, Error = "Name is required" },
			new FormInputBlock { Name = "Notes", Label = "Notes", Kind = FormInputKind.Multiline },
			new FormInputBlock { Name = "Source", Kind = FormInputKind.Hidden, Value = "page" },
			new FormChoiceBlock {
				Name = "Size",
				Label = "Size",
				Placeholder = "Choose",
				Options = [new FormOptionData { Value = "s", Text = "Small" }, new FormOptionData { Value = "l", Text = "Large" }],
				Value = "l"
			},
			new FormChoiceBlock { Name = "Tone", Label = "Tone", Kind = FormChoiceKind.Radio, Options = [new FormOptionData { Value = "a", Text = "A" }] },
			new FormChoiceBlock { Name = "Topics", Label = "Topics", Kind = FormChoiceKind.Check, Options = [new FormOptionData { Value = "x", Text = "X" }] },
			new FormCheckBoxBlock { Name = "Agree", Label = "Agree", Required = true },
			new FormFileBlock { Name = "File", Label = "File", Accept = ".pdf" }
		];
		return [
			new FormBlock {
				Metadata = new Metadata { Anchor = "editable-form" },
				Name = "editable",
				Title = "Editable form",
				Description = "A form in an editable page.",
				Action = Action,
				CaptchaSiteKey = "site-key",
				Errors = ["The form is closed"],
				Children = [new FormSectionBlock { Title = "Section", Description = "About the section", Children = fields }]
			},
			new FormBlock {
				Metadata = new Metadata { Anchor = "editable-answers" },
				Name = "answers",
				Title = "Answers",
				Mode = FormMode.View,
				Children = [
					new FormInputBlock { Name = "Name", Label = "Name", Value = "Ada" },
					new FormInputBlock { Name = "Empty", Label = "Empty" },
					new FormFileBlock { Name = "File", Label = "File", Value = "1d1c2b8e-6b7a-4c41-9d0e-2a2f0b8f5c11", FileName = "brief.pdf",
						FileUrl = "https://example.test/brief.pdf" }
				]
			}
		];
	}

	/// <summary>Places a form on a page of its own.</summary>
	/// <param name="form">The form.</param>
	public static DocumentBlock CreatePage(FormBlock form)
		=> new() { Metadata = new Metadata { SourceId = "form-page", ObjectType = "page", Type = "page" }, Title = "Form", Name = "form", Children = [form] };
}

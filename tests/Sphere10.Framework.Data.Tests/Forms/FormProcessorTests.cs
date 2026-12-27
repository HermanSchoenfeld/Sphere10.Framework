// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data;
using Sphere10.Framework.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using File = System.IO.File;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>
/// <see cref="FormProcessor"/> accepts a submission of a stored form. It binds and validates the values, keeps the uploads,
/// records the submission with its summary, stores it and raises its event. The tests run it against the memory stores and a file
/// store in a folder of their own.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormProcessorTests {

	// The form the tests submit. Its states come from a source the page loads, and its photo is limited in size.
	private const string Enquiry = """
		{ "name": "enquiry", "version": "2", "summary": "{Name} from {Country} ({Missing}, {StartPath} {CurrentYear})",
		  "dataSources": [ { "name": "States", "provider": "url", "source": "https://example.test/states?country={Country}", "resolve": "load" } ],
		  "sections": [ { "fields": [
			{ "type": "textBox", "id": "Name", "label": "Name", "required": true },
			{ "type": "dropDownList", "id": "Country", "label": "Country", "dataSource": "Countries" },
			{ "type": "dropDownList", "id": "State", "label": "State", "dataSource": "States" },
			{ "type": "hiddenField", "id": "Page", "value": "{PageUrl}" },
			{ "type": "textBox", "id": "Internal", "display": "hidden", "value": "preset" },
			{ "type": "photoBox", "id": "Photo", "label": "Photo", "maxSize": "1KB" },
			{ "type": "attachmentBox", "id": "Resume", "label": "Resume" } ] } ] }
		""";

	/// <summary>An accepted submission is stored with the form's own values, its files, its summary and what the host knew.</summary>
	[Test]
	public async Task AnAcceptedSubmissionIsStoredWithItsFilesAndSummary() {
		// Submit the enquiry with a photo, a value and an upload the form does not ask for, and the page it was sent from.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var services = CreateHost(folder);
		var before = DateTime.UtcNow;
		var request = new FormSubmitRequest {
			FormName = "enquiry",
			Values = new FormValues { ["Name"] = "Ada {Country}", ["Country"] = "au", ["State"] = "qld", ["Stray"] = "x" },
			Files = [
				new FormFileUpload { FieldName = "Photo", FileName = "me.png", ContentType = "image/png", Length = 3, Content = new MemoryStream([1, 2, 3]) },
				new FormFileUpload { FieldName = "Stray", FileName = "stray.bin", ContentType = "application/octet-stream", Length = 1, Content = new MemoryStream([9]) }
			],
			Context = new Dictionary<string, string> { ["PageUrl"] = "https://sphere10.com/contact" }
		};
		var result = await services.GetRequiredService<FormProcessor>().SubmitAsync(request);
		var submission = result.Submission;
		var files = services.GetRequiredService<IFileStore<Guid>>();

		// The submission records the form and its version, the time and an identity of its own.
		Assert.That(result.IsAccepted, Is.True);
		Assert.That(result.Messages, Is.Empty);
		Assert.That(submission.ID, Is.Not.EqualTo(Guid.Empty));
		Assert.That(submission.FormName + " " + submission.FormVersion, Is.EqualTo("enquiry 2"));
		Assert.That(submission.SubmittedUtc, Is.InRange(before, DateTime.UtcNow));

		// The values are those of the form's fields, with the defaults filled in and the photo's key in place of a value. The summary
		// quotes them as they are, so braces a visitor typed are not read as a token.
		Assert.That(submission.Files.Select(file => $"{file.Field} {file.FileName} {file.ContentType} {file.Length}"), Is.EqualTo(new[] { "Photo me.png image/png 3" }));
		Assert.That(
			submission.Values,
			Is.EqualTo(new Dictionary<string, string> {
				["Name"] = "Ada {Country}", ["Country"] = "au", ["State"] = "qld", ["Page"] = "https://sphere10.com/contact", ["Internal"] = "preset",
				["Photo"] = submission.Files[0].Key.ToString()
			})
		);
		Assert.That(submission.Summary, Is.EqualTo("Ada {Country} from au ({Missing}, {StartPath} {CurrentYear})"));
		Assert.That(submission.Context, Is.EqualTo(request.Context).And.Not.SameAs(request.Context));

		// The photo is in the file store, the stray upload is not, and the submission store holds the submission.
		Assert.That(files.ReadAllBytes(submission.Files[0].Key), Is.EqualTo(new byte[] { 1, 2, 3 }));
		Assert.That(files.FileKeys.Count(), Is.EqualTo(1));
		Assert.That(await Tools.DataSources.ReadAllAsync(services.GetRequiredService<IFormSubmissionStore>().GetSubmissions("enquiry")),
			Is.EqualTo(new[] { submission }));
	}

	/// <summary>A submission that fails validation comes back with its messages, and nothing of it is stored or announced.</summary>
	[Test]
	public async Task ARejectedSubmissionStoresNothing() {
		// Submit without the required name, but with a sound photo.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var services = CreateHost(folder);
		var processor = services.GetRequiredService<FormProcessor>();
		var announced = 0;
		processor.Submitted += _ => announced++;
		var request = new FormSubmitRequest {
			FormName = "enquiry",
			Files = [new FormFileUpload { FieldName = "Photo", FileName = "me.png", ContentType = "image/png", Length = 3, Content = new MemoryStream([1, 2, 3]) }]
		};
		var result = await processor.SubmitAsync(request);

		// The message names the field, and neither store holds anything.
		Assert.That(result.IsAccepted, Is.False);
		Assert.That(result.Submission, Is.Null);
		Assert.That(result.Messages, Is.EqualTo(new[] { new FormFieldMessage("Name", "Name is required") }));
		Assert.That(await Tools.DataSources.ReadAllAsync(services.GetRequiredService<IFormSubmissionStore>().GetSubmissions("enquiry")), Is.Empty);
		Assert.That(services.GetRequiredService<IFileStore<Guid>>().FileKeys, Is.Empty);
		Assert.That(announced, Is.Zero);
	}

	/// <summary>A choice is checked against the rows of a source the page loads, which the processor fetches with the submitted values.</summary>
	[TestCase("qld", true)]
	[TestCase("nsw", false)]
	public async Task AChoiceIsCheckedAgainstASourceThePageLoads(string state, bool accepted) {
		// Submit a state for a country whose only state is Queensland.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var states = new RecordingFormDataSourceProvider(new Option("qld", "Queensland"));
		using var services = CreateHost(folder, states);
		var request = new FormSubmitRequest { FormName = "enquiry", Values = new FormValues { ["Name"] = "Ada", ["Country"] = "au", ["State"] = state } };
		var result = await services.GetRequiredService<FormProcessor>().SubmitAsync(request);

		// The server fetched the states for that country and decided by them.
		Assert.That(states.Values.Single()["Country"], Is.EqualTo("au"));
		Assert.That(result.IsAccepted, Is.EqualTo(accepted));
		Assert.That(result.Messages, accepted ? Is.Empty : Is.EqualTo(new[] { new FormFieldMessage("State", "Choose one of the options") }));
	}

	/// <summary>An upload that breaks its field's limits rejects the submission.</summary>
	[Test]
	public async Task AnUploadThatBreaksItsLimitsIsRejected() {
		// Submit a photo larger than the form allows.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var services = CreateHost(folder);
		var request = new FormSubmitRequest {
			FormName = "enquiry",
			Values = new FormValues { ["Name"] = "Ada" },
			Files = [
				new FormFileUpload { FieldName = "Photo", FileName = "me.png", ContentType = "image/png", Length = 1025, Content = new MemoryStream(new byte[1025]) }
			]
		};
		var result = await services.GetRequiredService<FormProcessor>().SubmitAsync(request);

		// The message reads the limit as a size, and the file is not kept.
		Assert.That(result.Messages, Is.EqualTo(new[] { new FormFieldMessage("Photo", "Photo must be an image no larger than 1 KB") }));
		Assert.That(services.GetRequiredService<IFileStore<Guid>>().FileKeys, Is.Empty);
	}

	/// <summary>A value a visitor posts for a file field is not taken for a file, so nobody attaches a file they only know the key of.</summary>
	[Test]
	public async Task AKeyAVisitorPostsForAFileFieldIsNotTaken() {
		// Keep a file in the store and submit its key as the photo's value, without an upload.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var services = CreateHost(folder);
		var key = services.GetRequiredService<IFileStore<Guid>>().NewFile();
		var request = new FormSubmitRequest { FormName = "enquiry", Values = new FormValues { ["Name"] = "Ada", ["Photo"] = key.ToString() } };
		var result = await services.GetRequiredService<FormProcessor>().SubmitAsync(request);

		// The submission is accepted without a photo.
		Assert.That(result.IsAccepted, Is.True);
		Assert.That(result.Submission.Values.ContainsKey("Photo"), Is.False);
		Assert.That(result.Submission.Files, Is.Empty);
	}

	/// <summary>The subclass hook runs first and the event after it, both once the store holds the submission.</summary>
	[Test]
	public async Task SubmittedIsAnnouncedAfterTheSubmissionIsStored() {
		// A processor that records its hook, and a subscriber that records the event and looks into the store.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var services = CreateHost(folder);
		var processor = CreateRecordingProcessor(services);
		var submissions = services.GetRequiredService<IFormSubmissionStore>();
		processor.Submitted += submission => processor.Calls.Add($"event stored={submissions.Contains(submission.ID)}");
		var result = await processor.SubmitAsync(new FormSubmitRequest { FormName = "enquiry", Values = new FormValues { ["Name"] = "Ada" } });

		// Both ran once, in that order, for the stored submission.
		Assert.That(result.IsAccepted, Is.True);
		Assert.That(processor.Calls, Is.EqualTo(new[] { "hook stored=True", "event stored=True" }));
	}

	/// <summary>A product's processor adds a check of its own to the messages of the base.</summary>
	[Test]
	public async Task ADerivedProcessorAddsItsOwnCheck() {
		// The recording processor refuses one name and keeps the base's messages for everything else.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var services = CreateHost(folder);
		var processor = CreateRecordingProcessor(services);
		var refused = await processor.SubmitAsync(new FormSubmitRequest { FormName = "enquiry", Values = new FormValues { ["Name"] = "Spam", ["Country"] = "xx" } });

		// The base's message and the product's both come back, and nothing was announced.
		Assert.That(refused.Messages,
			Is.EqualTo(new[] { new FormFieldMessage("Country", "Choose one of the options"), new FormFieldMessage("Name", "We do not take enquiries from Spam") }));
		Assert.That(processor.Calls, Is.Empty);
	}

	/// <summary>A submission for a form the store does not hold is a fault of the caller.</summary>
	[Test]
	public async Task AnUnknownFormIsReported() {
		// A host whose store has only the enquiry.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var services = CreateHost(folder);

		// Another name is reported.
		await Assert.ThatAsync(
			async () => await services.GetRequiredService<FormProcessor>().SubmitAsync(new FormSubmitRequest { FormName = "nope" }),
			Throws.InvalidOperationException.With.Message.Contains("There is no form named 'nope'")
		);
	}

	// A host with memory stores that hold the enquiry, a file store in the given folder and the country list.
	private static ServiceProvider CreateHost(string folder, IFormDataSourceProvider urlProvider = null) {
		// The host registers its stores and its sources, and the module adds the rest.
		var definitions = new MemoryFormDefinitionStore();
		definitions.Create(FormMarkup.ReadJson(Enquiry));
		return FormFixtures.CreateServices(collection => {
			collection.AddSingleton<IFormDefinitionStore>(definitions);
			collection.AddSingleton<IFormSubmissionStore, MemoryFormSubmissionStore>();
			collection.AddSingleton<IFileStore<Guid>>(new GuidFileStore(folder));
			collection.AddFormDataSource("Countries", _ => new ListDataSource<Option>([new Option("au", "Australia"), new Option("nz", "New Zealand")]));
			collection.AddNamedSingleton(DataSource.UrlProvider, _ => urlProvider ?? new RecordingFormDataSourceProvider());
			collection.AddFormProcessor();
		});
	}

	// A processor of the host's services that records what it is told.
	private static RecordingProcessor CreateRecordingProcessor(IServiceProvider services)
		=> new(
			services.GetRequiredService<FormBinder>(),
			services.GetRequiredService<FormValidator>(),
			services.GetRequiredService<IFormDefinitionStore>(),
			services.GetRequiredService<IFormSubmissionStore>(),
			services.GetRequiredService<IFileStore<Guid>>()
		);

	#region Inner Types

	/// <summary>A product's processor, which refuses one name and records when its hook runs.</summary>
	private sealed class RecordingProcessor : FormProcessor {
		private readonly IFormSubmissionStore _submissions;

		/// <summary>Creates the processor over the host's services.</summary>
		/// <param name="binder">Binds the submitted values.</param>
		/// <param name="validator">Checks the bound values.</param>
		/// <param name="definitions">Where the definitions are found.</param>
		/// <param name="submissions">Where submissions are stored.</param>
		/// <param name="files">Where uploads are kept.</param>
		public RecordingProcessor(FormBinder binder, FormValidator validator, IFormDefinitionStore definitions, IFormSubmissionStore submissions, IFileStore<Guid> files)
			: base(binder, validator, definitions, submissions, files)
			=> _submissions = submissions;

		/// <summary>What the processor and its subscribers were told, in order.</summary>
		public List<string> Calls { get; } = new();

		/// <summary>Adds the product's own check to the messages of the base.</summary>
		/// <param name="form">The bound form.</param>
		/// <param name="request">The submission as it arrived.</param>
		protected override FormFieldMessage[] Validate(Form form, FormSubmitRequest request)
			=> form.Field("Name").Value == "Spam"
				? base.Validate(form, request).Append(new FormFieldMessage("Name", "We do not take enquiries from Spam")).ToArray()
				: base.Validate(form, request);

		/// <summary>Records that the hook ran and whether the store already held the submission.</summary>
		/// <param name="submission">The stored submission.</param>
		protected override void OnSubmitted(FormSubmission submission) => Calls.Add($"hook stored={_submissions.Contains(submission.ID)}");
	}

	#endregion
}

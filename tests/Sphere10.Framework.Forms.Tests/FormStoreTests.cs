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
using NUnit.Framework;
using Sphere10.Framework.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using File = System.IO.File;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>
/// The stores of definitions and submissions that ship with the forms module. The memory and the folder implementations answer
/// the same contract, and the folder ones are also checked for what they leave on disk.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormStoreTests {

	/// <summary>A definition store keeps, changes, lists and deletes forms by name.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public async Task ADefinitionStoreKeepsItsFormsByName(bool onDisk) {
		// A store with two forms.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using IFormDefinitionStore store = onDisk ? new FileFormDefinitionStore(folder) : new MemoryFormDefinitionStore();
		var membership = FormFixtures.Read("Membership.xml");
		var enquiry = FormFixtures.Read("ServicesEnquiry.json");
		store.Create(membership);
		store.Create(enquiry);

		// Each is found by its name with everything it had, and another name is not found.
		Assert.That(store.TryGet("membership", out var found), Is.True);
		Assert.That(FormMarkup.WriteJson(found), Is.EqualTo(FormMarkup.WriteJson(membership)));
		Assert.That(store.Contains("services-enquiry"), Is.True);
		Assert.That(store.TryGet("unknown", out var missing), Is.False);
		Assert.That(missing, Is.Null);
		Assert.That((await Tools.DataSources.ReadAllAsync(store.GetDefinitions())).Select(definition => definition.Name),
			Is.EquivalentTo(new[] { "membership", "services-enquiry" }));

		// A changed form replaces the stored one.
		store.Update(membership with { Title = "Join us" });
		Assert.That(store.TryGet("membership", out var changed), Is.True);
		Assert.That(changed.Title, Is.EqualTo("Join us"));

		// A deleted form is gone, and clearing removes the rest.
		store.Delete("membership");
		Assert.That(store.Contains("membership"), Is.False);
		Assert.That(store.Contains("services-enquiry"), Is.True);
		store.Clear();
		Assert.That(await Tools.DataSources.ReadAllAsync(store.GetDefinitions()), Is.Empty);
	}

	/// <summary>A submission store keeps submissions by identity and lists those of one form in the order they were made.</summary>
	[TestCase(false)]
	[TestCase(true)]
	public async Task ASubmissionStoreKeepsSubmissionsByIdentity(bool onDisk) {
		// Three submissions over two forms, stored out of order.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using IFormSubmissionStore store = onDisk ? new FileFormSubmissionStore(folder) : new MemoryFormSubmissionStore();
		var later = CreateSubmission("enquiry", 2);
		var earlier = CreateSubmission("enquiry", 1);
		var other = CreateSubmission("membership", 3);
		store.Create(later);
		store.Create(earlier);
		store.Create(other);

		// One is found by its identity with everything it had.
		Assert.That(store.TryGet(earlier.ID, out var found), Is.True);
		Assert.That(Tools.Json.WriteToString(found), Is.EqualTo(Tools.Json.WriteToString(earlier)));
		Assert.That(found.Values, Is.TypeOf<FormValues>());
		Assert.That(found.SubmittedUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
		Assert.That(store.TryGet(Guid.NewGuid(), out _), Is.False);

		// A form's submissions are listed oldest first, without those of other forms.
		Assert.That((await Tools.DataSources.ReadAllAsync(store.GetSubmissions("enquiry"))).Select(submission => submission.ID),
			Is.EqualTo(new[] { earlier.ID, later.ID }));
		Assert.That(await Tools.DataSources.ReadAllAsync(store.GetSubmissions("unknown")), Is.Empty);

		// A changed submission replaces the stored one, a deleted one is gone and clearing removes the rest.
		earlier.Summary = "Changed";
		store.Update(earlier);
		Assert.That(store.TryGet(earlier.ID, out var changed), Is.True);
		Assert.That(changed.Summary, Is.EqualTo("Changed"));
		store.Delete(earlier.ID);
		Assert.That(store.Contains(earlier.ID), Is.False);
		Assert.That(store.Contains(later.ID), Is.True);
		store.Clear();
		Assert.That(store.Contains(other.ID), Is.False);
	}

	/// <summary>A folder of definitions is what an author edits, so the store reads either syntax and names a form by its file.</summary>
	[Test]
	public async Task ADefinitionFolderHoldsWhatAnAuthorPutsThere() {
		// A folder an author filled with a JSON form, an XML form under another name than its text gives, and a note.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		File.WriteAllText(Path.Combine(folder, "membership.json"), FormFixtures.ReadText("Membership.json"));
		File.WriteAllText(Path.Combine(folder, "contact.xml"), FormFixtures.ReadText("ServicesEnquiry.xml"));
		File.WriteAllText(Path.Combine(folder, "notes.txt"), "Not a form");
		using var store = new FileFormDefinitionStore(folder);

		// Both forms are listed by their file names, in name order.
		Assert.That((await Tools.DataSources.ReadAllAsync(store.GetDefinitions())).Select(definition => $"{definition.Name}: {definition.Title}"),
			Is.EqualTo(new[] { "contact: Services Enquiry", "membership: " }));
		Assert.That(store.TryGet("contact", out var contact), Is.True);
		Assert.That(contact.Name, Is.EqualTo("contact"));

		// A change is written back in the syntax the file has, and a new form is written as XML.
		store.Update(contact with { Title = "Contact us" });
		store.TryGet("membership", out var membership);
		store.Update(membership with { Title = "Join us" });
		store.Create(new Form { Name = "fresh", Title = "Fresh" });
		Assert.That(File.ReadAllText(Path.Combine(folder, "contact.xml")), Does.StartWith("<Form").And.Contain("Contact us"));
		Assert.That(File.ReadAllText(Path.Combine(folder, "membership.json")), Does.StartWith("{").And.Contain("Join us"));
		Assert.That(File.ReadAllText(Path.Combine(folder, "fresh.xml")), Does.Contain("title=\"Fresh\""));

		// Clearing deletes the forms and leaves the note.
		store.Clear();
		Assert.That(Directory.GetFiles(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "notes.txt" }));
	}

	/// <summary>A folder store refuses what would lose a form, and a name that is no file name.</summary>
	[Test]
	public void ADefinitionFolderRefusesWhatItCannotKeep() {
		// A store with one form.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var store = new FileFormDefinitionStore(folder);
		store.Create(new Form { Name = "one" });

		// A second form of that name, a change or deletion of a form it does not hold, and a name that reaches outside the folder.
		Assert.That(() => store.Create(new Form { Name = "one" }), Throws.InvalidOperationException.With.Message.Contains("'one' already exists"));
		Assert.That(() => store.Update(new Form { Name = "two" }), Throws.InvalidOperationException.With.Message.Contains("no form named 'two'"));
		Assert.That(() => store.Delete("two"), Throws.InvalidOperationException.With.Message.Contains("no form named 'two'"));
		Assert.That(() => store.TryGet("../one", out _), Throws.ArgumentException);
		Assert.That(Directory.GetFiles(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "one.xml" }));
	}

	/// <summary>A submission folder holds one JSON file for each submission, and refuses what would lose one.</summary>
	[Test]
	public void ASubmissionFolderHoldsOneFileForEachSubmission() {
		// A store with one submission, beside a file that is not one.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		File.WriteAllText(Path.Combine(folder, "notes.txt"), "Not a submission");
		using var store = new FileFormSubmissionStore(folder);
		var submission = CreateSubmission("enquiry", 1);
		store.Create(submission);

		// The file is named after the identity. A second of that identity, and a change or deletion of one it does not hold, are refused.
		Assert.That(Directory.GetFiles(folder, "*.json").Select(Path.GetFileName), Is.EqualTo(new[] { submission.ID.ToString("N") + ".json" }));
		Assert.That(() => store.Create(submission), Throws.InvalidOperationException.With.Message.Contains("already exists"));
		Assert.That(() => store.Update(CreateSubmission("enquiry", 2)), Throws.InvalidOperationException.With.Message.Contains("There is no submission"));
		Assert.That(() => store.Delete(Guid.NewGuid()), Throws.InvalidOperationException.With.Message.Contains("There is no submission"));

		// Clearing deletes the submissions and leaves the other file.
		store.Clear();
		Assert.That(Directory.GetFiles(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "notes.txt" }));
	}

	/// <summary>A folder store announces each change before and after it makes it.</summary>
	[Test]
	public void AFolderStoreAnnouncesItsChanges() {
		// A store whose events are written down as they are raised.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		using var store = new FileFormDefinitionStore(folder);
		var raised = new List<string>();
		store.Adding += definition => raised.Add($"adding {definition.Name} {store.Contains(definition.Name)}");
		store.Added += definition => raised.Add($"added {definition.Name} {store.Contains(definition.Name)}");
		store.Updating += definition => raised.Add($"updating {definition.Name}");
		store.Updated += definition => raised.Add($"updated {definition.Name}");
		store.Deleting += name => raised.Add($"deleting {name} {store.Contains(name)}");
		store.Deleted += name => raised.Add($"deleted {name} {store.Contains(name)}");
		store.Clearing += () => raised.Add("clearing");
		store.Cleared += () => raised.Add("cleared");

		// Make one change of each kind.
		var form = new Form { Name = "one" };
		store.Create(form);
		store.Update(form);
		store.Delete("one");
		store.Clear();

		// Each was announced on both sides of the change.
		Assert.That(
			raised,
			Is.EqualTo(new[] { "adding one False", "added one True", "updating one", "updated one", "deleting one True", "deleted one False", "clearing", "cleared" })
		);
	}

	// A submission of a form, made the given number of minutes into a fixed day.
	private static FormSubmission CreateSubmission(string formName, int minute)
		=> new() {
			ID = Guid.NewGuid(),
			FormName = formName,
			FormVersion = "1",
			SubmittedUtc = new DateTime(2026, 12, 13, 9, minute, 0, DateTimeKind.Utc),
			Values = new FormValues { ["Name"] = "Ada", ["Interests"] = FormValues.JoinList(["web", "apps"]) },
			Files = [new FormSubmissionFile { Field = "Photo", Key = Guid.NewGuid(), FileName = "me.png", ContentType = "image/png", Length = 3 }],
			Context = new Dictionary<string, string> { ["PageUrl"] = "https://sphere10.com/contact" },
			Summary = "Ada"
		};
}

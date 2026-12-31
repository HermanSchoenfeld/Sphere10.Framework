// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>Checks the entity dialog's Copy button, its read-only layout and the spaced member labels its editor shows.</summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class VisualEntityEditorDialogTests {

	/// <summary>A read-only session offers OK and Copy, with Copy in Delete's place and a title in spaced words.</summary>
	[Test]
	public void ReadOnlySessionShowsOkAndCopyInDeletesPlace() {
		// The dialog is shown off-screen so that its buttons report their real visibility.
		var entity = new SampleRecord { MaxDaysUnverified = 3, SampledAtUtc = new DateTime(2026, 12, 8, 1, 2, 3, DateTimeKind.Utc) };
		using var dialog = new VisualEntityEditorDialog { StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), ShowInTaskbar = false };
		dialog.SetEntityEditor(null, new VisualEntityEditorAdapter<object>(new VisualEntityEditor()), DataSourceCapabilities.CanRead, entity, false);
		dialog.Show();
		try {
			// Save and Delete have nothing to do, and Copy holds the entity under the dialog's title.
			var copy = (ObjectTextCopyButton)dialog.Controls.Find("_copyButton", true).Single();
			Assert.That(dialog.Text, Is.EqualTo("View Sample Record"));
			Assert.That(dialog.Controls.Find("_saveButton", true).Single().Visible, Is.False);
			Assert.That(dialog.Controls.Find("_deleteButton", true).Single().Visible, Is.False);
			var ok = dialog.Controls.Find("_cancelButton", true).Single();
			Assert.That(ok.Text, Is.EqualTo("OK"));
			Assert.That(ok.Left, Is.GreaterThan(dialog.Controls.Find("_saveButton", true).Single().Right), "OK keeps the right-hand corner rather than taking Save's place.");
			Assert.That(copy.Visible, Is.True);
			Assert.That(copy.Location, Is.EqualTo(dialog.Controls.Find("_deleteButton", true).Single().Location));
			Assert.That(copy.Source, Is.SameAs(entity));
			Assert.That(copy.CreateText(ObjectTextFormat.Markdown), Does.StartWith("# View Sample Record").And.Contain("| Max Days Unverified | 3 |"));
		} finally {
			dialog.Close();
		}
	}

	/// <summary>An editable session keeps Delete and places Copy beside it, and a new entity has nothing to copy.</summary>
	[TestCase(false, true)]
	[TestCase(true, false)]
	public void EditableSessionPlacesCopyBesideDelete(bool isNew, bool copyVisible) {
		// Copy follows Delete in an edit, and is absent while creating.
		using var dialog = new VisualEntityEditorDialog { StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), ShowInTaskbar = false };
		dialog.SetEntityEditor(null, new VisualEntityEditorAdapter<object>(new VisualEntityEditor()), DataSourceCapabilities.Default, new SampleRecord(), isNew);
		dialog.Show();
		try {
			// Copy sits to the right of Delete.
			var copy = dialog.Controls.Find("_copyButton", true).Single();
			var delete = dialog.Controls.Find("_deleteButton", true).Single();
			Assert.That(copy.Visible, Is.EqualTo(copyVisible));
			if (copyVisible)
				Assert.That(copy.Left, Is.GreaterThan(delete.Right));
		} finally {
			dialog.Close();
		}
	}

	/// <summary>A dialog whose owner turned Copy off shows no Copy button, whether it edits or only shows the entity.</summary>
	[TestCase(DataSourceCapabilities.Default)]
	[TestCase(DataSourceCapabilities.CanRead)]
	public void CopyTurnedOffHidesCopy(DataSourceCapabilities capabilities) {
		// The dialog is shown off-screen so that its buttons report their real visibility.
		using var dialog = new VisualEntityEditorDialog { AllowCopy = false, StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), ShowInTaskbar = false };
		dialog.SetEntityEditor(null, new VisualEntityEditorAdapter<object>(new VisualEntityEditor()), capabilities, new SampleRecord(), false);
		dialog.Show();
		try {
			Assert.That(dialog.Controls.Find("_copyButton", true).Single().Visible, Is.False);
		} finally {
			dialog.Close();
		}
	}

	/// <summary>A member reads as spaced Title Case words unless it declares a display name.</summary>
	[Test]
	public void EditorLabelsAreTitleCaseWordsUnlessDeclared() {
		// The labels are read from the hosted property grid's rows.
		using var editor = new VisualEntityEditor();
		editor.SetEntity(DataSourceCapabilities.CanRead, new SampleRecord(), false);
		editor.CreateControl();
		var grid = editor.Controls.OfType<PropertyGrid>().Single();
		grid.CreateControl();
		var root = grid.SelectedGridItem;
		while (root.Parent != null)
			root = root.Parent;
		var labels = root.GridItems.Cast<GridItem>().ToDictionary(item => item.PropertyDescriptor.Name, item => item.Label);
		Assert.That(labels["MaxDaysUnverified"], Is.EqualTo("Max Days Unverified"));
		Assert.That(labels["SampledAtUtc"], Is.EqualTo("Sampled At (UTC)"));
	}

	/// <summary>A read-only view writes no value in bold and summarizes a nested object by its members, where editing names its type.</summary>
	[TestCase(true, "Max Days Unverified: 3, Sampled At (UTC): 2026-12-08T01:02:03.0000000Z")]
	[TestCase(false, "SampleRecord")]
	public void ReadOnlyViewsSummarizeNestedObjectsAndBoldNothing(bool readOnly, string summary) {
		// The nested row's caption and the bold state come from the hosted property grid's rows.
		using var editor = new VisualEntityEditor();
		var holder = new Holder { Record = new SampleRecord { MaxDaysUnverified = 3, SampledAtUtc = new DateTime(2026, 12, 8, 1, 2, 3, DateTimeKind.Utc) } };
		editor.SetEntity(readOnly ? DataSourceCapabilities.CanRead : DataSourceCapabilities.Default, holder, false);
		editor.CreateControl();
		var grid = editor.Controls.OfType<PropertyGrid>().Single();
		grid.CreateControl();
		var root = grid.SelectedGridItem;
		while (root.Parent != null)
			root = root.Parent;
		var record = root.GridItems.Cast<GridItem>().Single(item => item.PropertyDescriptor.Name == nameof(Holder.Record));
		Assert.That(record.PropertyDescriptor.Converter.ConvertToString(record.Value), Is.EqualTo(summary));
		Assert.That(record.PropertyDescriptor.ShouldSerializeValue(holder), Is.EqualTo(!readOnly), "Bold marks a value set while editing, and nothing in a read-only view.");
	}

	/// <summary>
	/// The title names the entity by the dialog's own display name, otherwise by the display name its class declares, otherwise by its class name in
	/// spaced words.
	/// </summary>
	[TestCase(null, false, "Sample Record")]
	[TestCase("", false, "Sample Record")]
	[TestCase(null, true, "Allocation")]
	[TestCase("Asset", true, "Asset")]
	[TestCase("Asset", false, "Asset")]
	public void TitleNamesTheEntityByItsDisplayName(string dialogName, bool declared, string expected) {
		// The title is set with the editor, so the dialog need not be shown
		object entity = declared ? new NamedRecord() : new SampleRecord();
		using var dialog = new VisualEntityEditorDialog { EntityDisplayName = dialogName };
		dialog.SetEntityEditor(null, new VisualEntityEditorAdapter<object>(new VisualEntityEditor()), DataSourceCapabilities.Default, entity, false);

		// Copy carries the same title
		Assert.That(dialog.Text, Is.EqualTo($"Edit {expected}"));
		Assert.That(((ObjectTextCopyButton)dialog.Controls.Find("_copyButton", true).Single()).Title, Is.EqualTo($"Edit {expected}"));
	}

	/// <summary>The display name follows each of the three actions the title can name.</summary>
	[TestCase(DataSourceCapabilities.Default, true, "Create Asset")]
	[TestCase(DataSourceCapabilities.Default, false, "Edit Asset")]
	[TestCase(DataSourceCapabilities.CanRead, false, "View Asset")]
	public void TitleKeepsItsActionBeforeTheDisplayName(DataSourceCapabilities capabilities, bool isNew, string expected) {
		using var dialog = new VisualEntityEditorDialog { EntityDisplayName = "Asset" };
		dialog.SetEntityEditor(null, new VisualEntityEditorAdapter<object>(new VisualEntityEditor()), capabilities, new SampleRecord(), isNew);
		Assert.That(dialog.Text, Is.EqualTo(expected));
	}

	/// <summary>A grid has no display name of its own until its owner gives one.</summary>
	[Test]
	public void GridHasNoEntityDisplayNameByDefault() {
		using var grid = new VisualGrid();
		Assert.That(grid.EntityDisplayName, Is.Null);
	}

	#region Inner Types

	/// <summary>A record whose class declares the name it is shown by.</summary>
	[DisplayName("Allocation")]
	public sealed class NamedRecord {
		/// <summary>A value to edit.</summary>
		public int Amount { get; set; }
	}

	/// <summary>A record that holds another.</summary>
	public sealed class Holder {
		/// <summary>The held record.</summary>
		public SampleRecord Record { get; set; }
	}

	/// <summary>A record with multi-word members, one of them with a declared display name.</summary>
	public sealed class SampleRecord {
		/// <summary>A number whose label is spaced.</summary>
		public int MaxDaysUnverified { get; set; }

		/// <summary>A time whose label is declared.</summary>
		[DisplayName("Sampled At (UTC)")]
		public DateTime SampledAtUtc { get; set; }
	}

	#endregion
}

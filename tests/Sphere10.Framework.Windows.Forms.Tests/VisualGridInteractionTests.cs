// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Windows.Forms.SourceGrid;
using GridTextBox = Sphere10.Framework.Windows.Forms.SourceGrid.Cells.Editors.TextBox;
using FormsApplication = System.Windows.Forms.Application;

namespace Sphere10.Framework.Windows.Forms.Tests;

[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class VisualGridInteractionTests {

	[TestCase(false)]
	[TestCase(true)]
	public void EnablingCellEditingAfterBindingAllowsTextEditsAndPersistsChanges(bool InitiallyEmpty) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, LeftClickToDeselect = false };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud, InitialAddress: InitiallyEmpty ? null : "1 Original Street");
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(1, 0));
		Context.StartEdit();
		Assert.That(Context.IsEditing(), Is.False);

		Crud.CellEditMode = VisualGridCellEditMode.ClickCellDirectly;
		await ClickCell(Grid, 1);
		Assert.That(Context.IsEditing(), Is.True, "Enabling editing must update the already displayed cells without requiring another data load.");
		var Editor = (GridTextBox)Context.Cell.Editor;
		Assert.That(Editor.Control.Visible, Is.True);
		Editor.Control.Text = "42 Updated Street";
		var Updated = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
		Crud.EntityUpdated += (_, Entity) => Updated.TrySetResult(Entity);
		Assert.That(Context.EndEdit(false), Is.True);
		Assert.That(await Updated.Task.WaitAsync(TimeSpan.FromSeconds(5)), Is.SameAs(Records[0]));
		Assert.That(Records[0].Address, Is.EqualTo("42 Updated Street"));
		Assert.That(new CellContext(Grid, new Position(1, 0)).Value, Is.EqualTo("42 Updated Street"));
	});

	[TestCase(false, true, true)]
	[TestCase(true, false, true)]
	[TestCase(true, true, false)]
	public void TextEditingRequiresGridColumnAndUpdatePermission(bool AllowEditing, bool CanEditColumn, bool CanUpdate) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = AllowEditing };
		Owner.Controls.Add(Crud);
		await BindRecords(Crud, CanEditColumn);
		if (!CanUpdate)
			Crud.Capabilities = DataSourceCapabilities.CanRead;
		var Grid = FindControl<Grid>(Crud, "_grid");
		await ClickCell(Grid, 1);
		var Context = new CellContext(Grid, new Position(1, 0));
		Context.StartEdit();
		Assert.That(Context.IsEditing(), Is.False);
	});

	[TestCase(false)]
	[TestCase(true)]
	public void RevokingEditingPermissionClosesTheCurrentEditor(bool RevokeCapability) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true };
		Owner.Controls.Add(Crud);
		await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(1, 0));
		await ClickCell(Grid, 1);
		RaiseKeyDown(Grid, Keys.F2);
		Assert.That(Context.IsEditing(), Is.True);
		if (RevokeCapability)
			Crud.Capabilities = DataSourceCapabilities.CanRead;
		else
			Crud.AllowCellEditing = false;
		Assert.That(Context.IsEditing(), Is.False);
		Assert.That(((GridTextBox)Context.Cell.Editor).Control.Visible, Is.False);
		Context.StartEdit();
		Assert.That(Context.IsEditing(), Is.False);
	});


	[TestCase(false, 0)]
	[TestCase(true, 0)]
	[TestCase(false, 100)]
	[TestCase(true, 100)]
	public void DefaultLeftClickSelectsUnselectedRowsAndDeselectsSelectedRows(bool SelectOnMouseUp, int HoldMilliseconds) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, SelectOnMouseUp = SelectOnMouseUp };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Selected = new List<object>();
		var Deselected = new List<object>();
		Crud.EntitySelected += (_, Entity) => Selected.Add(Entity);
		Crud.EntityDeselected += (_, Entity) => Deselected.Add(Entity);
		await ClickCell(Grid, 1, HoldMilliseconds);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Grid.Selection.IsSelectedRow(1), Is.True);
		Assert.That(Selected, Is.EqualTo(new[] { Records[0] }));
		Assert.That(Deselected, Is.Empty, "The same click must not select and deselect an initially unselected row.");

		await ClickCell(Grid, 1, HoldMilliseconds);
		Assert.That(Crud.SelectedEntity, Is.Null);
		Assert.That(Grid.Selection.IsSelectedRow(1), Is.False);
		Assert.That(Selected, Has.Count.EqualTo(1));
		Assert.That(Deselected, Is.EqualTo(new[] { Records[0] }));

		await ClickCell(Grid, 1);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]), "The next click must immediately reselect the row.");
		Assert.That(Selected, Has.Count.EqualTo(2));
	});

	[TestCase(false)]
	[TestCase(true)]
	public void ControlModifiedClicksDoNotToggleSelectionTwice(bool SelectOnMouseUp) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, LeftClickToDeselect = true, SelectOnMouseUp = SelectOnMouseUp };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Selected = new List<object>();
		var Deselected = new List<object>();
		Crud.EntitySelected += (_, Entity) => Selected.Add(Entity);
		Crud.EntityDeselected += (_, Entity) => Deselected.Add(Entity);

		// Set only this test thread's keyboard state; do not send keyboard input to the desktop.
		var OriginalKeys = new byte[256];
		Assert.That(Sphere10.Framework.Windows.WinAPI.USER32.GetKeyboardState(OriginalKeys), Is.True);
		using var RestoreKeys = Tools.Scope.ExecuteOnDispose(() => {
			Assert.That(SetKeyboardState(OriginalKeys), Is.True);
			var restoredKeys = new byte[256];
			Assert.That(Sphere10.Framework.Windows.WinAPI.USER32.GetKeyboardState(restoredKeys), Is.True);
			Assert.That(restoredKeys, Is.EqualTo(OriginalKeys), "Restore every original thread-local key state, including toggle bits and left/right modifiers.");
		});
		var ModifiedKeys = (byte[])OriginalKeys.Clone();
		// Keep the aggregate and side-specific virtual keys consistent when Windows synchronizes its input-state cache.
		foreach (var key in new[] { Keys.ControlKey, Keys.LControlKey, Keys.RControlKey })
			ModifiedKeys[(int)key] |= 0x80;
		Assert.That(SetKeyboardState(ModifiedKeys), Is.True);
		Assert.That(Control.ModifierKeys.HasFlag(Keys.Control), Is.True);

		await ClickCell(Grid, 1);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Selected, Is.EqualTo(new[] { Records[0] }), "SourceGrid's Ctrl handler must not deselect the row selected by VisualGrid's own mouse-down handler.");
		Assert.That(Deselected, Is.Empty);
		await ClickCell(Grid, 1);
		Assert.That(Crud.SelectedEntity, Is.Null);
		Assert.That(Selected, Has.Count.EqualTo(1));
		Assert.That(Deselected, Is.EqualTo(new[] { Records[0] }));
	});

	[TestCase(false)]
	[TestCase(true)]
	public void RapidRowChangesKeepEntityAndHighlightInSync(bool LeftClickToDeselect) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, LeftClickToDeselect = LeftClickToDeselect };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Changes = new List<object>();
		Crud.EntitySelected += (_, Entity) => Changes.Add(Entity);
		await ClickCell(Grid, 1);
		await ClickCell(Grid, 2);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[1]));
		Assert.That(Grid.Selection.IsSelectedRow(1), Is.False);
		Assert.That(Grid.Selection.IsSelectedRow(2), Is.True);
		Assert.That(Changes, Is.EqualTo(Records));
		Crud.SelectedEntity = null!;
		Assert.That(Grid.Selection.IsSelectedRow(2), Is.False, "Clearing SelectedEntity must also clear the row highlight.");
	});

	[TestCase(DataSourceCapabilities.CanRead, false, false)]
	[TestCase(DataSourceCapabilities.CanSearch, false, false)]
	[TestCase(DataSourceCapabilities.CanRead | DataSourceCapabilities.CanCreate, true, false)]
	[TestCase(DataSourceCapabilities.CanRead | DataSourceCapabilities.CanDelete, false, true)]
	[TestCase(DataSourceCapabilities.Default, true, true)]
	public void ToolbarOnlyShowsSupportedCrudActions(DataSourceCapabilities Capabilities, bool CanCreate, bool CanDelete) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud);
		Crud.Capabilities = Capabilities;
		Assert.That(FindControl<Button>(Crud, "_createButton").Visible, Is.EqualTo(CanCreate));
		var DeleteButton = FindControl<Button>(Crud, "_deleteButton");
		Assert.That(DeleteButton.Visible, Is.False, "Delete is hidden until a row is selected.");
		Crud.SelectedEntity = Records[0];
		Assert.That(DeleteButton.Visible, Is.EqualTo(CanDelete));
		Crud.SelectedEntity = null!;
		Assert.That(DeleteButton.Visible, Is.False);
		if (!CanCreate && !CanDelete && !Capabilities.HasFlag(DataSourceCapabilities.CanSearch))
			Assert.That(FindControl<Panel>(Crud, "_topPanel").Visible, Is.False);
	});

	[Test]
	public void DeleteButtonFollowsVisibleSelectionAndCapabilities() => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, LeftClickToDeselect = true };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var DeleteButton = FindControl<Button>(Crud, "_deleteButton");
		Assert.That(DeleteButton.Visible, Is.False);
		await ClickCell(Grid, 1);
		Assert.That(DeleteButton.Visible, Is.True);
		await ClickCell(Grid, 1);
		Assert.That(DeleteButton.Visible, Is.False);
		Crud.SelectedEntity = Records[1];
		Assert.That(DeleteButton.Visible, Is.True);
		Crud.Capabilities &= ~DataSourceCapabilities.CanDelete;
		Assert.That(DeleteButton.Visible, Is.False);
		Crud.Capabilities |= DataSourceCapabilities.CanDelete;
		Assert.That(DeleteButton.Visible, Is.True);
		Crud.SelectedEntity = new Record { Address = "A record outside the visible page" };
		Assert.That(DeleteButton.Visible, Is.False, "An entity without a highlighted row must not offer Delete.");
	});
	[TestCase(8.25f)]
	[TestCase(12f)]
	[TestCase(18f)]
	public void ToolbarAndPageSelectorFitTheirRowsAtLargerFonts(float FontSize) => RunWithMessageLoop(Owner => {
		using var Font = new Font("Segoe UI", FontSize);
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, Font = Font, Capabilities = DataSourceCapabilities.Default };
		Owner.Controls.Add(Crud);
		Crud.PerformLayout();
		foreach (var PanelName in new[] { "_topPanel", "_bottomPanel" }) {
			var Panel = FindControl<Panel>(Crud, PanelName);
			Assert.That(Panel.Parent!.ClientRectangle.Contains(Panel.Bounds), Is.True, $"{PanelName} must fit inside its allocated table row.");
			foreach (var Child in Panel.Controls.Cast<Control>().Where(Control => Control.Visible))
				Assert.That(Panel.ClientRectangle.Contains(Child.Bounds), Is.True, $"{Child.Name} is clipped at {FontSize} pt: {Child.Bounds} inside {Panel.ClientRectangle}.");
		}
		var PageNumber = FindControl<IntBox>(Crud, "_pageNumberBox");
		Assert.That(PageNumber.Height, Is.GreaterThanOrEqualTo(PageNumber.PreferredHeight));
		return Task.CompletedTask;
	});

	[TestCase(false)]
	[TestCase(true)]
	public void DoubleClickDeselectsTheRowSelectedByTheFirstClick(bool SelectOnMouseUp) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, LeftClickToDeselect = true, SelectOnMouseUp = SelectOnMouseUp };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Deselected = new List<object>();
		Crud.EntityDeselected += (_, Entity) => Deselected.Add(Entity);
		await ClickCell(Grid, 1);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		await ClickCell(Grid, 1, DoubleClick: true);
		Assert.That(Crud.SelectedEntity, Is.Null);
		Assert.That(Grid.Selection.IsSelectedRow(1), Is.False);
		Assert.That(Deselected, Is.EqualTo(new[] { Records[0] }));
	});

	[TestCase(false)]
	[TestCase(true)]
	public void AClickOnTheSelectedRowOpensItsRecordWhenSelectedRowClickIsEdit(bool selectOnMouseUp) => RunWithMessageLoop(async owner => {
		// A grid that opens its records, with two rows
		using var crud = new OpeningGrid { Dock = DockStyle.Fill, SelectedRowClick = VisualGridSelectedRowClick.Edit, SelectOnMouseUp = selectOnMouseUp };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");
		var deselected = new List<object>();
		crud.EntityDeselected += (_, entity) => deselected.Add(entity);

		// The first click only selects
		await ClickCell(grid, 1);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(crud.Opened, Is.Empty, "The click that selects a row does not open it.");

		// A click on the selected row opens its record and keeps it selected
		await ClickCell(grid, 1);
		Assert.That(crud.Opened, Is.EqualTo(new[] { records[0] }));
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(grid.Selection.IsSelectedRow(1), Is.True);
		Assert.That(deselected, Is.Empty, "The selected row is not deselected.");

		// A click on another row selects that row and opens nothing
		await ClickCell(grid, 2);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]));
		Assert.That(crud.Opened, Has.Count.EqualTo(1));
	});

	[Test]
	public void ADoubleClickOnAnUnselectedRowSelectsItAndOpensItsRecordOnce() => RunWithMessageLoop(async owner => {
		using var crud = new OpeningGrid { Dock = DockStyle.Fill, SelectedRowClick = VisualGridSelectedRowClick.Edit };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");

		// A double click is a click followed by the press and release Windows reports as the double click
		await ClickCell(grid, 2);
		await ClickCell(grid, 2, DoubleClick: true);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]));
		Assert.That(crud.Opened, Is.EqualTo(new[] { records[1] }));
	});

	[Test]
	public void ADoubleClickOnTheSelectedRowOpensItsRecordOnce() => RunWithMessageLoop(async owner => {
		using var crud = new OpeningGrid { Dock = DockStyle.Fill, SelectedRowClick = VisualGridSelectedRowClick.Edit };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");

		// The row is selected first, then double clicked: the double click's first click opens the record, and the double click adds nothing
		await ClickCell(grid, 2);
		await ClickCell(grid, 2);
		await ClickCell(grid, 2, DoubleClick: true);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]));
		Assert.That(crud.Opened, Is.EqualTo(new[] { records[1] }));
	});

	[Test]
	public void AClickOnAnEditableCellOfTheSelectedRowEditsTheCellInPlace() => RunWithMessageLoop(async owner => {
		using var crud = new OpeningGrid { Dock = DockStyle.Fill, AllowCellEditing = true, SelectedRowClick = VisualGridSelectedRowClick.Edit };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");
		var context = new CellContext(grid, new Position(1, 0));
		await ClickCell(grid, 1);
		Assert.That(context.IsEditing(), Is.False, "The click that selects a row does not edit it.");
		await ClickCell(grid, 1);
		Assert.That(context.IsEditing(), Is.True, "A click on an editable cell of the selected row edits that cell.");
		Assert.That(crud.Opened, Is.Empty, "The record is opened only from a cell that is not edited in place.");
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(context.EndEdit(true), Is.True);
	});

	[Test]
	public void AClickOnTheSelectedRowOfAGridThatCannotUpdateLeavesItSelected() => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill };
		owner.Controls.Add(crud);
		Assert.That(crud.SelectedRowClick, Is.EqualTo(VisualGridSelectedRowClick.Deselect), "A click on the selected row deselects it unless the grid is told otherwise.");
		crud.SelectedRowClick = VisualGridSelectedRowClick.Edit;
		var records = await BindRecords(crud);
		crud.Capabilities = DataSourceCapabilities.CanRead;
		var grid = FindControl<Grid>(crud, "_grid");
		// Forms other fixtures of the same run left open are not this test's
		var formsBefore = FormsApplication.OpenForms.Cast<Form>().ToArray();
		await ClickCell(grid, 1);
		await ClickCell(grid, 1);
		await ClickCell(grid, 1, DoubleClick: true);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(grid.Selection.IsSelectedRow(1), Is.True);
		Assert.That(FormsApplication.OpenForms.Cast<Form>().Except(formsBefore), Is.Empty, "A grid that cannot update opens no editor, as its row menu's Edit command is disabled.");
	});

	[Test]
	public void CellsAreNotEditedInPlaceUntilAModeIsChosenAndAllowCellEditingFollowsTheMode() {
		// A new grid edits no cell in place
		using var crud = new VisualGrid();
		Assert.That(crud.CellEditMode, Is.EqualTo(VisualGridCellEditMode.None));
		Assert.That(crud.AllowCellEditing, Is.False);

		// Allowing it takes the two clicks, and keeps a mode that was chosen
		crud.AllowCellEditing = true;
		Assert.That(crud.CellEditMode, Is.EqualTo(VisualGridCellEditMode.ClickCellOfSelectedRow));
		crud.CellEditMode = VisualGridCellEditMode.ClickCellDirectly;
		crud.AllowCellEditing = true;
		Assert.That(crud.CellEditMode, Is.EqualTo(VisualGridCellEditMode.ClickCellDirectly));
		Assert.That(crud.AllowCellEditing, Is.True);
		crud.AllowCellEditing = false;
		Assert.That(crud.CellEditMode, Is.EqualTo(VisualGridCellEditMode.None));
	}

	[TestCase(false, false)]
	[TestCase(false, true)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public void ClickCellOfSelectedRowSelectsWithTheFirstClickAndEditsWithTheSecond(bool leftClickToDeselect, bool selectOnMouseUp) => RunWithMessageLoop(async owner => {
		// A grid whose editable cells take two clicks
		using var crud = new VisualGrid {
			Dock = DockStyle.Fill,
			CellEditMode = VisualGridCellEditMode.ClickCellOfSelectedRow,
			LeftClickToDeselect = leftClickToDeselect,
			SelectOnMouseUp = selectOnMouseUp
		};
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");
		var first = new CellContext(grid, new Position(1, 0));
		var second = new CellContext(grid, new Position(2, 0));

		// The first click selects the row and edits nothing
		await ClickCell(grid, 1);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(first.IsEditing(), Is.False, "The click that selects a row does not edit it.");

		// The second click, on a cell of the selected row, edits that cell and keeps the row selected
		await ClickCell(grid, 1);
		Assert.That(first.IsEditing(), Is.True, "A click on an editable cell of the selected row edits that cell.");
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		((GridTextBox)first.Cell.Editor).Control.Text = "42 Updated Street";
		var updated = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
		crud.EntityUpdated += (_, entity) => updated.TrySetResult(entity);
		Assert.That(first.EndEdit(false), Is.True);
		Assert.That(await updated.Task.WaitAsync(TimeSpan.FromSeconds(5)), Is.SameAs(records[0]));
		Assert.That(records[0].Address, Is.EqualTo("42 Updated Street"));

		// A click on another row selects that row and edits nothing
		await ClickCell(grid, 2);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]));
		Assert.That(first.IsEditing() || second.IsEditing(), Is.False);
	});

	[TestCase(false)]
	[TestCase(true)]
	public void ClickCellDirectlyEditsWithTheFirstClick(bool leftClickToDeselect) => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill, CellEditMode = VisualGridCellEditMode.ClickCellDirectly, LeftClickToDeselect = leftClickToDeselect };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");
		var first = new CellContext(grid, new Position(1, 0));
		var second = new CellContext(grid, new Position(2, 0));

		// One click selects the row and edits the cell
		await ClickCell(grid, 1);
		Assert.That(first.IsEditing(), Is.True, "A click on an editable cell edits it at once.");
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(first.EndEdit(true), Is.True);

		// So does a click on a cell of another row
		await ClickCell(grid, 2);
		Assert.That(second.IsEditing(), Is.True);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]));
		Assert.That(second.EndEdit(true), Is.True);
	});

	[TestCase(false)]
	[TestCase(true)]
	public void WithoutAnEditModeNoClickOrKeyEditsACell(bool leftClickToDeselect) => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill, LeftClickToDeselect = leftClickToDeselect };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");
		var context = new CellContext(grid, new Position(1, 0));
		await ClickCell(grid, 1);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		RaiseKeyDown(grid, Keys.F2);
		Assert.That(context.IsEditing(), Is.False);
		await ClickCell(grid, 1);
		Assert.That(context.IsEditing(), Is.False);
		Assert.That(records[0].Address, Is.EqualTo("1 Original Street"));
	});

	[TestCase(VisualGridCellEditMode.ClickCellOfSelectedRow, false)]
	[TestCase(VisualGridCellEditMode.ClickCellOfSelectedRow, true)]
	[TestCase(VisualGridCellEditMode.ClickCellDirectly, false)]
	[TestCase(VisualGridCellEditMode.ClickCellDirectly, true)]
	public void ACheckboxChangesWithTheClickThatEditsItsCell(VisualGridCellEditMode mode, bool leftClickToDeselect) => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill, CellEditMode = mode, LeftClickToDeselect = leftClickToDeselect };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud, DisplayType: VisualGridCellDisplayType.Boolean);
		var grid = FindControl<Grid>(crud, "_grid");
		var changes = 0;
		crud.EntityUpdated += (_, _) => changes++;

		// The first click ticks the box only where one click edits
		await ClickCell(grid, 1);
		await WaitUntil(() => changes == (mode == VisualGridCellEditMode.ClickCellDirectly ? 1 : 0));
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(records[0].Enabled, Is.EqualTo(mode == VisualGridCellEditMode.ClickCellDirectly));

		// The second click is on a cell of the selected row, which both modes edit
		await ClickCell(grid, 1);
		await WaitUntil(() => changes == (mode == VisualGridCellEditMode.ClickCellDirectly ? 2 : 1));
		Assert.That(records[0].Enabled, Is.EqualTo(mode != VisualGridCellEditMode.ClickCellDirectly));
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
	});

	[TestCase(VisualGridSelectedRowClick.Deselect)]
	[TestCase(VisualGridSelectedRowClick.Edit)]
	public void ACellThatIsNotEditableLeavesTheClickOnTheSelectedRowToSelectedRowClick(VisualGridSelectedRowClick selectedRowClick) => RunWithMessageLoop(async owner => {
		// A grid that edits in place, whose only column is not editable
		using var crud = new OpeningGrid { Dock = DockStyle.Fill, CellEditMode = VisualGridCellEditMode.ClickCellOfSelectedRow, SelectedRowClick = selectedRowClick };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud, CanEditColumn: false);
		var grid = FindControl<Grid>(crud, "_grid");
		var context = new CellContext(grid, new Position(1, 0));
		await ClickCell(grid, 1);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		await ClickCell(grid, 1);
		await Task.Delay(30);
		Assert.That(context.IsEditing(), Is.False);
		if (selectedRowClick == VisualGridSelectedRowClick.Deselect) {
			Assert.That(crud.SelectedEntity, Is.Null);
			Assert.That(crud.Opened, Is.Empty);
		} else {
			Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
			Assert.That(crud.Opened, Is.EqualTo(new[] { records[0] }));
		}
	});

	[Test]
	public void EnablingDeselectModePreservesAnActiveTextEditor() => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, CellEditMode = VisualGridCellEditMode.ClickCellDirectly, LeftClickToDeselect = false };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(1, 0));
		Context.StartEdit();
		Assert.That(Context.IsEditing(), Is.True);
		Crud.LeftClickToDeselect = true;
		Assert.That(Context.IsEditing(), Is.True, "Enabling row toggling must not revoke the user's editing permission or discard an active edit.");
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Context.EndEdit(true), Is.True);
		await ClickCell(Grid, 1);
		Assert.That(Context.IsEditing(), Is.True, "A click on an editable cell still edits it at once, and does not deselect its row.");
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Context.EndEdit(true), Is.True);
	});

	[TestCase(false, false)]
	[TestCase(false, true)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public void ADoubleClickOrF2EditsTextWithoutDeselectingItsRow(bool SelectOnMouseUp, bool UseF2) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true, LeftClickToDeselect = true, SelectOnMouseUp = SelectOnMouseUp };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud, InitialAddress: null);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(1, 0));
		var Deselected = new List<object>();
		Crud.EntityDeselected += (_, Entity) => Deselected.Add(Entity);
		await ClickCell(Grid, 1);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Context.IsEditing(), Is.False, "A single click reserves the gesture for row selection.");
		if (UseF2)
			RaiseKeyDown(Grid, Keys.F2);
		else
			await ClickCell(Grid, 1, DoubleClick: true);
		Assert.That(Context.IsEditing(), Is.True);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Grid.Selection.IsSelectedRow(1), Is.True);
		Assert.That(Deselected, Is.Empty, "Activating a cell editor must retain the selected entity.");
		((GridTextBox)Context.Cell.Editor).Control.Text = "42 Updated Street";
		var Updated = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
		Crud.EntityUpdated += (_, Entity) => Updated.TrySetResult(Entity);
		Assert.That(Context.EndEdit(false), Is.True);
		await Updated.Task.WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(Records[0].Address, Is.EqualTo("42 Updated Street"));
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Deselected, Is.Empty);
	});

	[Test]
	public void ChoosingDirectEditingAfterBindingEditsWithTheNextClickOnAnotherRow() => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true, LeftClickToDeselect = true };
		Owner.Controls.Add(Crud);
		await BindRecords(Crud);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(2, 0));
		await ClickCell(Grid, 1);
		Assert.That(new CellContext(Grid, new Position(1, 0)).IsEditing(), Is.False);
		Crud.LeftClickToDeselect = false;
		Crud.CellEditMode = VisualGridCellEditMode.ClickCellDirectly;
		await ClickCell(Grid, 2);
		Assert.That(Context.IsEditing(), Is.True, "Direct editing in a grid whose clicks do not toggle rows is SourceGrid's own mouse focus and single-click editor activation.");
		Assert.That(Context.EndEdit(true), Is.True);
	});

	[TestCase(false)]
	[TestCase(true)]
	public void ADoubleClickOrF2ChangesACheckboxOfTheSelectedRow(bool UseF2) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true, LeftClickToDeselect = true };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud, DisplayType: VisualGridCellDisplayType.Boolean);
		var Grid = FindControl<Grid>(Crud, "_grid");
		await ClickCell(Grid, 1);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Records[0].Enabled, Is.False, "Selecting the row must not change its checkbox value.");
		var Updated = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
		Crud.EntityUpdated += (_, Entity) => Updated.TrySetResult(Entity);
		if (UseF2)
			RaiseKeyDown(Grid, Keys.F2);
		else
			await ClickCell(Grid, 1, DoubleClick: true);
		await Updated.Task.WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(Records[0].Enabled, Is.True);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Grid.Selection.IsSelectedRow(1), Is.True);
	});

	[TestCase(VisualGridCellEditMode.ClickCellOfSelectedRow, true)]
	[TestCase(VisualGridCellEditMode.ClickCellOfSelectedRow, false)]
	[TestCase(VisualGridCellEditMode.ClickCellDirectly, true)]
	[TestCase(VisualGridCellEditMode.ClickCellDirectly, false)]
	public void ADoubleClickOnACheckboxChangesItOnce(VisualGridCellEditMode mode, bool rowSelectedBefore) => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill, CellEditMode = mode, LeftClickToDeselect = true };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud, DisplayType: VisualGridCellDisplayType.Boolean);
		var grid = FindControl<Grid>(crud, "_grid");
		if (rowSelectedBefore) {
			crud.SelectedEntity = records[0];
			Assert.That(grid.Selection.IsSelectedRow(1), Is.True);
		}
		Assert.That(records[0].Enabled, Is.False);
		var updates = 0;
		crud.EntityUpdated += (_, _) => updates++;

		// The click of a double click may edit the cell already. The double click must not then edit it again, which would change the
		// checkbox back and write the record twice.
		await DoubleClickCell(grid, 1);
		await WaitUntil(() => updates > 0);
		await Task.Delay(50);
		Assert.That(records[0].Enabled, Is.True);
		Assert.That(updates, Is.EqualTo(1));
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		Assert.That(grid.Selection.IsSelectedRow(1), Is.True);
	});

	[TestCase(false)]
	[TestCase(true)]
	public void ADoubleClickOrF2OpensADropDownOfTheSelectedRow(bool UseF2) => RunWithMessageLoop(async Owner => {
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true, LeftClickToDeselect = true };
		Owner.Controls.Add(Crud);
		var Records = await BindRecords(Crud, DisplayType: VisualGridCellDisplayType.DropDownList);
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(1, 0));
		await ClickCell(Grid, 1);
		Assert.That(Context.IsEditing(), Is.False);
		if (UseF2)
			RaiseKeyDown(Grid, Keys.F2);
		else
			await ClickCell(Grid, 1, DoubleClick: true);
		Assert.That(Context.IsEditing(), Is.True);
		Assert.That(Crud.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Grid.Selection.IsSelectedRow(1), Is.True);
		Assert.That(Context.EndEdit(true), Is.True);
	});

	[TestCase(false, VisualGridCellDisplayType.Text)]
	[TestCase(true, VisualGridCellDisplayType.Text)]
	[TestCase(false, VisualGridCellDisplayType.Boolean)]
	[TestCase(true, VisualGridCellDisplayType.Boolean)]
	public void NativeRightMouseDownSelectsItsRowBeforeTheContextMenuOpens(bool leftClickToDeselect, VisualGridCellDisplayType displayType) => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true, LeftClickToDeselect = leftClickToDeselect };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud, DisplayType: displayType);
		var grid = FindControl<Grid>(crud, "_grid");
		crud.SelectedEntity = records[0];
		var bounds = grid.PositionToRectangle(new Position(2, 0));
		var point = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
		var menu = (ContextMenuStrip)typeof(VisualGrid).GetField("_selectionContextMenuStrip", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(crud);
		using var closeMenu = Tools.Scope.ExecuteOnDispose(menu.Close);
		object selectedAtOpening = null;
		menu.Opening += (_, _) => selectedAtOpening = crud.SelectedEntity;
		SendRightMouseDown(grid, point);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]), "The native press must select the row before any menu command reads its target.");
		Assert.That(grid.Selection.IsSelectedRow(2), Is.True);
		RaiseMouseEvent(grid, "OnMouseClick", new MouseEventArgs(MouseButtons.Right, 1, point.X, point.Y, 0));
		Assert.That(menu.Visible, Is.True);
		Assert.That(selectedAtOpening, Is.SameAs(records[1]));
		Assert.That(records[1].Enabled, Is.False, "A right click must not toggle a checkbox value.");
		Assert.That(new CellContext(grid, new Position(2, 0)).IsEditing(), Is.False, "A context menu press must not enter cell editing.");
	});

	[TestCase(false, false)]
	[TestCase(true, false)]
	[TestCase(false, true)]
	[TestCase(true, true)]
	public void NativeRightClicksOnHeaderOrBlankAreaDoNotOpenAnEntityMenu(bool leftClickToDeselect, bool blankArea) => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill, LeftClickToDeselect = leftClickToDeselect };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");
		crud.SelectedEntity = records[0];
		var header = grid.PositionToRectangle(new Position(0, 0));
		var lastRow = grid.PositionToRectangle(new Position(2, 0));
		var point = blankArea ? new Point(10, lastRow.Bottom + 20) : new Point(10, header.Top + header.Height / 2);
		var menu = (ContextMenuStrip)typeof(VisualGrid).GetField("_selectionContextMenuStrip", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(crud);
		using var closeMenu = Tools.Scope.ExecuteOnDispose(menu.Close);
		SendRightMouseDown(grid, point);
		RaiseMouseEvent(grid, "OnMouseClick", new MouseEventArgs(MouseButtons.Right, 1, point.X, point.Y, 0));
		Assert.That(menu.Visible, Is.False);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
	});

	[Test]
	public void UpAndDownKeysMoveTheSelectedRowUnlessKeyNavigationIsDisabled() => RunWithMessageLoop(async owner => {
		using var crud = new VisualGrid { Dock = DockStyle.Fill };
		owner.Controls.Add(crud);
		Assert.That(crud.EnableKeyNavigation, Is.True, "Key navigation is on by default.");
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");
		RaiseKeyDown(grid, Keys.Down);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]), "With no row selected, Down selects the first row.");
		RaiseKeyDown(grid, Keys.Down);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]));
		RaiseKeyDown(grid, Keys.Down);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]), "The last row stays selected.");
		RaiseKeyDown(grid, Keys.Up);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
		await ClickCell(grid, 2);
		RaiseKeyDown(grid, Keys.Up);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]), "A clicked row moves by exactly one row.");
		crud.EnableKeyNavigation = false;
		crud.SelectedEntity = records[1];
		RaiseKeyDown(grid, Keys.Up);
		Assert.That(crud.SelectedEntity, Is.Not.SameAs(records[0]), "Disabled key navigation leaves the selection to SourceGrid's own keys.");
	});

	[Test]
	public void TheWheelMovesTheSelectedRowAndScrollsAsUsualWhileNoRowIsSelected() => RunWithMessageLoop(async owner => {
		// A grid with the fixture's two records
		using var crud = new VisualGrid { Dock = DockStyle.Fill };
		owner.Controls.Add(crud);
		var records = await BindRecords(crud);
		var grid = FindControl<Grid>(crud, "_grid");

		// Without a selected row the wheel scrolls
		Assert.That(RaiseMouseWheel(grid, -120), Is.False, "With no row selected the wheel is left to the grid's own scrolling.");
		Assert.That(crud.SelectedEntity, Is.Null);

		// With a selected row each notch moves the selection one row, and stops at the ends
		crud.SelectedEntity = records[0];
		Assert.That(RaiseMouseWheel(grid, -120), Is.True);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]), "One notch down selects the next row.");
		Assert.That(RaiseMouseWheel(grid, -120), Is.True);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[1]), "The last row stays selected.");
		Assert.That(RaiseMouseWheel(grid, 120), Is.True);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]), "One notch up selects the previous row.");

		// Navigation that is switched off leaves the wheel alone
		crud.EnableKeyNavigation = false;
		Assert.That(RaiseMouseWheel(grid, -120), Is.False);
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]), "Disabled navigation leaves the wheel to the grid's own scrolling.");
	});

	[Test]
	public void PageKeysTurnThePageAndHomeAndEndSelectTheFirstAndLastRowOfTheWholeResult() => RunWithMessageLoop(async owner => {
		// Seven records in pages of three
		using var crud = new VisualGrid { Dock = DockStyle.Fill };
		owner.Controls.Add(crud);
		var records = await BindNumberedRecords(crud, 7);
		var grid = FindControl<Grid>(crud, "_grid");
		var pageNumber = FindControl<Control>(crud, "_pageNumberBox");
		FindControl<NumericUpDown>(crud, "_pageSizeUpDown").Value = 3;
		await crud.RefreshGrid();
		Assert.That(pageNumber.Text, Is.EqualTo("1"));
		bool Shows(params Record[] page) => crud.VisibleEntities.SequenceEqual(page);
		Assert.That(Shows(records[..3]), Is.True);

		// Page Down and Page Up turn one page and stop at the last
		RaiseKeyDown(grid, Keys.PageDown);
		await WaitFor(() => Shows(records[3..6]));
		Assert.That(pageNumber.Text, Is.EqualTo("2"), "Page Down shows the second page of three rows.");
		RaiseKeyDown(grid, Keys.PageDown);
		await WaitFor(() => Shows(records[6..]));
		RaiseKeyDown(grid, Keys.PageDown);
		await Task.Delay(100);
		Assert.That(pageNumber.Text, Is.EqualTo("3"), "The last page stays.");
		RaiseKeyDown(grid, Keys.PageUp);
		await WaitFor(() => Shows(records[3..6]));
		Assert.That(pageNumber.Text, Is.EqualTo("2"));

		// End and Home reach the ends of the whole result, on whichever page they are
		RaiseKeyDown(grid, Keys.End);
		await WaitFor(() => ReferenceEquals(crud.SelectedEntity, records[6]));
		Assert.That(pageNumber.Text, Is.EqualTo("3"), "End turns to the last page and selects its last row.");
		RaiseKeyDown(grid, Keys.Home);
		await WaitFor(() => ReferenceEquals(crud.SelectedEntity, records[0]));
		Assert.That(pageNumber.Text, Is.EqualTo("1"), "Home turns to the first page and selects its first row.");

		// Navigation that is switched off turns no page
		crud.EnableKeyNavigation = false;
		RaiseKeyDown(grid, Keys.PageDown);
		RaiseKeyDown(grid, Keys.End);
		await Task.Delay(100);
		Assert.That(pageNumber.Text, Is.EqualTo("1"), "Disabled navigation turns no page.");
		Assert.That(crud.SelectedEntity, Is.SameAs(records[0]));
	});

	[Test]
	public void OnASinglePagePageKeysMoveTheSelectionByAScreenfulAndHomeAndEndReachItsEnds() => RunWithMessageLoop(async owner => {
		// Two hundred records on one page, far more than the grid shows at once
		using var crud = new VisualGrid { Dock = DockStyle.Fill };
		owner.Controls.Add(crud);
		var records = await BindNumberedRecords(crud, 200);
		crud.PageMode = VisualGridPageMode.Single;
		await crud.RefreshGrid();
		var grid = FindControl<Grid>(crud, "_grid");
		int Selected() => Array.IndexOf(records, crud.SelectedEntity);

		// Page Down and Page Up move the selection by the rows the grid shows
		RaiseKeyDown(grid, Keys.PageDown);
		Assert.That(Selected(), Is.Zero, "With no row selected, Page Down selects the first row.");
		RaiseKeyDown(grid, Keys.PageDown);
		var first = Selected();
		Assert.That(first, Is.InRange(2, 100), "Page Down moves a screenful of rows, not one row and not the whole result.");
		RaiseKeyDown(grid, Keys.PageDown);
		Assert.That(Selected(), Is.EqualTo(first * 2), "Every Page Down moves the same screenful while the rows are equally tall.");
		RaiseKeyDown(grid, Keys.PageUp);
		Assert.That(Selected(), Is.EqualTo(first));

		// End and Home select the last and the first row, where the page keys then stay
		RaiseKeyDown(grid, Keys.End);
		Assert.That(Selected(), Is.EqualTo(records.Length - 1));
		RaiseKeyDown(grid, Keys.PageDown);
		Assert.That(Selected(), Is.EqualTo(records.Length - 1), "The last row stays selected.");
		RaiseKeyDown(grid, Keys.Home);
		Assert.That(Selected(), Is.Zero);
		RaiseKeyDown(grid, Keys.PageUp);
		Assert.That(Selected(), Is.Zero, "The first row stays selected.");
	});

	[TestCase(false)]
	[TestCase(true)]
	public void DeletingARecordLeavesTheRowsOfTheOthers(bool refreshEntireGridOnDelete) => RunWithMessageLoop(async owner => {
		// Three records, the second of which is deleted once the confirmation is answered
		using var crud = new VisualGrid { Dock = DockStyle.Fill, RefreshEntireGridOnDelete = refreshEntireGridOnDelete };
		owner.Controls.Add(crud);
		// The source keeps its records in the array it was given, so the test keeps its own references to them
		var (first, doomed, last) = await BindNumberedRecords(crud, 3) switch { var records => (records[0], records[1], records[2]) };
		var deleted = new List<object>();
		crud.EntityDeleted += (_, entity) => deleted.Add(entity);
		crud.SelectedEntity = doomed;
		// Earlier tests may leave dialogs open, so the confirmation is the visible dialog that this delete opens
		var openBefore = FormsApplication.OpenForms.Cast<Form>().ToArray();
		DialogEx[] Opened() => FormsApplication.OpenForms.OfType<DialogEx>().Except(openBefore).Cast<DialogEx>().Where(dialog => dialog.Visible).ToArray();
		var delete = crud.DeleteSelectedRecord();
		await WaitFor(() => Opened().Length > 0);
		var confirmation = Opened().Single();
		Assert.That(confirmation.Text, Is.EqualTo("Confirm Delete"));
		((Button)confirmation.Controls.Find("button2", true).Single()).PerformClick();
		await delete.WaitAsync(TimeSpan.FromSeconds(5));

		// The grid shows the two records that are left, whether it removed the row or read its rows again
		Assert.That(deleted, Is.EqualTo(new[] { doomed }));
		Assert.That(crud.VisibleEntities, Is.EqualTo(new[] { first, last }), "The deleted record's row must go.");
		Assert.That(crud.TotalRecords, Is.EqualTo(2));
		Assert.That(crud.SelectedEntity, Is.Null);
	});

	[Test]
	public void AnInPlaceEditTheStoreRefusesIsReportedAndTheCellTakesTheStoredValueBack() => RunWithMessageLoop(async owner => {
		// A store that refuses every update, as a database does when a constraint fails
		using var crud = new VisualGrid { Dock = DockStyle.Fill, CellEditMode = VisualGridCellEditMode.ClickCellDirectly, LeftClickToDeselect = false };
		owner.Controls.Add(crud);
		var record = new Record { Address = "1 Original Street" };
		crud.GridBindings = new[] {
			new VisualGridColumn<Record> {
				ColumnName = "Address",
				DataType = typeof(string),
				ExpandsToFit = true,
				CanEditCell = true,
				PropertyValue = entity => entity.Address!,
				SetPropertyValue = (entity, value) => entity.Address = (string)value
			}
		};
		await crud.SetDataSource(new RefusingStore(record));
		await crud.RefreshGrid();
		var grid = FindControl<Grid>(crud, "_grid");
		var context = new CellContext(grid, new Position(1, 0));
		// A dialog an earlier test left open is not this test's
		var openBefore = FormsApplication.OpenForms.OfType<ExceptionDialog>().ToArray();
		ExceptionDialog[] Refusals() => FormsApplication.OpenForms.OfType<ExceptionDialog>().Where(dialog => dialog.Visible).Except(openBefore).ToArray();

		// Type a new address into the cell and leave it
		await ClickCell(grid, 1);
		Assert.That(context.IsEditing(), Is.True);
		((GridTextBox)context.Cell.Editor).Control.Text = "42 Refused Street";
		Assert.That(context.EndEdit(false), Is.True);

		// The refusal is shown, and once it is answered the cell and the record hold what the store holds
		await WaitFor(() => Refusals().Length > 0);
		var refusal = Refusals().Single();
		Assert.That(refusal.Exception.Message, Is.EqualTo("UNIQUE constraint failed"));
		((Button)refusal.Controls.Find("button1", true).Single()).PerformClick();
		await WaitFor(() => record.Address == "1 Original Street");
		await WaitFor(() => Equals(new CellContext(grid, new Position(1, 0)).Value, "1 Original Street"));
		Assert.That(Refusals(), Is.Empty);
	});

	// Binds the grid to this many records with one address column and returns them in the order the grid shows them.
	private static async Task<Record[]> BindNumberedRecords(VisualGrid crud, int count) {
		var records = Enumerable.Range(1, count).Select(number => new Record { Address = $"{number} Numbered Street" }).ToArray();
		crud.GridBindings = new[] {
			new VisualGridColumn<Record> { ColumnName = "Address", DataType = typeof(string), ExpandsToFit = true, PropertyValue = record => record.Address }
		};
		await crud.SetDataSource(new ListDataSource<Record>(new ExtendedList<Record>(records)));
		await crud.RefreshGrid();
		return records;
	}

	// Waits up to five seconds for the grid to reach a state, which a page turn reaches only after its rows arrive.
	private static async Task WaitFor(Func<bool> condition) {
		for (var attempt = 0; attempt < 100 && !condition(); attempt++)
			await Task.Delay(50);
		Assert.That(condition(), Is.True, "The grid did not reach the expected state within five seconds.");
	}

	// Returns whether the wheel was taken, as Windows learns it from the handled event.
	private static bool RaiseMouseWheel(Grid grid, int delta) {
		var args = new HandledMouseEventArgs(MouseButtons.None, 0, 10, 40, delta);
		typeof(GridVirtual).GetMethod("OnMouseWheel", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(grid, new object[] { args });
		return args.Handled;
	}

	private static void SendRightMouseDown(Grid grid, Point point) {
		var coordinates = (IntPtr)((point.Y << 16) | (point.X & ushort.MaxValue));
		Sphere10.Framework.Windows.WinAPI.USER32.SendMessage(grid.Handle, Sphere10.Framework.Windows.WinAPI.WindowMessageFlags.WM_RBUTTONDOWN, (IntPtr)2, coordinates);
	}

	private static async Task<Record[]> BindRecords(VisualGrid Crud, bool CanEditColumn = true, string? InitialAddress = "1 Original Street", VisualGridCellDisplayType DisplayType = VisualGridCellDisplayType.Text) {
		var Records = new[] { new Record { Address = InitialAddress }, new Record { Address = "2 Original Street" } };
		Crud.GridBindings = new[] {
			new VisualGridColumn<Record> {
				ColumnName = "Address",
				DisplayType = DisplayType,
				DataType = DisplayType == VisualGridCellDisplayType.Boolean ? typeof(bool) : typeof(string),
				ExpandsToFit = true,
				CanEditCell = CanEditColumn,
				PropertyValue = Record => DisplayType == VisualGridCellDisplayType.Boolean ? Record.Enabled : Record.Address!,
				DropDownItems = _ => new[] { "1 Original Street", "2 Original Street" },
				SetPropertyValue = (Record, Value) => {
					if (DisplayType == VisualGridCellDisplayType.Boolean)
						Record.Enabled = (bool)Value;
					else
						Record.Address = (string)Value;
				}
			}
		};
		await Crud.SetDataSource(new ListDataSource<Record>(new ExtendedList<Record>(Records)));
		await Crud.RefreshGrid();
		return Records;
	}

	private static T FindControl<T>(Control Parent, string Name) where T : Control => (T)Parent.Controls.Find(Name, true).Single();

	// A double click as Windows reports it: a whole click first, and then the press it reports as the double click
	private static async Task DoubleClickCell(Grid grid, int row) {
		await ClickCell(grid, row);
		await ClickCell(grid, row, DoubleClick: true);
	}

	// One press and release. With DoubleClick it is the second press of a double click alone, so a test that double clicks sends the
	// click before it, or calls DoubleClickCell.
	private static async Task ClickCell(Grid Grid, int Row, int HoldMilliseconds = 0, bool DoubleClick = false) {
		var Position = new Position(Row, 0);
		var Bounds = Grid.PositionToRectangle(Position);
		var Args = new MouseEventArgs(MouseButtons.Left, 1, Bounds.Left + Bounds.Width / 2, Bounds.Top + Bounds.Height / 2, 0);
		RaiseMouseEvent(Grid, "OnMouseDown", Args);
		if (HoldMilliseconds > 0)
			await Task.Delay(HoldMilliseconds);
		RaiseMouseEvent(Grid, DoubleClick ? "OnMouseDoubleClick" : "OnMouseClick", Args);
		// Dispatch the cell click separately because the hidden test window cannot contain the desktop pointer used by GridVirtual.OnMouseClick.
		if (DoubleClick)
			Grid.Controller.OnDoubleClick(new CellContext(Grid, Position), Args);
		else
			Grid.Controller.OnClick(new CellContext(Grid, Position), Args);
		RaiseMouseEvent(Grid, "OnMouseUp", Args);
	}

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetKeyboardState(byte[] KeyState);

	// Lets the message loop run until a condition holds, and fails after five seconds.
	private static async Task WaitUntil(Func<bool> condition) {
		var until = DateTime.UtcNow.AddSeconds(5);
		while (!condition() && DateTime.UtcNow < until)
			await Task.Delay(10);
		Assert.That(condition(), Is.True, "The awaited state was not reached.");
	}

	private static void RaiseKeyDown(Grid Grid, Keys Key) =>
		typeof(GridVirtual).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Grid, new object[] { new KeyEventArgs(Key) });

	private static void RaiseMouseEvent(Grid Grid, string Method, MouseEventArgs Args) =>
		typeof(GridVirtual).GetMethod(Method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Grid, new object[] { Args });

	private static void RunWithMessageLoop(Func<Form, Task> Test) {
		Exception? Failure = null;
		var Completed = false;
		var PreviousContext = SynchronizationContext.Current;
		using var UiContext = new WindowsFormsSynchronizationContext();
		using var RestoreContext = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(PreviousContext));
		SynchronizationContext.SetSynchronizationContext(UiContext);
		using var Owner = new Form {
			ShowInTaskbar = false,
			StartPosition = FormStartPosition.Manual,
			Location = new Point(-20000, -20000),
			ClientSize = new Size(1000, 600)
		};
		using var Watchdog = new System.Windows.Forms.Timer { Interval = 15000 };
		Watchdog.Tick += (_, _) => {
			Failure = new AssertionException("The VisualGrid interaction test timed out.");
			foreach (var Dialog in FormsApplication.OpenForms.Cast<Form>().Reverse().ToArray())
				Dialog.Dispose();
			FormsApplication.ExitThread();
		};
		Owner.Shown += async (_, _) => {
			using var CloseOwner = Tools.Scope.ExecuteOnDispose(Owner.Close);
			try {
				await Test(Owner);
				Completed = true;
			} catch (Exception Error) {
				Failure = Error;
			}
		};
		Watchdog.Start();
		FormsApplication.Run(Owner);
		Assert.That(Failure, Is.Null, Failure?.ToString());
		Assert.That(Completed, Is.True, "The message loop must run the complete test body before exiting.");
	}

	private class Record {
		public string? Address { get; set; }
		public bool Enabled { get; set; }
	}

	// A store that accepts every check and refuses every update, and gives a record its stored address back when it is read again.
	private sealed class RefusingStore : DataSourceDecorator<Record, ListDataSource<Record>> {
		private readonly Dictionary<Record, string?> _stored = new();

		public RefusingStore(params Record[] records) : base(new ListDataSource<Record>(new ExtendedList<Record>(records))) {
			foreach (var record in records)
				_stored[record] = record.Address;
		}

		public override Task UpdateAsync(Record entity) => Task.FromException(new InvalidOperationException("UNIQUE constraint failed"));

		public override Task<Record> RefreshAsync(Record entity) {
			entity.Address = _stored[entity];
			return Task.FromResult(entity);
		}
	}

	// A grid that opens its records itself: it lists the ones it was asked to open where a VisualGrid would show its entity editor.
	private sealed class OpeningGrid : VisualGrid {
		public List<object> Opened { get; } = new();

		protected override bool CanEditEntities => true;

		public override Task EditEntity(object entity) {
			Opened.Add(entity);
			return Task.CompletedTask;
		}
	}
}

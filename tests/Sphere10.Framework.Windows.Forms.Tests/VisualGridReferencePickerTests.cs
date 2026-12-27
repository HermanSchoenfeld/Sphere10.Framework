// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using NUnit.Framework;
using Sphere10.Framework.Windows.Forms.SourceGrid;
using FormsApplication = System.Windows.Forms.Application;

namespace Sphere10.Framework.Windows.Forms.Tests;

[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class VisualGridReferencePickerTests {
	[TestCase(false)]
	[TestCase(true)]
	public void BoundRecursivePropertySelectsExistingIdentityWithoutExpandingOrWalkingGraph(bool SelfReference) {
		var Original = new Employee { Name = "Original" };
		var Replacement = new Employee { Name = "Replacement", ThrowOnAddressRead = true };
		var Entity = SelfReference ? Original : new Employee { Name = "Employee" };
		Entity.Manager = Original;
		Original.Manager = Entity;
		using var Editor = new VisualEntityEditor();
		Editor.ReferenceBindings[nameof(Employee.Manager)] = CreateBinding(new[] { Original, Replacement });
		Editor.SetEntity(DataSourceCapabilities.Default, Entity, false);
		var Grid = Editor.Controls.OfType<PropertyGrid>().Single();
		var Manager = TypeDescriptor.GetProperties(Grid.SelectedObject!)[nameof(Employee.Manager)]!;
		Assert.That(Manager.Converter.GetPropertiesSupported(), Is.False);
		Assert.That(Manager.Converter.GetStandardValuesSupported(), Is.False, "A reference picker must never offer to instantiate a new record.");
		var PickerEditor = (UITypeEditor)Manager.GetEditor(typeof(UITypeEditor))!;
		Assert.That(PickerEditor, Is.Not.Null);
		var Result = PickerEditor.EditValue(null, new EditorService(Picker => Picker.AcceptSelection(Replacement)), Original);
		Assert.That(Result, Is.SameAs(Replacement));
		Manager.SetValue(null, Result);
		Assert.That(Editor.HasChanges, Is.True);
		Assert.That(Entity.Manager, Is.SameAs(Replacement));
		Editor.UndoChanges();
		Assert.That(Entity.Manager, Is.SameAs(Original));
		Assert.That(Editor.HasChanges, Is.False);
	}

	[Test]
	public void GridAutomaticallyBindsSelfReferencesAndColumnBindingOverridesTheDefault() => RunWithMessageLoop(async Owner => {
		var Entity = new Employee { Name = "Employee" };
		Entity.Manager = Entity;
		var Binding = CreateBinding(new[] { Entity });
		using var Crud = new VisualGrid();
		await Crud.SetDataSource(Binding.DataSource);
		Crud.GridBindings = Binding.GridBindings;
		using var AutomaticEditor = new VisualEntityEditor();
		ConfigureEditor(Crud, AutomaticEditor, Entity);
		Assert.That(AutomaticEditor.ReferenceBindings.Keys, Does.Contain(nameof(Employee.Manager)));
		Assert.That(AutomaticEditor.ReferenceBindings.Keys, Does.Not.Contain(nameof(Employee.Address)));

		Crud.GridBindings = new[] { ManagerColumn(Binding) };
		using var ExplicitEditor = new VisualEntityEditor();
		ConfigureEditor(Crud, ExplicitEditor, Entity);
		Assert.That(ExplicitEditor.ReferenceBindings[nameof(Employee.Manager)], Is.SameAs(Binding));
	});

	[Test]
	public void UnboundAddressStillExpandsAlongsideBoundManager() {
		var Entity = new Employee { Name = "Employee", Address = new Address { Street = "Original" } };
		using var Editor = new VisualEntityEditor();
		Editor.ReferenceBindings[nameof(Employee.Manager)] = CreateBinding(new[] { Entity });
		Editor.SetEntity(DataSourceCapabilities.Default, Entity, false);
		var Grid = Editor.Controls.OfType<PropertyGrid>().Single();
		var Properties = TypeDescriptor.GetProperties(Grid.SelectedObject!);
		Assert.That(Properties[nameof(Employee.Address)]!.Converter.GetPropertiesSupported(), Is.True);
		Assert.That(Properties[nameof(Employee.Manager)]!.Converter.GetPropertiesSupported(), Is.False);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void ClosingPickerWithoutSelectionKeepsCurrentIdentity(bool InitiallyNull) {
		var Original = InitiallyNull ? null : new Employee { Name = "Original" };
		var InlineEditor = new SourceGrid.Cells.Editors.VisualGridReference(typeof(Employee), CreateBinding(Array.Empty<Employee>()));
		using var Control = InlineEditor.Control;
		var Editor = Control.UITypeEditor;
		var Result = Editor.EditValue(null, new EditorService(Picker => {
			Assert.That(Picker.SelectedEntity, Is.SameAs(Original));
			Assert.That(Picker.HasSelection, Is.False);
		}), Original);
		Assert.That(Result, Is.SameAs(Original));
	}

	[Test]
	public void ClearReturnsNullAndRequiredBindingRejectsClear() {
		var Original = new Employee { Name = "Original" };
		var Binding = CreateBinding(new[] { Original });
		var InlineEditor = new SourceGrid.Cells.Editors.VisualGridReference(typeof(Employee), Binding);
		using var Control = InlineEditor.Control;
		var Editor = Control.UITypeEditor;
		Assert.That(Editor.EditValue(null, new EditorService(Picker => Picker.AcceptSelection(null)), Original), Is.Null);
		Binding.AllowNull = false;
		using var RequiredPicker = new VisualGridReferencePicker(Binding, Original);
		Assert.That(() => RequiredPicker.AcceptSelection(null), Throws.ArgumentException);
		Assert.That(RequiredPicker.SelectedEntity, Is.SameAs(Original));
	}

	[TestCase(DataSourceCapabilities.Default)]
	[TestCase(DataSourceCapabilities.CanRead)]
	public void PickerLoadsFullDatasourceWithOnlySupportedReadCapabilities(DataSourceCapabilities Capabilities) => RunWithMessageLoop(async Owner => {
		var Records = Enumerable.Range(0, 120).Select(Index => new Employee { Name = $"Employee {Index}" }).ToArray();
		var Source = new TestDataSource(Records) { SupportedCapabilities = Capabilities };
		var Columns = CreateColumns().Concat(new[] { new VisualGridColumn<Employee> { DisplayType = VisualGridCellDisplayType.EditCommand } });
		var Binding = new VisualGridReferenceBinding<Employee>(Source, Columns, Employee => Employee.Name);
		using var Picker = new VisualGridReferencePicker(Binding, Records[110]);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		Assert.That(Picker.LoadError, Is.Null);
		Assert.That(Source.ReadCount, Is.GreaterThan(0));
		Assert.That(Picker.Grid.Capabilities, Is.EqualTo(Capabilities & VisualGridReferenceBindingBase.ReadOnlyCapabilities));
		Assert.That(Picker.Grid.AllowCellEditing, Is.False);
		Assert.That(Picker.Grid.AutoPageSize, Is.True);
		Assert.That(Picker.Grid.RightClickForContextMenu, Is.False);
		Assert.That(Picker.Grid.GridBindings.Count(), Is.EqualTo(2));
		Assert.That(Picker.Grid.SelectedEntity, Is.SameAs(Records[110]), "A selected record outside the current page must remain the current value.");
		Assert.That(Picker.HasSelection, Is.False);
		Assert.That(FindControl<Button>(Picker, "_createButton").Visible, Is.False);
		Assert.That(FindControl<Button>(Picker, "_deleteButton").Visible, Is.False);
		var RowGrid = FindControl<Grid>(Picker, "_grid");
		Assert.That(RowGrid[1, 0].Editor.EnableEdit, Is.False);
		if (Capabilities.HasFlag(DataSourceCapabilities.CanPage)) {
			Assert.That(Picker.Grid.VisibleEntities.Count(), Is.InRange(1, 30));
			Assert.That(FindControl<Button>(Picker, "_lastPageButton").Visible, Is.True);
			FindControl<Button>(Picker, "_lastPageButton").PerformClick();
			await Picker.Grid.RefreshGrid();
			Assert.That(Picker.Grid.VisibleEntities.Last(), Is.SameAs(Records[119]));
		}
		var Closed = 0;
		Picker.SelectionAccepted += _ => Closed++;
		Picker.Grid.SelectedEntity = Records[119];
		Assert.That(Closed, Is.EqualTo(1), "Replacing a selected record must close only after the replacement is selected.");
		Assert.That(Picker.SelectedEntity, Is.SameAs(Records[119]));
	});

	[TestCase(false)]
	[TestCase(true)]
	public void InlineReferenceEditorPreservesValueAndNullWithoutTextConversion(bool InitiallyNull) {
		var Original = InitiallyNull ? null : new Employee { Name = "Original" };
		var Editor = new SourceGrid.Cells.Editors.VisualGridReference(typeof(Employee), CreateBinding(Array.Empty<Employee>()));
		using var Control = Editor.Control;
		Editor.SetEditValue(Original!);
		Assert.That(Editor.GetEditedValue(), Is.SameAs(Original));
		Assert.That(Control.TextBox.ReadOnly, Is.True);
		Assert.That(Control.UITypeEditor, Is.Not.Null);
	}

	[TestCase("select")]
	[TestCase("clear")]
	[TestCase("cancel")]
	public void NativeInlineDropdownSelectsClearsOrCancelsAndCommitsIdentity(string Action) => RunWithMessageLoop(async Owner => {
		var Original = new Employee { Name = "Original" };
		var Replacement = new Employee { Name = "Replacement" };
		var Entity = new Employee { Name = "Employee", Manager = Original };
		var Binding = CreateBinding(new[] { Original, Replacement });
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true, LeftClickToDeselect = true };
		Owner.Controls.Add(Crud);
		Crud.GridBindings = new[] { ManagerColumn(Binding) };
		await Crud.SetDataSource(new ListDataSource<Employee>(new ExtendedList<Employee>(new[] { Entity })));
		await Crud.RefreshGrid();
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(1, 0));
		var Handled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		using var SelectTimer = new System.Windows.Forms.Timer { Interval = 25 };
		SelectTimer.Tick += async (_, _) => {
			var Picker = FormsApplication.OpenForms.Cast<Form>().SelectMany(Descendants).OfType<VisualGridReferencePicker>().FirstOrDefault();
			if (Picker == null)
				return;
			SelectTimer.Stop();
			try {
				await Picker.LoadItemsAsync();
				Assert.That(Picker.LoadError, Is.Null);
				Assert.That(Context.IsEditing(), Is.True, "Opening the dropdown must not end inline editing before selection.");
				Assert.That(Picker.SelectedEntity, Is.SameAs(Original));
				if (Action == "cancel")
					Descendants(Picker).OfType<Button>().Single(Button => Button.Text == "Cancel").PerformClick();
				else
					Picker.AcceptSelection(Action == "clear" ? null : Replacement);
				Handled.TrySetResult();
			} catch (Exception Error) {
				Handled.TrySetException(Error);
				Picker.FindForm()?.Close();
			}
		};
		SelectTimer.Start();
		Crud.SelectedEntity = Entity;
		typeof(GridVirtual).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Grid, new object[] { new KeyEventArgs(Keys.F2) });
		Assert.That(Context.IsEditing(), Is.True);
		await Handled.Task;
		await Task.Delay(50);
		Assert.That(Context.IsEditing(), Is.False);
		Assert.That(Entity.Manager, Is.SameAs(Action == "cancel" ? Original : Action == "clear" ? null : Replacement));
	});

	[TestCase(false)]
	[TestCase(true)]
	public void NativePropertyGridDropdownReplacesSelfReferenceAndCancelRestoresOriginal(bool Cancel) => RunWithMessageLoop(async Owner => {
		var Entity = new Employee { Name = "Employee", Address = new Address { Street = "Original" } };
		Entity.Manager = Entity;
		var Replacement = new Employee { Name = "Replacement" };
		using var Editor = new VisualEntityEditor { Dock = DockStyle.Fill };
		Owner.Controls.Add(Editor);
		Editor.ReferenceBindings[nameof(Employee.Manager)] = CreateBinding(new[] { Entity, Replacement });
		Editor.SetEntity(DataSourceCapabilities.Default, Entity, false);
		var Grid = Editor.Controls.OfType<PropertyGrid>().Single();
		var Root = Grid.SelectedGridItem!;
		while (Root.Parent != null)
			Root = Root.Parent;
		Grid.SelectedGridItem = Root.GridItems.Cast<GridItem>().Single(Item => Item.PropertyDescriptor?.Name == nameof(Employee.Manager));
		var View = Grid.Controls.Cast<Control>().Single(Control => Control.GetType().Name == "PropertyGridView");
		var Handled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var PopupCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		using var SelectTimer = new System.Windows.Forms.Timer { Interval = 25 };
		SelectTimer.Tick += async (_, _) => {
			var Picker = FormsApplication.OpenForms.Cast<Form>().SelectMany(Descendants).OfType<VisualGridReferencePicker>().FirstOrDefault();
			if (Picker == null)
				return;
			SelectTimer.Stop();
			try {
				var Popup = Picker.FindForm()!;
				var PopupHandle = Popup.Handle;
				var Lifecycle = new List<string>();
				var SourceGrid = FindControl<Grid>(Picker, "_grid");
				void Trace(string Event) {
					var Foreground = Sphere10.Framework.Windows.WinAPI.USER32.GetForegroundWindow();
					Sphere10.Framework.Windows.WinAPI.USER32.GetWindowThreadProcessId(Foreground, out var Process);
					Lifecycle.Add($"{Event}: pid={Process}/{Environment.ProcessId}, fg={Foreground}, popup={PopupHandle}, active={Form.ActiveForm?.GetType().Name}, focus={string.Join(',', Descendants(Popup).Where(Control => Control.Focused).Select(Control => Control.GetType().Name))}, gridEnabled={SourceGrid.Enabled}, popupVisible={Popup.Visible}, disposed={Picker.IsDisposed}, completed={PopupCompleted.Task.IsCompleted}");
				}
				Popup.Deactivate += (_, _) => Trace("Deactivate");
				SourceGrid.EnabledChanged += (_, _) => Trace("Grid EnabledChanged");
				SourceGrid.GotFocus += (_, _) => Trace("Grid GotFocus");
				SourceGrid.LostFocus += (_, _) => Trace("Grid LostFocus");
				Trace("Before load");
				await Picker.LoadItemsAsync();
				Trace("After load");
				Assert.That(Picker.LoadError, Is.Null);
				Assert.That(PopupCompleted.Task.IsCompleted, Is.False, "The native popup must stay open until the scripted action." + Environment.NewLine + string.Join(Environment.NewLine, Lifecycle));
				Assert.That(Picker.IsDisposed, Is.False);
				Assert.That(Picker.Visible, Is.True);
				Assert.That(Picker.SelectedEntity, Is.SameAs(Entity));
				if (Cancel)
					Descendants(Picker).OfType<Button>().Single(Button => Button.Text == "Cancel").PerformClick();
				else
					Picker.Grid.SelectedEntity = Replacement;
				Assert.That(Picker.HasSelection, Is.EqualTo(!Cancel), "Selection must reach the picker before its native host commits the property.");
				Handled.TrySetResult();
			} catch (Exception Error) {
				Handled.TrySetException(Error);
				PopupCompleted.TrySetException(Error);
				Picker.FindForm()?.Close();
			}
		};
		SelectTimer.Start();
		View.BeginInvoke(new Action(() => {
			try {
				var Row = View.GetType().GetMethod("GetRowFromGridEntry", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(View, new object[] { Grid.SelectedGridItem! });
				View.GetType().GetMethod("PopupEditor", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(View, new[] { Row });
				PopupCompleted.TrySetResult();
			} catch (Exception Error) {
				Handled.TrySetException(Error);
				PopupCompleted.TrySetException(Error);
			}
		}));
		// Selection runs inside the native popup's nested message loop; its return commits the property.
		await Task.WhenAll(Handled.Task, PopupCompleted.Task).WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(Entity.Manager, Is.SameAs(Cancel ? Entity : Replacement));
		Assert.That(Editor.HasChanges, Is.EqualTo(!Cancel));
		Editor.UndoChanges();
		Assert.That(Entity.Manager, Is.SameAs(Entity));
	});
	[Test]
	public void ClosingPickerDuringReadDoesNotRestoreOrTouchDisposedControls() => RunWithMessageLoop(async Owner => {
		var Source = new DelayedDataSource();
		var Binding = new VisualGridReferenceBinding<Employee>(Source, CreateColumns());
		using var Picker = new VisualGridReferencePicker(Binding, null);
		Owner.Controls.Add(Picker);
		var Loading = Picker.LoadItemsAsync();
		await Source.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(Loading.IsCompleted, Is.False);
		Picker.Dispose();
		Source.ReadAllowed.TrySetResult();
		await Loading;
		Assert.That(Picker.LoadError, Is.Null);
		Assert.That(Picker.HasSelection, Is.False);
	});

	[TestCase(DataSourceCapabilities.CanCreate)]
	[TestCase(DataSourceCapabilities.CanUpdate)]
	[TestCase(DataSourceCapabilities.CanDelete)]
	[TestCase(DataSourceCapabilities.CanCreate | DataSourceCapabilities.CanUpdate | DataSourceCapabilities.CanDelete)]
	public void PickerOffersOnlyTheRecordCommandsItsBindingAllows(DataSourceCapabilities Commands) => RunWithMessageLoop(async Owner => {
		var Records = new[] { new Employee { Name = "First" }, new Employee { Name = "Second" } };
		var Binding = CreateBinding(Records);
		Binding.Capabilities = VisualGridReferenceBindingBase.ReadOnlyCapabilities | Commands;
		using var Picker = new VisualGridReferencePicker(Binding, Records[0]);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		Assert.That(Picker.LoadError, Is.Null);
		Assert.That(Picker.Grid.Capabilities, Is.EqualTo(Binding.Capabilities));
		Assert.That(FindControl<Button>(Picker, "_createButton").Visible, Is.EqualTo(Commands.HasFlag(DataSourceCapabilities.CanCreate)));
		var Columns = Picker.Grid.GridBindings.Select(Column => Column.DisplayType).ToArray();
		Assert.That(Columns.Count(Type => Type == VisualGridCellDisplayType.EditCommand), Is.EqualTo(Commands.HasFlag(DataSourceCapabilities.CanUpdate) ? 1 : 0));
		Assert.That(Columns.Count(Type => Type == VisualGridCellDisplayType.DeleteCommand), Is.EqualTo(Commands.HasFlag(DataSourceCapabilities.CanDelete) ? 1 : 0));
		Assert.That(Picker.Grid.AllowCellEditing, Is.False, "Records change through their editor, never in the picker's cells.");
		Assert.That(Picker.Grid.SelectedEntity, Is.SameAs(Records[0]));
		Assert.That(Picker.HasSelection, Is.False);
	});

	[Test]
	public void PickerOffersNoRecordCommandItsSourceCannotPerform() => RunWithMessageLoop(async Owner => {
		var Records = new[] { new Employee { Name = "First" } };
		var Source = new TestDataSource(Records) { SupportedCapabilities = VisualGridReferenceBindingBase.ReadOnlyCapabilities | DataSourceCapabilities.CanUpdate };
		var Binding = new VisualGridReferenceBinding<Employee>(Source, CreateColumns(), Employee => Employee.Name) {
			Capabilities = DataSourceCapabilities.Default
		};
		using var Picker = new VisualGridReferencePicker(Binding, null);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		Assert.That(Picker.LoadError, Is.Null);
		Assert.That(Picker.Grid.Capabilities, Is.EqualTo(Source.SupportedCapabilities));
		Assert.That(FindControl<Button>(Picker, "_createButton").Visible, Is.False);
		Assert.That(Picker.Grid.GridBindings.Select(Column => Column.DisplayType).Where(Type => Type is VisualGridCellDisplayType.EditCommand or VisualGridCellDisplayType.DeleteCommand),
			Is.EqualTo(new[] { VisualGridCellDisplayType.EditCommand }));
	});

	[Test]
	public void ABindingMustAlwaysReadItsRecords()
		=> Assert.That(() => CreateBinding(Array.Empty<Employee>()).Capabilities = DataSourceCapabilities.CanCreate, Throws.ArgumentException);

	[Test]
	public void EditingARecordInThePickerDoesNotChooseItAndItsRowCanStillBeChosen() => RunWithMessageLoop(async Owner => {
		var Current = new Employee { Name = "Current" };
		var Other = new Employee { Name = "Other" };
		var Binding = CreateBinding(new[] { Current, Other });
		Binding.Capabilities |= DataSourceCapabilities.CanUpdate;
		using var Picker = new VisualGridReferencePicker(Binding, Current);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		Assert.That(Picker.LoadError, Is.Null);
		var Accepted = 0;
		Picker.SelectionAccepted += _ => Accepted++;
		var Updated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		Picker.Grid.EntityUpdated += (_, _) => Updated.TrySetResult();
		var Rows = FindControl<Grid>(Picker, "_grid");
		var OtherRow = RowOf(Picker.Grid, Rows, Other);
		var Saved = WhenOpen<VisualEntityEditorDialog>(Dialog => {
			SetName(Dialog, "Renamed");
			FindControl<Button>(Dialog, "_saveButton").PerformClick();
		});
		Click(Rows, new Position(OtherRow, ColumnOf(Picker.Grid, VisualGridCellDisplayType.EditCommand)));
		await Saved.WaitAsync(TimeSpan.FromSeconds(5));
		await Updated.Task.WaitAsync(TimeSpan.FromSeconds(5));
		await Task.Delay(100);
		Assert.That(Other.Name, Is.EqualTo("Renamed"));
		Assert.That(Accepted, Is.Zero, "A record's Edit command must not choose the record.");
		Assert.That(Picker.HasSelection, Is.False);
		Assert.That(Picker.SelectedEntity, Is.SameAs(Current));
		Assert.That(Picker.Grid.SelectedEntity, Is.SameAs(Current), "The highlight must return to the current reference after a command.");
		Click(Rows, new Position(RowOf(Picker.Grid, Rows, Other), 0));
		Assert.That(Accepted, Is.EqualTo(1), "The row of an edited record must still be chosen by a click.");
		Assert.That(Picker.SelectedEntity, Is.SameAs(Other));
	});

	// A double click chooses, as a click does. On the highlighted current reference, which a click cannot choose again, it keeps the reference
	[Test]
	public void ADoubleClickChoosesTheRecordAndNeverOpensIt() => RunWithMessageLoop(async Owner => {
		var Current = new Employee { Name = "Current" };
		var Other = new Employee { Name = "Other" };
		var Binding = CreateBinding(new[] { Current, Other });
		Binding.Capabilities |= DataSourceCapabilities.CanUpdate;
		using var Picker = new VisualGridReferencePicker(Binding, Current);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		Assert.That(Picker.LoadError, Is.Null);
		var Accepted = 0;
		Picker.SelectionAccepted += _ => Accepted++;
		var Rows = FindControl<Grid>(Picker, "_grid");
		VisualEntityEditorDialog[] OpenEditors() => FormsApplication.OpenForms.OfType<VisualEntityEditorDialog>().Where(Dialog => Dialog.Visible).ToArray();

		// Beside the rows, on the column headings, nothing is chosen and nothing opens
		DoubleClick(Rows, new Position(0, 0));
		await Task.Delay(250);
		Assert.That(OpenEditors(), Is.Empty, "A double click on the headings must not open the current reference.");
		Assert.That(Accepted, Is.Zero);
		// The press on a heading sorted the records
		await Picker.Grid.RefreshCompletion.WaitAsync(TimeSpan.FromSeconds(5));

		// On the current reference
		var CurrentRow = new Position(RowOf(Picker.Grid, Rows, Current), 0);
		Click(Rows, CurrentRow);
		Assert.That(Accepted, Is.Zero, "A click on the highlighted reference changes nothing.");
		DoubleClick(Rows, CurrentRow);
		await Task.Delay(250);
		Assert.That(OpenEditors(), Is.Empty, "Choosing a record must not open it.");
		Assert.That(Accepted, Is.EqualTo(1));
		Assert.That(Picker.HasSelection, Is.True);
		Assert.That(Picker.SelectedEntity, Is.SameAs(Current));

		// On another record the first click already chose it, and the second click of the pair chooses nothing more
		using var Second = new VisualGridReferencePicker(Binding, Current);
		Owner.Controls.Add(Second);
		await Second.LoadItemsAsync();
		var SecondAccepted = 0;
		Second.SelectionAccepted += _ => SecondAccepted++;
		var SecondRows = FindControl<Grid>(Second, "_grid");
		var OtherRow = new Position(RowOf(Second.Grid, SecondRows, Other), 0);
		Click(SecondRows, OtherRow);
		DoubleClick(SecondRows, OtherRow);
		await Task.Delay(250);
		Assert.That(OpenEditors(), Is.Empty);
		Assert.That(SecondAccepted, Is.EqualTo(1));
		Assert.That(Second.SelectedEntity, Is.SameAs(Other));
	});

	// The record dialog uses the grid's default editor, or the binding's own, which may be an editor of any object
	[TestCase(null)]
	[TestCase(typeof(PlainRecordEditor))]
	public void ARecordCreatedInThePickerBecomesTheReference(Type EditorType) => RunWithMessageLoop(async Owner => {
		var Current = new Employee { Name = "Current" };
		var Source = new TestDataSource(new[] { Current });
		var Binding = new VisualGridReferenceBinding<Employee>(Source, CreateColumns(), Employee => Employee.Name);
		Binding.Capabilities |= DataSourceCapabilities.CanCreate;
		Binding.EntityEditorType = EditorType;
		using var Picker = new VisualGridReferencePicker(Binding, Current);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		Assert.That(Picker.LoadError, Is.Null);
		var Accepted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		Picker.SelectionAccepted += _ => Accepted.TrySetResult();
		var Saved = WhenOpen<VisualEntityEditorDialog>(Dialog => {
			SetName(Dialog, "Created");
			FindControl<Button>(Dialog, "_saveButton").PerformClick();
		});
		FindControl<Button>(Picker, "_createButton").PerformClick();
		await Saved.WaitAsync(TimeSpan.FromSeconds(5));
		await WhenClosed<VisualEntityEditorDialog>();
		await Accepted.Task.WaitAsync(TimeSpan.FromSeconds(5));
		Assert.That(Picker.HasSelection, Is.True);
		Assert.That((Picker.SelectedEntity as Employee)?.Name, Is.EqualTo("Created"));
		Assert.That(Source.ReadRange(string.Empty, int.MaxValue, 0, null, SortDirection.Ascending).Items, Does.Contain(Picker.SelectedEntity));
	});

	[Test]
	public void ARecordDialogClosedWithoutSavingLeavesTheReferenceUnchosen() => RunWithMessageLoop(async Owner => {
		var Current = new Employee { Name = "Current" };
		var Binding = CreateBinding(new[] { Current });
		Binding.Capabilities |= DataSourceCapabilities.CanCreate;
		using var Picker = new VisualGridReferencePicker(Binding, Current);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		var Closed = WhenOpen<VisualEntityEditorDialog>(Dialog => FindControl<Button>(Dialog, "_cancelButton").PerformClick());
		FindControl<Button>(Picker, "_createButton").PerformClick();
		await Closed.WaitAsync(TimeSpan.FromSeconds(5));
		await Task.Delay(200);
		Assert.That(Picker.HasSelection, Is.False);
		Assert.That(Picker.SelectedEntity, Is.SameAs(Current));
		Assert.That(Picker.Grid.VisibleEntities, Is.EqualTo(new[] { Current }));
	});

	[TestCase(true)]
	[TestCase(false)]
	public void DeletingTheCurrentReferenceInThePickerClearsItWhereItCanBeCleared(bool AllowNull) => RunWithMessageLoop(async Owner => {
		var Current = new Employee { Name = "Current" };
		var Other = new Employee { Name = "Other" };
		var Source = new TestDataSource(new[] { Current, Other });
		var Binding = new VisualGridReferenceBinding<Employee>(Source, CreateColumns(), Employee => Employee.Name) { AllowNull = AllowNull };
		Binding.Capabilities |= DataSourceCapabilities.CanDelete;
		using var Picker = new VisualGridReferencePicker(Binding, Current);
		Owner.Controls.Add(Picker);
		await Picker.LoadItemsAsync();
		Assert.That(Picker.LoadError, Is.Null);
		var Rows = FindControl<Grid>(Picker, "_grid");
		var DeleteColumn = ColumnOf(Picker.Grid, VisualGridCellDisplayType.DeleteCommand);

		// Another record goes without touching the reference
		var Deleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		Picker.Grid.EntityDeleted += (_, _) => Deleted.TrySetResult();
		var Confirmed = WhenOpen<DialogEx>(Dialog => Descendants(Dialog).OfType<Button>().Single(Button => Button.Text == "&Yes").PerformClick());
		Click(Rows, new Position(RowOf(Picker.Grid, Rows, Other), DeleteColumn));
		await Confirmed.WaitAsync(TimeSpan.FromSeconds(5));
		await Deleted.Task.WaitAsync(TimeSpan.FromSeconds(5));
		await Task.Delay(100);
		Assert.That(Picker.HasSelection, Is.False, "A record's Delete command must not choose the record.");
		Assert.That(Picker.Grid.VisibleEntities, Is.EqualTo(new[] { Current }));

		// The current reference goes, and the reference with it where it may be empty
		Deleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		Confirmed = WhenOpen<DialogEx>(Dialog => Descendants(Dialog).OfType<Button>().Single(Button => Button.Text == "&Yes").PerformClick());
		Click(Rows, new Position(RowOf(Picker.Grid, Rows, Current), DeleteColumn));
		await Confirmed.WaitAsync(TimeSpan.FromSeconds(5));
		await Deleted.Task.WaitAsync(TimeSpan.FromSeconds(5));
		await Task.Delay(100);
		Assert.That(Source.ReadRange(string.Empty, int.MaxValue, 0, null, SortDirection.Ascending).Items, Is.Empty);
		Assert.That(Picker.HasSelection, Is.EqualTo(AllowNull));
		Assert.That(Picker.SelectedEntity, AllowNull ? Is.Null : Is.SameAs(Current));
	});

	[Test]
	public void NativeInlineDropdownStaysOpenWhileARecordIsCreatedAndCommitsIt() => RunWithMessageLoop(async Owner => {
		var Original = new Employee { Name = "Original" };
		var Entity = new Employee { Name = "Employee", Manager = Original };
		var Binding = CreateBinding(new[] { Original });
		Binding.Capabilities |= DataSourceCapabilities.CanCreate;
		using var Crud = new VisualGrid { Dock = DockStyle.Fill, AllowCellEditing = true, LeftClickToDeselect = true };
		Owner.Controls.Add(Crud);
		Crud.GridBindings = new[] { ManagerColumn(Binding) };
		await Crud.SetDataSource(new ListDataSource<Employee>(new ExtendedList<Employee>(new[] { Entity })));
		await Crud.RefreshGrid();
		var Grid = FindControl<Grid>(Crud, "_grid");
		var Context = new CellContext(Grid, new Position(1, 0));
		var Handled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		using var SelectTimer = new System.Windows.Forms.Timer { Interval = 25 };
		SelectTimer.Tick += async (_, _) => {
			var Picker = FormsApplication.OpenForms.Cast<Form>().SelectMany(Descendants).OfType<VisualGridReferencePicker>().FirstOrDefault();
			if (Picker == null)
				return;
			SelectTimer.Stop();
			try {
				await Picker.LoadItemsAsync();
				Assert.That(Picker.LoadError, Is.Null);
				var Popup = Picker.FindForm()!;
				var Saved = WhenOpen<VisualEntityEditorDialog>(Dialog => {
					Assert.That(Popup.Visible, Is.True, "The dropdown must stay open while a record dialog it opened is shown.");
					Assert.That(Picker.IsDisposed, Is.False);
					Assert.That(Context.IsEditing(), Is.True, "A record dialog must not end the cell's edit.");
					SetName(Dialog, "Created");
					FindControl<Button>(Dialog, "_saveButton").PerformClick();
				});
				FindControl<Button>(Picker, "_createButton").PerformClick();
				await Saved.WaitAsync(TimeSpan.FromSeconds(5));
				Handled.TrySetResult();
			} catch (Exception Error) {
				Handled.TrySetException(Error);
				Picker.FindForm()?.Close();
			}
		};
		SelectTimer.Start();
		Crud.SelectedEntity = Entity;
		typeof(GridVirtual).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Grid, new object[] { new KeyEventArgs(Keys.F2) });
		Assert.That(Context.IsEditing(), Is.True);
		await Handled.Task;
		await WaitUntil(() => !Context.IsEditing());
		Assert.That(Entity.Manager?.Name, Is.EqualTo("Created"), "The created record must be committed to the cell as its reference.");
		Assert.That(Entity.Manager, Is.Not.SameAs(Original));
	});

	[Test]
	public void NativePropertyGridDropdownStaysOpenWhileARecordIsCreatedAndCommitsIt() => RunWithMessageLoop(async Owner => {
		var Original = new Employee { Name = "Original" };
		var Entity = new Employee { Name = "Employee", Manager = Original };
		var Binding = CreateBinding(new[] { Original });
		Binding.Capabilities |= DataSourceCapabilities.CanCreate;
		using var Editor = new VisualEntityEditor { Dock = DockStyle.Fill };
		Owner.Controls.Add(Editor);
		Editor.ReferenceBindings[nameof(Employee.Manager)] = Binding;
		Editor.SetEntity(DataSourceCapabilities.Default, Entity, false);
		var Grid = Editor.Controls.OfType<PropertyGrid>().Single();
		var Root = Grid.SelectedGridItem!;
		while (Root.Parent != null)
			Root = Root.Parent;
		Grid.SelectedGridItem = Root.GridItems.Cast<GridItem>().Single(Item => Item.PropertyDescriptor?.Name == nameof(Employee.Manager));
		var View = Grid.Controls.Cast<Control>().Single(Control => Control.GetType().Name == "PropertyGridView");
		var Handled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var PopupCompleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		using var SelectTimer = new System.Windows.Forms.Timer { Interval = 25 };
		SelectTimer.Tick += async (_, _) => {
			var Picker = FormsApplication.OpenForms.Cast<Form>().SelectMany(Descendants).OfType<VisualGridReferencePicker>().FirstOrDefault();
			if (Picker == null)
				return;
			SelectTimer.Stop();
			try {
				await Picker.LoadItemsAsync();
				Assert.That(Picker.LoadError, Is.Null);
				var Popup = Picker.FindForm()!;
				var Saved = WhenOpen<VisualEntityEditorDialog>(Dialog => {
					Assert.That(Popup.Visible, Is.True, "The dropdown must stay open while a record dialog it opened is shown.");
					Assert.That(PopupCompleted.Task.IsCompleted, Is.False);
					Assert.That(Picker.IsDisposed, Is.False);
					SetName(Dialog, "Created");
					FindControl<Button>(Dialog, "_saveButton").PerformClick();
				});
				FindControl<Button>(Picker, "_createButton").PerformClick();
				await Saved.WaitAsync(TimeSpan.FromSeconds(5));
				Handled.TrySetResult();
			} catch (Exception Error) {
				Handled.TrySetException(Error);
				PopupCompleted.TrySetException(Error);
				Picker.FindForm()?.Close();
			}
		};
		SelectTimer.Start();
		View.BeginInvoke(new Action(() => {
			try {
				var Row = View.GetType().GetMethod("GetRowFromGridEntry", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(View, new object[] { Grid.SelectedGridItem! });
				View.GetType().GetMethod("PopupEditor", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(View, new[] { Row });
				PopupCompleted.TrySetResult();
			} catch (Exception Error) {
				Handled.TrySetException(Error);
				PopupCompleted.TrySetException(Error);
			}
		}));
		try {
			await Task.WhenAll(Handled.Task, PopupCompleted.Task).WaitAsync(TimeSpan.FromSeconds(10));
		} catch (TimeoutException) {
			Assert.Fail($"The dropdown did not finish: scripted={Handled.Task.Status}, popup={PopupCompleted.Task.Status}. Windows: " + string.Join(" || ", FormsApplication.OpenForms.Cast<Form>()
				.Select(Form => $"{Form.GetType().Name} '{Form.Text}' visible={Form.Visible} enabled={Form.Enabled}: " + string.Join(" | ", Descendants(Form).Where(Control => Control is Button or Label && Control.Text.Length > 0).Select(Control => $"'{Control.Text}'")))));
		}
		Assert.That(Entity.Manager?.Name, Is.EqualTo("Created"), "The created record must be committed to the property as its reference.");
		Assert.That(Editor.HasChanges, Is.True);
	});

	/// <summary>An editor of any object, as a product derives from the standard property editor.</summary>
	public sealed class PlainRecordEditor : VisualEntityEditor {
	}

	// The polls of WhenOpen that still wait for their dialog. A test and its polls run on one thread
	private static readonly List<System.Windows.Forms.Timer> Polls = new();

	private static VisualGridReferenceBinding<Employee> CreateBinding(Employee[] Records) => new(new TestDataSource(Records), CreateColumns(), Employee => Employee.Name);

	private static IVisualGridColumn[] CreateColumns() => new IVisualGridColumn[] {
		new VisualGridColumn<Employee> { ColumnName = "Name", DataType = typeof(string), SortName = "Name", CanEditCell = true, PropertyValue = Employee => Employee.Name },
		new VisualGridColumn<Employee> { ColumnName = "Manager", DataType = typeof(string), PropertyValue = Employee => Employee.Manager?.Name ?? "(none)" }
	};

	private static VisualGridColumn<Employee> ManagerColumn(VisualGridReferenceBindingBase Binding) => new() {
		ColumnName = "Manager", PropertyName = nameof(Employee.Manager), DataType = typeof(Employee), DisplayType = VisualGridCellDisplayType.DropDownList,
		ReferenceBinding = Binding, PropertyValue = Employee => Employee.Manager!, SetPropertyValue = (Employee, Value) => Employee.Manager = (Employee?)Value,
		CanEditCell = true, ExpandsToFit = true
	};

	private static void ConfigureEditor(VisualGrid Crud, VisualEntityEditor Editor, object Entity) =>
		typeof(VisualGrid).GetMethod("ConfigureReferenceBindings", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Crud, new[] { Editor, Entity });

	private static T FindControl<T>(Control Parent, string Name) where T : Control => (T)Parent.Controls.Find(Name, true).Single();

	// What a left click on a cell does, without the desktop pointer: the grid's mouse handlers and the cell's click
	private static void Click(Grid Rows, Position Cell) {
		var Bounds = Rows.PositionToRectangle(Cell);
		var Args = new MouseEventArgs(MouseButtons.Left, 1, Bounds.Left + Bounds.Width / 2, Bounds.Top + Bounds.Height / 2, 0);
		void Raise(string Method) => typeof(GridVirtual).GetMethod(Method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Rows, new object[] { Args });
		Raise("OnMouseDown");
		Rows.Controller.OnClick(new CellContext(Rows, Cell), Args);
		Raise("OnMouseUp");
	}

	// The second click of a double click on a cell, without the desktop pointer. The first is Click
	private static void DoubleClick(Grid Rows, Position Cell) {
		var Bounds = Rows.PositionToRectangle(Cell);
		var Args = new MouseEventArgs(MouseButtons.Left, 2, Bounds.Left + Bounds.Width / 2, Bounds.Top + Bounds.Height / 2, 0);
		void Raise(Type Owner, string Method) => Owner.GetMethod(Method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Rows, new object[] { Args });
		Raise(typeof(GridVirtual), "OnMouseDown");
		Raise(typeof(Control), "OnMouseDoubleClick");
		Raise(typeof(GridVirtual), "OnMouseUp");
	}

	private static int ColumnOf(VisualGrid Grid, VisualGridCellDisplayType DisplayType) {
		var Column = Array.FindIndex(Grid.GridBindings.ToArray(), Column => Column.DisplayType == DisplayType);
		Assert.That(Column, Is.GreaterThanOrEqualTo(0), $"The picker has no {DisplayType} column.");
		return Column;
	}

	private static int RowOf(VisualGrid Grid, Grid Rows, Employee Record) {
		var Row = Array.IndexOf(Grid.VisibleEntities, Record);
		Assert.That(Row, Is.GreaterThanOrEqualTo(0), $"{Record.Name} is not on the picker's page.");
		Assert.That(Rows[Row + 1, 0].DisplayText, Is.EqualTo(Record.Name));
		return Row + 1;
	}

	private static void SetName(VisualEntityEditorDialog Dialog, string Name) {
		var Properties = Descendants(Dialog).OfType<PropertyGrid>().Single();
		var Root = Properties.SelectedGridItem!;
		while (Root.Parent != null)
			Root = Root.Parent;
		var Item = Root.GridItems.Cast<GridItem>().Single(Item => Item.PropertyDescriptor?.Name == nameof(Employee.Name));
		Item.PropertyDescriptor!.SetValue(Properties.SelectedObject, Name);
	}

	// Answers the next dialog of a type once it is on screen, from inside the modal loop that shows it
	private static Task WhenOpen<TForm>(Action<TForm> Answer) where TForm : Form {
		var Handled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var Poll = new System.Windows.Forms.Timer { Interval = 25 };
		Polls.Add(Poll);
		Poll.Tick += (_, _) => {
			var Dialog = FormsApplication.OpenForms.OfType<TForm>().FirstOrDefault(Form => Form.Visible);
			if (Dialog == null)
				return;
			Polls.Remove(Poll);
			Poll.Stop();
			Poll.Dispose();
			try {
				Answer(Dialog);
				Handled.TrySetResult();
			} catch (Exception Error) {
				Handled.TrySetException(Error);
				Dialog.Close();
			}
		};
		Poll.Start();
		return Handled.Task;
	}

	// Waits for a dialog to go, and says what it shows when it stays
	private static async Task WhenClosed<TForm>() where TForm : Form {
		TForm? Open() => FormsApplication.OpenForms.OfType<TForm>().FirstOrDefault(Form => Form.Visible);
		for (var Attempt = 0; Attempt < 200 && Open() != null; Attempt++)
			await Task.Delay(25);
		var Dialog = Open();
		Assert.That(Dialog, Is.Null, () => $"{typeof(TForm).Name} is still open. Windows: " + string.Join(" || ", FormsApplication.OpenForms.Cast<Form>().Where(Form => Form.Visible)
			.Select(Form => $"{Form.GetType().Name} '{Form.Text}': " + string.Join(" | ", Descendants(Form).Where(Control => Control is Button or TextBoxBase or Label && Control.Text.Length > 0)
				.Select(Control => $"{Control.GetType().Name} '{Control.Text}'")))));
	}

	private static async Task WaitUntil(Func<bool> Condition) {
		for (var Attempt = 0; Attempt < 200 && !Condition(); Attempt++)
			await Task.Delay(25);
		Assert.That(Condition(), Is.True, "The awaited state was not reached in 5 seconds.");
	}

	private static IEnumerable<Control> Descendants(Control Parent) => Parent.Controls.Cast<Control>().SelectMany(Child => new[] { Child }.Concat(Descendants(Child)));

	private static void RunWithMessageLoop(Func<Form, Task> Test) {
		Exception? Failure = null;
		var Completed = false;
		var Finished = false;
		var PreviousContext = SynchronizationContext.Current;
		using var UiContext = new WindowsFormsSynchronizationContext();
		using var RestoreContext = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(PreviousContext));
		SynchronizationContext.SetSynchronizationContext(UiContext);
		using var Owner = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-20000, -20000), ClientSize = new Size(1000, 600) };
		using var Watchdog = new System.Windows.Forms.Timer { Interval = 15000 };
		void Finish() {
			if (Finished)
				return;
			Finished = true;
			Watchdog.Stop();
			// A dialog a test waited for and never saw is no longer waited for, or its answer would meet a later test's dialog
			foreach (var Poll in Polls.ToArray())
				Poll.Dispose();
			Polls.Clear();
			using var CloseOwner = Tools.Scope.ExecuteOnDispose(Owner.Close);
			foreach (var Dialog in Enumerable.Reverse(Owner.OwnedForms).ToArray())
				Dialog.Dispose();
			// Closing this plain owner also disposes its PropertyGrid/inline editors and their native popup holders.
		}
		Watchdog.Tick += (_, _) => {
			Failure = new AssertionException("The CRUD reference picker test timed out. Forms: " + string.Join(", ", FormsApplication.OpenForms.Cast<Form>().Select(Form => $"{Form.GetType().Name} ({Form.Text}): {string.Join(", ", Descendants(Form).Select(Control => Control.GetType().Name))}")));
			Finish();
		};
		Owner.Shown += async (_, _) => {
			using var FinishScope = Tools.Scope.ExecuteOnDispose(Finish);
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
		Assert.That(Completed, Is.True, "The message loop must execute and complete the test body.");
	}

	public class Employee {
		private Address? _address;
		public string Name { get; set; } = "";
		public Employee? Manager { get; set; }
		[Browsable(false)]
		public bool ThrowOnAddressRead { get; set; }
		public Address? Address {
			get {
				Guard.Ensure(!ThrowOnAddressRead, "The picker must not traverse referenced entities.");
				return _address;
			}
			set => _address = value;
		}
		public override string ToString() => Name;
	}

	public class Address {
		public string? Street { get; set; }
	}

	private sealed class TestDataSource : ListDataSource<Employee> {
		public TestDataSource(Employee[] Records)
			: base(Growable(Records)) {
		}
		// A list made from an array cannot grow, and a picker that creates records adds to it
		private static ExtendedList<Employee> Growable(Employee[] Records) {
			var List = new ExtendedList<Employee>();
			List.AddRange(Records);
			return List;
		}
		public DataSourceCapabilities SupportedCapabilities { get; set; } = DataSourceCapabilities.Default;
		public int ReadCount { get; private set; }
		public override DataSourceCapabilities Capabilities => SupportedCapabilities;
		public override DataSourceItems<Employee> ReadRange(string SearchTerm, int PageLength, int Page, string SortProperty, SortDirection SortDirection) {
			ReadCount++;
			return base.ReadRange(SearchTerm, PageLength, Page, SortProperty, SortDirection);
		}
	}

	private sealed class DelayedDataSource : ListDataSource<Employee> {
		public DelayedDataSource()
			: base(new ExtendedList<Employee>(new[] { new Employee { Name = "Loaded" } })) {
		}
		public TaskCompletionSource ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
		public TaskCompletionSource ReadAllowed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
		public override async Task<DataSourceItems<Employee>> ReadRangeAsync(string SearchTerm, int PageLength, int Page, string SortProperty, SortDirection SortDirection) {
			ReadStarted.TrySetResult();
			await ReadAllowed.Task;
			return ReadRange(SearchTerm, PageLength, Page, SortProperty, SortDirection);
		}
	}
	private sealed class EditorService(Action<VisualGridReferencePicker> Action) : IServiceProvider, IWindowsFormsEditorService {
		public object? GetService(Type ServiceType) => ServiceType == typeof(IWindowsFormsEditorService) ? this : null;
		public void CloseDropDown() {
		}
		public void DropDownControl(Control Control) => Action((VisualGridReferencePicker)Control);
		public DialogResult ShowDialog(Form Dialog) => DialogResult.Cancel;
	}
}

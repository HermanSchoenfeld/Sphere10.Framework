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
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Windows.Forms.SourceGrid;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>Exercises native header-menu attachment, targeting and component ownership without desktop pointer changes.</summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class VisualGridConfigurationContextMenuTests {

	[Test]
	public void DesignerAttachmentKeepsTheSupplyingContainerAsTheMenuOwner() {
		using var container = new Container();
		var menu = new VisualGridConfigurationContextMenu(container);
		using var grid = new VisualGrid { HeaderContextMenuStrip = menu };
		var property = TypeDescriptor.GetProperties(grid)[nameof(VisualGrid.HeaderContextMenuStrip)];
		Assert.That(property.PropertyType, Is.EqualTo(typeof(ContextMenuStrip)));
		Assert.That(property.SerializationVisibility, Is.EqualTo(DesignerSerializationVisibility.Visible));
		Assert.That(((DefaultValueAttribute)property.Attributes[typeof(DefaultValueAttribute)]).Value, Is.Null);
		Assert.That(container.Components.Cast<IComponent>(), Does.Contain(menu));
		Assert.That(menu.Items.Cast<ToolStripItem>().Select(item => item.Name), Is.EqualTo(new[] {
			"_columnsMenuItem", "_columnsSeparator", "_saveConfigurationMenuItem", "_restoreDefaultsMenuItem"
		}));
		Assert.That(menu.Items.Cast<ToolStripItem>().Select(item => item.Text), Is.EqualTo(new[] {
			"Columns...", "", "Save configuration", "Restore defaults"
		}));
		var items = TypeDescriptor.GetProperties(menu)[nameof(VisualGridConfigurationContextMenu.Items)];
		Assert.That(items.SerializationVisibility, Is.EqualTo(DesignerSerializationVisibility.Hidden));
		Assert.That(items.IsBrowsable, Is.False);
		Assert.That(items.ShouldSerializeValue(menu), Is.False);

		var restorePolicy = TypeDescriptor.GetProperties(menu)[nameof(VisualGridConfigurationContextMenu.DefaultsRestorePolicy)];
		Assert.That(restorePolicy.IsBrowsable, Is.True);
		Assert.That(restorePolicy.ShouldSerializeValue(menu), Is.False);
		menu.DefaultsRestorePolicy = VisualGridDefaultsRestorePolicy.RestoreAndSave;
		Assert.That(restorePolicy.ShouldSerializeValue(menu), Is.True, "The designer must retain a configured persistence policy.");

		grid.Dispose();
		Assert.That(menu.IsDisposed, Is.False, "The grid borrows the supplied native component.");
		container.Dispose();
		Assert.That(menu.IsDisposed, Is.True);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void OnlyAHeaderRightClickOpensTheConfiguredMenuAndRowsKeepTheirOwnCommands(bool rowCommands) {
		RunWithMessageLoop(async owner => {
			using var menu = new ContextMenuStrip();
			menu.Items.Add("Custom header command");
			using var grid = new VisualGrid {
				Dock = DockStyle.Fill,
				HeaderContextMenuStrip = menu,
				RightClickForContextMenu = rowCommands
			};
			owner.Controls.Add(grid);
			await BindAsync(grid, "Row");
			var native = FindNativeGrid(grid);
			var opened = 0;
			menu.Opening += (_, _) => opened++;
			native.Selection.SelectRow(2, true);
			var previousSelection = grid.SelectedEntity;

			// A header menu never changes the committed row selection or depends on the row-menu option.
			Click(native, Center(native, new Position(0, 0)), MouseButtons.Right);
			Assert.That(menu.Visible, Is.True);
			Assert.That(menu.SourceControl, Is.SameAs(grid));
			Assert.That(grid.SelectedEntity, Is.SameAs(previousSelection));
			Assert.That(opened, Is.EqualTo(1));
			menu.Close();
			Click(native, Center(native, new Position(0, 0)), MouseButtons.Left);
			Assert.That(menu.Visible, Is.False);
			Assert.That(opened, Is.EqualTo(1));
			await grid.RefreshGrid();

			// The existing body-row path still opens only its independently enabled CRUD menu.
			Click(native, Center(native, new Position(1, 0)), MouseButtons.Right);
			var rowMenu = (ContextMenuStrip)typeof(VisualGrid).GetField("_selectionContextMenuStrip", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(grid);
			Assert.That(rowMenu.Visible, Is.EqualTo(rowCommands));
			Assert.That(menu.Visible, Is.False);
			Assert.That(opened, Is.EqualTo(1));
			rowMenu.Close();

			var blank = new Point(5, native.ClientRectangle.Bottom - 4);
			Assert.That(native.PositionAtPoint(blank).IsEmpty(), Is.True);
			Click(native, blank, MouseButtons.Right);
			Assert.That(menu.Visible, Is.False);
			Assert.That(opened, Is.EqualTo(1));
		});
	}

	[Test]
	public void OneNativeMenuUsesTheHeaderOfItsCurrentSourceGrid() {
		RunWithMessageLoop(async owner => {
			using var menu = new ContextMenuStrip();
			menu.Items.Add("Shared header command");
			using var first = new VisualGrid { Dock = DockStyle.Left, Width = 400, HeaderContextMenuStrip = menu };
			using var second = new VisualGrid { Dock = DockStyle.Fill, HeaderContextMenuStrip = menu };
			owner.Controls.Add(second);
			owner.Controls.Add(first);
			await BindAsync(first, "First");
			await BindAsync(second, "Second");
			var firstNative = FindNativeGrid(first);
			var secondNative = FindNativeGrid(second);

			Click(firstNative, Center(firstNative, new Position(0, 0)), MouseButtons.Right);
			Assert.That(menu.Visible, Is.True);
			Assert.That(menu.SourceControl, Is.SameAs(first));
			menu.Close();
			Click(secondNative, Center(secondNative, new Position(0, 0)), MouseButtons.Right);
			Assert.That(menu.Visible, Is.True);
			Assert.That(menu.SourceControl, Is.SameAs(second));
			menu.Close();
		});
	}

	[Test]
	public void DefaultCommandsDoNotOpenForAnUnboundTarget() {
		RunWithMessageLoop(async owner => {
			using var menu = new VisualGridConfigurationContextMenu();
			using var grid = new VisualGrid { Dock = DockStyle.Fill, HeaderContextMenuStrip = menu };
			owner.Controls.Add(grid);
			await BindAsync(grid, "Unbound");
			var native = FindNativeGrid(grid);
			Click(native, Center(native, new Position(0, 0)), MouseButtons.Right);
			Assert.That(menu.SourceControl, Is.SameAs(grid));
			Assert.That(menu.Visible, Is.False);
			Assert.That(menu.Items.Cast<ToolStripItem>().All(item => !item.Enabled), Is.True);
		});
	}

	[Test]
	public void TheColumnsCommandIsOffByDefaultAndTheDesignerKeepsItsChoice() {
		using var grid = new VisualGrid();
		var property = TypeDescriptor.GetProperties(grid)[nameof(VisualGrid.EnableColumnsCommand)];
		Assert.That(grid.EnableColumnsCommand, Is.False);
		Assert.That(property.IsBrowsable, Is.True);
		Assert.That(property.ShouldSerializeValue(grid), Is.False);
		grid.EnableColumnsCommand = true;
		Assert.That(property.ShouldSerializeValue(grid), Is.True);
	}

	[TestCase(false)]
	[TestCase(true)]
	public void WithoutTheColumnsCommandNoRightClickOffersColumns(bool headerMenu) {
		RunWithMessageLoop(async owner => {
			using var menu = new VisualGridConfigurationContextMenu();
			using var grid = new VisualGrid { Dock = DockStyle.Fill, HeaderContextMenuStrip = headerMenu ? menu : null };
			owner.Controls.Add(grid);
			await BindAsync(grid, "Off");
			var native = FindNativeGrid(grid);
			var columnsMenu = GetField<ContextMenuStrip>(grid, "_columnsMenu");
			foreach (var point in new[] { Center(native, new Position(0, 0)), Center(native, new Position(1, 0)), new Point(5, native.ClientRectangle.Bottom - 4) }) {
				Click(native, point, MouseButtons.Right);
				Assert.That(columnsMenu.Visible, Is.False);
				Assert.That(menu.Visible, Is.False, "An unbound grid has nothing for the configuration menu to offer.");
			}
		});
	}

	[Test]
	public void TheHeaderConfigurationMenuOffersColumnsForAGridThatEnablesIt() {
		RunWithMessageLoop(async owner => {
			using var menu = new VisualGridConfigurationContextMenu();
			using var grid = new VisualGrid { Dock = DockStyle.Fill, HeaderContextMenuStrip = menu, EnableColumnsCommand = true };
			owner.Controls.Add(grid);
			await BindAsync(grid, "Header");
			var native = FindNativeGrid(grid);
			Click(native, Center(native, new Position(0, 0)), MouseButtons.Right);
			Assert.That(menu.Visible, Is.True);
			Assert.That(menu.SourceControl, Is.SameAs(grid));
			Assert.That(menu.Items.Cast<ToolStripItem>().Where(item => item.Available).Select(item => item.Text), Is.EqualTo(new[] { "Columns..." }),
				"Saving and restoring need a screen-owned grid; Columns works on any grid.");
			Assert.That(GetField<ContextMenuStrip>(grid, "_columnsMenu").Visible, Is.False, "The header menu already offers Columns.");
			menu.Close();
		});
	}

	[Test]
	public void RightClickingAHeaderRowOrTheEmptyAreaOffersColumns() {
		RunWithMessageLoop(async owner => {
			using var grid = new VisualGrid { Dock = DockStyle.Fill, EnableColumnsCommand = true };
			owner.Controls.Add(grid);
			await BindAsync(grid, "Menu");
			var native = FindNativeGrid(grid);
			var columnsMenu = GetField<ContextMenuStrip>(grid, "_columnsMenu");
			Assert.That(columnsMenu.Items.Cast<ToolStripItem>().Select(item => item.Text), Is.EqualTo(new[] { "Columns..." }));
			foreach (var point in new[] { Center(native, new Position(0, 0)), new Point(5, native.ClientRectangle.Bottom - 4) }) {
				Click(native, point, MouseButtons.Right);
				Assert.That(columnsMenu.Visible, Is.True);
				Assert.That(columnsMenu.SourceControl, Is.SameAs(grid));
				columnsMenu.Close();
			}

			// A row of a grid without row commands opens the selection menu, which ends with Columns.
			var selectionMenu = GetField<ContextMenuStrip>(grid, "_selectionContextMenuStrip");
			Click(native, Center(native, new Position(1, 0)), MouseButtons.Right);
			Assert.That(columnsMenu.Visible, Is.False);
			Assert.That(selectionMenu.Visible, Is.True);
			Assert.That(selectionMenu.Items.Cast<ToolStripItem>().Where(item => item.Available).Select(item => item.Name).TakeLast(2),
				Is.EqualTo(new[] { "_selectionColumnsSeparator", "_selectionColumnsMenuItem" }));
			selectionMenu.Close();
			grid.EnableColumnsCommand = false;
			Click(native, Center(native, new Position(1, 0)), MouseButtons.Right);
			Assert.That(selectionMenu.Visible, Is.True);
			Assert.That(selectionMenu.Items.Cast<ToolStripItem>().Where(item => item.Available).Select(item => item.Name),
				Is.EqualTo(new[] { "_deselectToolStripMenuItem", "_editToolStripMenuItem", "_deleteToolStripMenuItem" }));
			selectionMenu.Close();
		});
	}

	[Test]
	public void ARowMenuListsColumnsAfterTheRowCommands() {
		RunWithMessageLoop(async owner => {
			using var command = new ToolStripButton("Inspect");
			using var grid = new VisualGrid { Dock = DockStyle.Fill, EnableColumnsCommand = true };
			owner.Controls.Add(grid);
			await BindAsync(grid, "Row");
			grid.SetRowCommands(command);
			var native = FindNativeGrid(grid);
			Click(native, Center(native, new Position(1, 0)), MouseButtons.Right);
			Assert.That(GetField<ContextMenuStrip>(grid, "_columnsMenu").Visible, Is.False, "The row menu carries Columns for a row with commands.");

			// The native context-menu message opens the row menu after the right press selected the row.
			var rowMenu = GetField<ContextMenuStrip>(grid, "_rowCommandMenu");
			Assert.That(grid.ContextMenuStrip, Is.SameAs(rowMenu));
			rowMenu.Show(grid, Point.Empty);
			Assert.That(rowMenu.Items.Cast<ToolStripItem>().Select(item => item.Text), Is.EqualTo(new[] { "Inspect", "", "Columns..." }));
			rowMenu.Close();

			// The empty area has no row, so it offers Columns alone.
			Click(native, new Point(5, native.ClientRectangle.Bottom - 4), MouseButtons.Right);
			Assert.That(GetField<ContextMenuStrip>(grid, "_columnsMenu").Visible, Is.True);
		});
	}

	[TestCase(true)]
	[TestCase(false)]
	public void AGridWithoutScreenSettingsAppliesTheEditedColumnsAndReportsThem(bool accept) {
		RunWithMessageLoop(async owner => {
			using var grid = new EditingGrid {
				Dock = DockStyle.Fill,
				EnableColumnsCommand = true,
				Edit = columns => {
					if (!accept)
						return null;
					var edited = CopyColumns(columns);
					edited.Single(column => column.Key == "Value").Hidden = true;
					return edited;
				}
			};
			owner.Controls.Add(grid);
			await BindAsync(grid, "Standalone", withLength: true);
			VisualGridSettings reported = null;
			grid.PreferencesChanged += values => reported = values;
			Assert.That(await grid.EditColumnsAsync(), Is.EqualTo(accept));
			Assert.That(grid.EditorShown, Is.EqualTo(1));
			if (!accept) {
				Assert.That(reported, Is.Null);
				Assert.That(grid.VisibleGridBindings.Select(column => column.ColumnName), Is.EqualTo(new[] { "Value", "Length" }));
				return;
			}
			Assert.That(grid.VisibleGridBindings.Select(column => column.ColumnName), Is.EqualTo(new[] { "Length" }));
			Assert.That(reported, Is.Not.Null);
			Assert.That(reported.Columns.Single(column => column.Key == "Value").Hidden, Is.True);
		});
	}

	[Test]
	public void AGridShowingAnotherGridsColumnsDoesNotOfferColumns() {
		RunWithMessageLoop(async owner => {
			using var parent = new VisualGrid { Dock = DockStyle.Top, Height = 200, EnableColumnsCommand = true };
			using var child = new VisualGrid { Dock = DockStyle.Fill, EnableColumnsCommand = true };
			owner.Controls.Add(child);
			owner.Controls.Add(parent);
			await BindAsync(parent, "Parent");
			await BindAsync(child, "Child");
			child.ColumnLayoutSource = parent;
			var native = FindNativeGrid(child);
			Click(native, Center(native, new Position(0, 0)), MouseButtons.Right);
			Assert.That(GetField<ContextMenuStrip>(child, "_columnsMenu").Visible, Is.False);
			await Assert.ThatAsync(() => child.EditColumnsAsync(), Throws.Exception);
		});
	}

	// Bind real native header and body cells while leaving settings ownership outside this fixture.
	private static async Task BindAsync(VisualGrid grid, string prefix, bool withLength = false) {
		var value = new VisualGridColumn<string> { ColumnName = "Value", SortName = "Value", DataType = typeof(string), PropertyValue = value => value };
		var length = new VisualGridColumn<string> { ColumnName = "Length", SortName = "Length", DataType = typeof(int), PropertyValue = value => value.Length };
		grid.GridBindings = withLength ? new IVisualGridColumn[] { value, length } : new IVisualGridColumn[] { value };
		await grid.SetDataSource(new ListDataSource<string>(new ExtendedList<string>(new[] { prefix + " one", prefix + " two" })),
			DataSourceCapabilities.CanRead | DataSourceCapabilities.CanSort);
		await grid.RefreshGrid();
	}

	// Native SourceGrid cells provide the same geometry used by the production hit test.
	private static Point Center(Grid grid, Position position) {
		var bounds = grid.PositionToRectangle(position);
		Assert.That(bounds.IsEmpty, Is.False);
		return new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
	}

	// Run the actual native control's event route without moving the user's desktop pointer.
	private static void Click(Grid grid, Point location, MouseButtons button) {
		var args = new MouseEventArgs(button, 1, location.X, location.Y, 0);
		foreach (var method in new[] { "OnMouseDown", "OnMouseClick", "OnMouseUp" })
			typeof(Control).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(grid, new object[] { args });
	}

	// Detached copies, as the native editor returns on OK.
	private static Sphere10.Framework.Application.UI.ApplicationGridColumnPreferences[] CopyColumns(Sphere10.Framework.Application.UI.ApplicationGridColumnPreferences[] columns)
		=> columns.Select(column => new Sphere10.Framework.Application.UI.ApplicationGridColumnPreferences {
			Key = column.Key, Title = column.Title, Width = column.Width, ExpandsToFit = column.ExpandsToFit, Hidden = column.Hidden
		}).ToArray();

	// The grid's own menus are private designer components.
	private static T GetField<T>(object owner, string name) => (T)typeof(VisualGrid).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

	// The public control owns one embedded SourceGrid input surface.
	private static Grid FindNativeGrid(VisualGrid grid) => grid.Controls.Find("_grid", true).OfType<Grid>().Single();

	// Keep all menu opening, input, asynchronous binding and cleanup on one bounded native message loop.
	private static void RunWithMessageLoop(Func<Form, Task> test) {
		Exception failure = null;
		var previous = SynchronizationContext.Current;
		using var context = new WindowsFormsSynchronizationContext();
		using var restore = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(previous));
		SynchronizationContext.SetSynchronizationContext(context);
		using var owner = new Form {
			ShowInTaskbar = false,
			StartPosition = FormStartPosition.Manual,
			Location = new Point(-20000, -20000),
			ClientSize = new Size(950, 450)
		};
		using var watchdog = new System.Windows.Forms.Timer { Interval = 20000 };
		watchdog.Tick += (_, _) => {
			failure = new AssertionException("The native header menu fixture did not complete.");
			owner.Close();
		};
		owner.Shown += async (_, _) => {
			using var close = Tools.Scope.ExecuteOnDispose(owner.Close);
			failure = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => test(owner));
		};
		watchdog.Start();
		System.Windows.Forms.Application.Run(owner);
		Assert.That(failure, Is.Null, failure?.ToString());
	}

	#region Inner Types

	// Replaces only the modal column editor; applying and reporting the result run as in the product.
	private sealed class EditingGrid : VisualGrid {
		[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public Func<Sphere10.Framework.Application.UI.ApplicationGridColumnPreferences[], Sphere10.Framework.Application.UI.ApplicationGridColumnPreferences[]> Edit { get; set; }

		[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public int EditorShown { get; private set; }

		protected override Sphere10.Framework.Application.UI.ApplicationGridColumnPreferences[] ShowColumnsEditor(Sphere10.Framework.Application.UI.ApplicationGridColumnPreferences[] columns) {
			EditorShown++;
			return Edit(columns);
		}
	}

	#endregion
}

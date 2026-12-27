// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Diagnostics.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>Describes the records offered when editing an entity reference, and what the picker may do with those records.</summary>
public abstract class VisualGridReferenceBindingBase {
	public const DataSourceCapabilities ReadOnlyCapabilities = DataSourceCapabilities.CanRead | DataSourceCapabilities.CanSearch | DataSourceCapabilities.CanSort | DataSourceCapabilities.CanPage;

	/// <summary>The changes of the referenced records a binding can add to its picker.</summary>
	public const DataSourceCapabilities RecordCapabilities = DataSourceCapabilities.CanCreate | DataSourceCapabilities.CanUpdate | DataSourceCapabilities.CanDelete;

	protected VisualGridReferenceBindingBase(IEnumerable<IVisualGridColumn> gridBindings) {
		Guard.ArgumentNotNull(gridBindings, nameof(gridBindings));
		GridBindings = gridBindings.ToArray();
	}

	public IVisualGridColumn[] GridBindings { get; set; }

	public bool AllowNull { get; set; } = true;

	/// <summary>
	/// What the picker does with the referenced records. By default it only reads, searches, sorts and pages them. Adding
	/// <see cref="DataSourceCapabilities.CanCreate"/>, <see cref="DataSourceCapabilities.CanUpdate"/> or <see cref="DataSourceCapabilities.CanDelete"/>
	/// has the picker offer that change of the records themselves, in <see cref="EntityEditorType"/>, where their source can perform it.
	/// </summary>
	public DataSourceCapabilities Capabilities {
		get;
		set {
			Guard.Argument(value.HasFlag(DataSourceCapabilities.CanRead), nameof(value), "A reference picker reads the records it offers.");
			field = value;
		}
	} = ReadOnlyCapabilities;

	/// <summary>The editor a picker that changes records shows a record in; the grid's default property editor when null.</summary>
	[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
	public Type EntityEditorType { get; set; }

	/// <summary>The configured dropdown content size in device pixels, limited by the available screen space.</summary>
	public Size MaximumDropDownSize { get; set; } = new(760, 380);

	/// <summary>Compatibility alias for MaximumDropDownSize.</summary>
	public Size DropDownSize {
		get => MaximumDropDownSize;
		set => MaximumDropDownSize = value;
	}

	public abstract string GetDisplayText(object entity);

	public abstract Task BindAsync(VisualGrid grid);

	/// <summary>Sets a picker's grid up to offer the records for reading only.</summary>
	protected void ConfigureGrid(VisualGrid grid) => ConfigureGrid(grid, ReadOnlyCapabilities);

	/// <summary>
	/// Sets a picker's grid up to offer the records. The caller's own command and button columns are left out, and the grid gets
	/// an Edit and a Delete command column where <paramref name="capabilities"/> allow that change. Creating a record is the grid's own button.
	/// </summary>
	protected void ConfigureGrid(VisualGrid grid, DataSourceCapabilities capabilities) {
		Guard.ArgumentNotNull(grid, nameof(grid));
		grid.AllowCellEditing = false;
		grid.RightClickForContextMenu = false;
		grid.LeftClickToDeselect = false;
		grid.SelectOnMouseUp = true;
		grid.UseEntityReferenceForLookup = true;
		grid.AutoPageSize = true;
		var columns = GridBindings.Where(column => column.DisplayType is not (VisualGridCellDisplayType.Button or VisualGridCellDisplayType.EditCommand or VisualGridCellDisplayType.DeleteCommand)).ToList();
		if (capabilities.HasFlag(DataSourceCapabilities.CanUpdate))
			columns.Add(new VisualGridColumn<object> { DisplayType = VisualGridCellDisplayType.EditCommand, PreferenceKey = "EditCommand" });
		if (capabilities.HasFlag(DataSourceCapabilities.CanDelete))
			columns.Add(new VisualGridColumn<object> { DisplayType = VisualGridCellDisplayType.DeleteCommand, PreferenceKey = "DeleteCommand" });
		grid.GridBindings = columns.ToArray();
	}
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>Edits screen-owned column order, width and stretch through the native collection editor.</summary>
internal sealed class VisualGridColumnsEditor : ArrayEditor {

	/// <summary>Uses the existing fixed column schema rather than creating new column definitions.</summary>
	public VisualGridColumnsEditor()
		: base(typeof(ApplicationGridColumnPreferences[])) {
	}

	/// <summary>Returns accepted column values while leaving the supplied settings untouched on Cancel.</summary>
	public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value) {
		if (value is not ApplicationGridColumnPreferences[] columns)
			return value;

		// The native editor changes its item instances while the dialog is open.
		var copy = VisualGridSettings.CopyColumns(columns);
		var edited = base.EditValue(context, provider, copy);

		// ArrayEditor replaces the array when accepted; Cancel returns its supplied array.
		return ReferenceEquals(edited, copy) ? value : edited;
	}

	/// <summary>Shows the editor Options uses over a grid's columns, owned by the grid's window, and returns the accepted columns or null on Cancel.</summary>
	internal static ApplicationGridColumnPreferences[] Edit(Control owner, ApplicationGridColumnPreferences[] columns) {
		Guard.ArgumentNotNull(owner, nameof(owner));
		Guard.ArgumentNotNull(columns, nameof(columns));
		var host = new GridEditorHost(owner);
		var edited = new VisualGridColumnsEditor().EditValue(host, host, columns);
		return ReferenceEquals(edited, columns) ? null : (ApplicationGridColumnPreferences[])edited;
	}

	/// <summary>Reuses the native ordering and property controls for the screen's fixed column schema.</summary>
	protected override CollectionForm CreateCollectionForm() {
		var form = base.CreateCollectionForm();
		form.Text = "Columns";
		form.Controls.Find("addButton", true).Single().Visible = false;
		form.Controls.Find("removeButton", true).Single().Visible = false;

		// The stock form sets the members' row height from the font it is built with. The font it is shown with can be larger, at
		// another display scale or under an application font, and the names then overlap their rows.
		var members = form.Controls.Find("listbox", true).OfType<ListBox>().SingleOrDefault();
		if (members != null) {
			form.Load += (_, _) => FitMemberRows(members);
			members.FontChanged += (_, _) => FitMemberRows(members);
		}
		return form;
	}

	private static void FitMemberRows(ListBox members) {
		if (members.DrawMode != DrawMode.OwnerDrawFixed)
			return;
		var height = members.Font.Height + 2 * SystemInformation.BorderSize.Height;
		if (members.ItemHeight != height)
			members.ItemHeight = height;
	}

	/// <summary>Column membership belongs to the screen's schema.</summary>
	protected override bool CanRemoveInstance(object value) => false;

	/// <summary>The native editor's Insert shortcut cannot create columns outside the screen's schema.</summary>
	protected override object CreateInstance(Type itemType) => null;

	#region Inner Types

	// Supplies the modal editor service a property grid gives Options, owned by the grid's own window.
	private sealed class GridEditorHost(Control owner) : ITypeDescriptorContext, IWindowsFormsEditorService {
		public IContainer Container => null;

		public object Instance => null;

		public PropertyDescriptor PropertyDescriptor => TypeDescriptor.GetProperties(typeof(VisualGridSettings))[nameof(VisualGridSettings.Columns)];

		public bool OnComponentChanging() => true;

		public void OnComponentChanged() {
		}

		public object GetService(Type serviceType) => serviceType == typeof(IWindowsFormsEditorService) ? this : null;

		// The collection editor's service contract is synchronous, as it is under the Options property grid.
		public DialogResult ShowDialog(Form dialog) => dialog.ShowDialog(owner.FindForm() ?? (IWin32Window)owner);

		public void DropDownControl(Control control) => throw new NotSupportedException("The columns editor uses a modal collection form.");

		public void CloseDropDown() {
		}
	}

	#endregion
}

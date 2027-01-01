// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Windows.Forms;

// Runs entity editing, validation and save/delete/cancel decisions.
// VisualEntityEditorDialog.Designer.cs owns the form controls and layout.
public partial class VisualEntityEditorDialog : Form {
	private IDataSource<object> _dataSource;
	private IVisualEntityEditor<object> _entityEditor;
	private DataSourceCapabilities _capabilities;
	private bool _isNewEntity;
	private object _entity;
	private bool _confirmingClose;
	private bool _closeConfirmed;

	public VisualEntityEditorDialog() {
		InitializeComponent();
		UserAction = null;
	}

	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public CrudAction? UserAction { get; set; }

	public bool HasChanges => _entityEditor.HasChanges;

	public bool RequiresGridRefresh { get; protected set; }

	/// <summary>The formatter the Copy button writes the entity with; <see cref="ObjectTextFormatter.Current"/> when null.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ObjectTextFormatter Formatter {
		get => _copyButton.Formatter;
		set => _copyButton.Formatter = value;
	}

	/// <summary>Offers the Copy button for a saved entity. Set it before <see cref="SetEntityEditor"/>.</summary>
	[DefaultValue(true)]
	public bool AllowCopy { get; set; } = true;

	/// <summary>
	/// What the title calls the entity, as in "Edit Asset". When null or empty, the title uses the <see cref="DisplayNameAttribute"/> of the entity's
	/// class, and without one its class name in Title Case words. Set it before <see cref="SetEntityEditor"/>.
	/// </summary>
	[DefaultValue(null)]
	public string EntityDisplayName { get; set; }

	/// <summary>Shows an object's members in a read-only property grid, with a Copy button that copies or saves it in any text format.</summary>
	/// <remarks>
	/// The grid groups the members by category when the type declares categories and otherwise lists them in declared order, with
	/// the object's own nested objects and lists expanded. The dialog needs no data source, and its only command besides Copy is OK.
	/// The grid reads the members by reflection, so a trimmed or native build keeps the public properties of <typeparamref name="T"/>,
	/// an anonymous type included. Nested types and an object passed as a base type keep theirs only where the application roots them.
	/// </remarks>
	/// <typeparam name="T">The type whose public properties the grid lists.</typeparam>
	/// <param name="owner">The window the dialog is modal to.</param>
	/// <param name="title">The dialog's caption, also the heading of a Text or Markdown copy.</param>
	/// <param name="entity">The object to show.</param>
	/// <param name="formatter">The formatter the Copy button writes with; <see cref="ObjectTextFormatter.Current"/> when null.</param>
	public static async Task ShowReadOnlyAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(IWin32Window owner, string title, T entity, ObjectTextFormatter formatter = null) {
		// Declared categories group the members, otherwise the type's own order lists them, and the help pane shows only when there is help to read.
		Guard.ArgumentNotNull(entity, nameof(entity));
		var properties = TypeDescriptor.GetProperties(entity).Cast<PropertyDescriptor>().ToArray();
		var editor = new VisualEntityEditor {
			AutoExpandFirstLevel = true,
			PropertySort = properties.Any(property => property.Category != CategoryAttribute.Default.Category) ? PropertySort.Categorized : PropertySort.NoSort,
			HelpVisible = properties.Any(property => !string.IsNullOrWhiteSpace(property.Description))
		};

		// Reading alone leaves the dialog with OK and Copy.
		using var dialog = new VisualEntityEditorDialog();
		dialog.SetEntityEditor(null, new VisualEntityEditorAdapter<object>(editor), DataSourceCapabilities.CanRead, entity, false);
		dialog.Text = title;
		dialog._copyButton.Title = title;
		dialog.Formatter = formatter;
		await dialog.ShowDialogAsync(owner);
	}

	public void SetEntityEditor(IDataSource<object> dataSource, IVisualEntityEditor<object> entityEditor, DataSourceCapabilities capabilities, object entity, bool isNewEntity) {
		_isNewEntity = isNewEntity;
		_entity = entity;
		_dataSource = dataSource;
		_entityEditor = entityEditor;
		_capabilities = capabilities;
		var editorControl = entityEditor.AsControl();
		var targetPanelWidth = editorControl.Width;
		var targetPanelHeight = editorControl.Height;
		var currentPanelWidth = _entityEditorControlPanel.Width;
		var currentPanelHeight = _entityEditorControlPanel.Height;
		this.Location = new Point(this.Location.X - (targetPanelWidth - currentPanelWidth) / 2, this.Location.Y - (targetPanelHeight - currentPanelHeight) / 2);
		this.Size = new Size(this.Width + (targetPanelWidth - currentPanelWidth), this.Height + (targetPanelHeight - currentPanelHeight));
		editorControl.Dock = DockStyle.Fill;
		var canSave = (isNewEntity && _capabilities.HasFlag(DataSourceCapabilities.CanCreate)) || (!isNewEntity && _capabilities.HasFlag(DataSourceCapabilities.CanUpdate));
		var actionName = isNewEntity ? "Create" : canSave ? "Edit" : "View";
		Text = $"{actionName} {ResolveEntityDisplayName(entity)}";
		_entityEditorControlPanel.Controls.Add(editorControl);
		var canDelete = _capabilities.HasFlag(DataSourceCapabilities.CanDelete) && !isNewEntity;
		_deleteButton.Visible = canDelete;
		// A saved entity can be copied as text, from beside Delete or in its place, unless the owner turned Copy off.
		_copyButton.Visible = AllowCopy && !isNewEntity;
		_copyButton.Source = entity;
		_copyButton.Title = Text;
		if (!canDelete)
			_copyButton.Location = _deleteButton.Location;
		// Without Save the dialog only closes, so its OK keeps the corner and answers Enter.
		_saveButton.Visible = canSave;
		if (!canSave) {
			_cancelButton.Text = "OK";
			AcceptButton = _cancelButton;
		}
		entityEditor.SetEntity(capabilities, entity, isNewEntity);
	}

	public void CancelChanges() {
		_entityEditor.UndoChanges();
		UserAction = null;
		RequiresGridRefresh = false;
	}

	public async Task<bool> SaveChanges() {
		var action = _isNewEntity ? CrudAction.Create : CrudAction.Update;
		if (!await Validate(action)) {
			RequiresGridRefresh = false;
			return false;
		}
		if (_isNewEntity)
			await _dataSource.CreateAsync(_entityEditor.GetEntityWithChanges());
		else
			await _dataSource.UpdateAsync(_entityEditor.GetEntityWithChanges());
		_entityEditor.AcceptChanges();
		UserAction = action;
		RequiresGridRefresh = true;
		return true;
	}

	public async Task<bool> DeleteEntity() {
		if (await DialogEx.ShowAsync(this, SystemIconType.Question, "Confirm Delete", "Are you sure you want to delete this record?", DialogExResult.Button2, CancellationToken.None, "&No", "&Yes") == DialogExResult.Button2) {
			if (HasChanges)
				CancelChanges();
			if (await Validate(CrudAction.Delete)) {
				await _dataSource.DeleteAsync(_entity);
				UserAction = CrudAction.Delete;
				RequiresGridRefresh = true;
				return true;
			}
		}
		return false;
	}

	public async Task<bool> Validate(CrudAction action) {
		const int rtfHeightPerLine = 20;
		const int maxErrorsWithoutScrollbar = 5;
		var result = await _dataSource.ValidateAsync(action != CrudAction.Delete ? _entityEditor.GetEntityWithChanges() : _entity, action);
		var errors = result.ErrorMessages;
		var extraHeight = rtfHeightPerLine * errors.Count().ClipTo(0, maxErrorsWithoutScrollbar) - _tableLayoutPanel.RowStyles[1].Height;
		this.Size = new Size(this.Size.Width, (int)(this.Size.Height + extraHeight));
		_tableLayoutPanel.RowStyles[1].Height = (_tableLayoutPanel.RowStyles[1].Height + extraHeight).ClipTo(0.0f, float.MaxValue);
		if (errors.Any()) {
			_errorRichTextBox.Lines = errors.ToArray();
			return false;
		}
		return true;
	}

	private string ResolveEntityDisplayName(object entity) {
		// The owner's wording comes first, then the name the entity's class declares, and last the class name without its generic arity
		if (!string.IsNullOrEmpty(EntityDisplayName))
			return EntityDisplayName;
		var type = entity.GetType();
		var declared = type.GetCustomAttributes(typeof(DisplayNameAttribute), true).OfType<DisplayNameAttribute>().FirstOrDefault()?.DisplayName;
		if (!string.IsNullOrEmpty(declared))
			return declared;
		var typeName = type.Name;
		return Tools.Text.ToTitleCaseWords(typeName.Contains('`') ? typeName[..typeName.IndexOf('`')] : typeName);
	}

	#region Event Handler

	private async void EntityEditorDialog_FormClosing(object sender, FormClosingEventArgs e) {
		if (_closeConfirmed || !HasChanges)
			return;

		// Cancel synchronously; WinForms does not wait for an asynchronous closing handler.
		e.Cancel = true;
		if (_confirmingClose)
			return;
		_confirmingClose = true;
		using (Tools.Scope.ExecuteOnDispose(() => _confirmingClose = false)) {
			try {
				// Leave the closing callback before constructing another modal form.
				await Task.Yield();
				if (await DialogEx.ShowAsync(this, SystemIconType.Question, "Close", "Are you sure you want to cancel your changes?", DialogExResult.Button2, CancellationToken.None, "&No", "&Yes") != DialogExResult.Button2)
					return;
				CancelChanges();
				_closeConfirmed = true;
				Close();
			} catch (Exception error) {
				_closeConfirmed = false;
				await ExceptionDialog.ShowAsync(this, error);
			}
		}
	}

	private async void _deleteButton_Click(object sender, EventArgs e) {
		try {
			if (await DeleteEntity())
				Close();
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}

	}

	private async void _saveButton_Click(object sender, EventArgs e) {
		try {
			if (!HasChanges || await SaveChanges())
				Close();
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}

	}

	private async void _cancelButton_Click(object sender, EventArgs e) {
		try {
			CancelChanges();
			Close();
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}

	}

	#endregion

}


// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>
/// A searchable, paged selection of existing records. Selecting does not edit the referenced record. A binding whose
/// <see cref="VisualGridReferenceBindingBase.Capabilities"/> allow it also has the picker create, edit and delete the records:
/// a created record becomes the reference, an edited or deleted one is not chosen, and deleting the current reference clears it where it may be empty.
/// </summary>
public class VisualGridReferencePicker : UserControlEx {
	public event EventHandlerEx<VisualGridReferencePicker> SelectionAccepted;

	public event EventHandlerEx<VisualGridReferencePicker> SelectionCancelled;

	private readonly VisualGridReferenceBindingBase _binding;
	private readonly Label _status;
	private readonly Button _clearButton;
	private Task _loadTask;
	private bool _loading;

	public VisualGridReferencePicker(VisualGridReferenceBindingBase binding, object selectedEntity) {
		Guard.ArgumentNotNull(binding, nameof(binding));
		_binding = binding;
		SelectedEntity = selectedEntity;
		Guard.ArgumentGT(binding.MaximumDropDownSize.Width, 0, nameof(binding));
		Guard.ArgumentGT(binding.MaximumDropDownSize.Height, 0, nameof(binding));
		MaximumSize = binding.MaximumDropDownSize;
		Size = MaximumSize;
		Padding = new Padding(4);
		var grid = new ReferenceGrid(this) { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, MinimumSize = Size.Empty, Capabilities = VisualGridReferenceBindingBase.ReadOnlyCapabilities };
		Grid = grid;
		Grid.SelectedEntityDirect = selectedEntity;
		Grid.EntitySelected += (_, entity) => {
			// A click on a record's Edit or Delete command highlights its row without choosing the record
			if (!_loading && !Grid.IsReconcilingSelection && !grid.IsRunningCommand && !IsCommand(Grid.SelectedColumnBinding))
				AcceptSelection(entity);
		};
		Grid.EntityCreated += (_, entity) => AcceptSelection(entity);
		Grid.EntityUpdated += (_, _) => ShowCurrent();
		Grid.EntityDeleted += (_, entity) => {
			if (HasSelection || !Equals(entity, SelectedEntity))
				return;
			if (_binding.AllowNull)
				AcceptSelection(null);
			else
				_status.Text = "Current: (deleted)";
		};
		_status = new Label { AutoEllipsis = true, Dock = DockStyle.Top, Height = Font.Height + 10, Padding = new Padding(3, 5, 3, 5), Text = $"Current: {binding.GetDisplayText(selectedEntity)}" };
		var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
		var cancelButton = new Button { AutoSize = true, Text = "Cancel", CausesValidation = false };
		cancelButton.Click += (_, _) => NotifySelectionCancelled();
		_clearButton = new Button { AutoSize = true, Text = "Clear", Visible = binding.AllowNull, CausesValidation = false };
		_clearButton.Click += (_, _) => AcceptSelection(null);
		buttons.Controls.Add(cancelButton);
		buttons.Controls.Add(_clearButton);
		Controls.Add(Grid);
		Controls.Add(_status);
		Controls.Add(buttons);
	}

	public VisualGrid Grid { get; }

	public object SelectedEntity { get; private set; }

	public bool HasSelection { get; private set; }

	public Exception LoadError { get; private set; }

	public void AcceptSelection(object entity) {
		Guard.Argument(entity != null || _binding.AllowNull, nameof(entity), "This reference cannot be cleared.");
		SelectedEntity = entity;
		HasSelection = true;
		NotifySelectionAccepted();
		NotifyStateChanged();
	}

	public Task LoadItemsAsync() => _loadTask ??= LoadItemsInternalAsync();

	/// <summary>Reports accepted references instead of the popup's search, paging and temporary row selection.</summary>
	protected override bool ShouldObserveChildStateChanges(Control child) => false;

	protected override async void OnLoad(EventArgs args) {
		LimitDropDownSize();
		base.OnLoad(args);
		await LoadItemsAsync();
	}

	protected override void OnFontChanged(EventArgs args) {
		base.OnFontChanged(args);
		if (_status != null)
			_status.Height = Font.Height + _status.Padding.Vertical;
	}

	protected override bool ProcessCmdKey(ref Message message, Keys keyData) {
		if (keyData == Keys.Escape) {
			NotifySelectionCancelled();
			return true;
		}
		return base.ProcessCmdKey(ref message, keyData);
	}

	protected void NotifySelectionAccepted() {
		OnSelectionAccepted();
		SelectionAccepted?.Invoke(this);
	}

	protected virtual void OnSelectionAccepted() {
	}

	protected void NotifySelectionCancelled() {
		OnSelectionCancelled();
		SelectionCancelled?.Invoke(this);
	}

	protected virtual void OnSelectionCancelled() {
	}

	private void LimitDropDownSize() {
		var workingArea = Screen.FromControl(this).WorkingArea;
		// Leave room for the native host's border and resize grip.
		var hostFrame = Math.Max(2, (int)Math.Ceiling(20 * DeviceDpi / 96.0));
		var limit = new Size(Math.Max(1, Math.Min(_binding.MaximumDropDownSize.Width, workingArea.Width - hostFrame)),
			Math.Max(1, Math.Min(_binding.MaximumDropDownSize.Height, workingArea.Height - hostFrame)));
		MaximumSize = limit;
		// The popup host can reduce the initial size further to fit above or below its owner.
		Size = new Size(Math.Min(Width, limit.Width), Math.Min(Height, limit.Height));
	}

	private void ShowCurrent() {
		if (!IsDisposed && !HasSelection)
			_status.Text = $"Current: {_binding.GetDisplayText(SelectedEntity)}";
	}

	private static bool IsCommand(IVisualGridColumn column)
		=> column?.DisplayType is VisualGridCellDisplayType.EditCommand or VisualGridCellDisplayType.DeleteCommand;

	private async Task LoadItemsInternalAsync() {
		_loading = true;
		using (Tools.Scope.ExecuteOnDispose(() => _loading = false)) {
			var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => _binding.BindAsync(Grid));
			if (error != null) {
				LoadError = error;
				if (!IsDisposed)
					_status.Text = $"Unable to load records: {error.ToUserMessage()}";
			}
		}
	}

	#region Inner Types

	private sealed class ReferenceGrid : VisualGrid {
		private readonly VisualGridReferencePicker _picker;
		private int _commands;

		public ReferenceGrid(VisualGridReferencePicker picker) => _picker = picker;

		/// <summary>True while a record is being created, edited or deleted, when a row's highlight is not a choice.</summary>
		public bool IsRunningCommand => _commands > 0;

		public override async Task CreateNewRecord() {
			using (EnterCommand())
				await base.CreateNewRecord();
		}

		// A double click chooses the row it was on, as a click does, and never opens the record. On the highlighted reference, which a
		// click cannot choose again, it keeps the reference. The second click of a pair whose first already chose changes nothing
		protected override Task OnDoubleClicked(object entity) {
			if (entity != null && !IsRunningCommand && !_picker.HasSelection && !IsCommand(SelectedColumnBinding) && Equals(entity, SelectedEntity))
				_picker.AcceptSelection(entity);
			return Task.CompletedTask;
		}

		// Only the Edit command of a binding that allows updates opens a record: the one in its row, and the one of the row menu
		public override async Task EditEntity(object entity) {
			if (!Capabilities.HasFlag(DataSourceCapabilities.CanUpdate))
				return;
			using (EnterCommand())
				await base.EditEntity(entity);
		}

		public override async Task DeleteEntity(object entity) {
			using (EnterCommand())
				await base.DeleteEntity(entity);
		}

		private IDisposable EnterCommand() {
			_commands++;
			return Tools.Scope.ExecuteOnDispose(() => {
				// The command's click highlighted its row; the highlight returns to the reference, so that row can still be chosen
				if (!IsDisposed && !_picker.HasSelection && !ReferenceEquals(SelectedEntity, _picker.SelectedEntity))
					SelectedEntity = _picker.SelectedEntity;
				_commands--;
			});
		}
	}

	#endregion
}

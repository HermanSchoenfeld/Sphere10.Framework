// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using Sphere10.Framework.Windows.Forms;

namespace Sphere10.Framework.Utils.WinFormsTester;

/// <summary>Demonstrates employee CRUD, reference editors and worker-produced live snapshots with composed grid preferences.</summary>
public partial class VisualGridTestScreen : ApplicationScreen {
	private const string LocationPreferenceKey = "Location";
	private const string EditCommandPreferenceKey = "EditCommand";
	private const string IconPreferenceKey = "Icon";
	private static readonly string[] _subjects = new string[] { "Subject 1", "Subject 2", "Subject 3", "Subject 4", "Subject 5", "Subject 6", "Subject 7", "Subject 8", "Subject 9", "Subject 10" };
	private static readonly string[] _streets = new string[] { "Alpha", "Beta", "Gamma", "Delta", "Omega", "Phi", "Psi", "Andromeda", "Milky Way", "Ursur Minor" };
	private static readonly string[] _streetTypes = new string[] { "St", "Rd", "Way", "Pde", "Ct" };
	private static readonly string[] _states = new string[] { "ACT", "QLD", "NSW", "TAS", "VIC", "WA", "SA", "NT" };
	private static readonly string[] _cities = new string[] { "Vega", "Pleides", "Ceres", "Hyades", "Celestial Sphere", "Taurus", "Gemeni", "Mars", "Mercury", "Woodridge" };
	private readonly TextBoxWriter _textWriter;
	private readonly TestCrudDataSource _dataSource;
	private readonly IVisualGridColumn[] _gridBindings;
	private readonly CancellationTokenSource _liveCancellation = new();
	private readonly PollingDataSource<LiveSample> _liveSource;
	private readonly VisualGridColumn<LiveSample> _liveImageColumn;
	private readonly Image[] _liveImages;
	private Task _liveWork = Task.CompletedTask;
	// Live captures run on workers: they advance the generation, record their thread and read the identity chosen to disappear.
	private readonly Synchronized<long> _liveGeneration = new(0);
	private readonly Synchronized<int> _sampleThreadId = new(0);
	private readonly Synchronized<int> _disappearingSampleId = new(0);
	private bool _loaded;
	private bool _liveDisposed;
	private bool _liveInitialized;

	/// <summary>Creates the complete laboratory surface; initial data loading starts on native Load.</summary>
	public VisualGridTestScreen() {
		InitializeComponent();
		Disposables.Add(_showcaseHeading.Font);
		ActivationMode = ScreenActivationMode.MultiInstance;
		Title = "Visual Grid";
		if (Tools.Runtime.IsDesignMode)
			return;
		_textWriter = new TextBoxWriter(_outputTextBox);
		_dataSource = new TestCrudDataSource();
		_flagsCheckedListBox.EnumType = typeof(DataSourceCapabilities);
		_flagsCheckedListBox.SelectedEnum = DataSourceCapabilities.Default;
		_gridBindings = new[] {
			new VisualGridColumn<Employee> {
				ColumnName = "ID",
				SortName = nameof(Employee.ID),
				PropertyValue = e => e.ID,
				DataType = typeof(int),
				DisplayType = VisualGridCellDisplayType.Text,
				CanEditCell = false
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Name",
				SortName = TestCrudDataSource.Columns.Name,
				DataType = typeof(string),
				PropertyValue = e => string.Format("{0} {1} {2}", e.Title ?? string.Empty, e.FirstName ?? string.Empty, e.LastName ?? string.Empty),
				DisplayType = VisualGridCellDisplayType.Text,
				ExpandsToFit = false,
				CanEditCell = false
			},
			new VisualGridColumn<Employee> {
				ColumnName = "DOB",
				SortName = nameof(Employee.DateOfBirth),
				DataType = typeof(DateTime),
				PropertyValue = e => e.DateOfBirth,
				DisplayType = VisualGridCellDisplayType.Date,
				DateTimeFormat = (x) => "dd/MM/yyyy",
				CanEditCell = true,
				SetPropertyValue = (e, o) => e.DateOfBirth = (DateTime)o
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Salary",
				SortName = nameof(Employee.Salary),
				DataType = typeof(decimal),
				PropertyValue = e => e.Salary,
				DisplayType = VisualGridCellDisplayType.Currency,
				Traits = VisualGridColumnTraits.RightAligned,
				CanEditCell = true,
				SetPropertyValue = (e, o) => e.Salary = (decimal)o
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Unsigned Int Field",
				SortName = nameof(Employee.UIntField),
				DataType = typeof(uint),
				PropertyValue = e => e.UIntField,
				DisplayType = VisualGridCellDisplayType.Numeric,
				CanEditCell = true,
				SetPropertyValue = (e, o) => e.UIntField = (uint)o
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Supervisor",
				SortName = nameof(Employee.Supervisor),
				DataType = typeof(bool),
				PropertyValue = e => e.Supervisor,
				DisplayType = VisualGridCellDisplayType.Boolean,
				CanEditCell = true,
				SetPropertyValue = (e, o) => e.Supervisor = (bool)o
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Start Work Time",
				SortName = nameof(Employee.StartWorkTime),
				DataType = typeof(DateTime),
				PropertyValue = e => e.StartWorkTime,
				DisplayType = VisualGridCellDisplayType.Time,
				DateTimeFormat = (x) => "HH:mm:ss.fff",
				CanEditCell = true,
				SetPropertyValue = (e, o) => e.StartWorkTime = (DateTime)o
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Address (Street)",
				SortName = nameof(Employee.Address),
				DataType = typeof(string),
				PropertyValue = employee => employee.Address?.Street,
				DisplayType = VisualGridCellDisplayType.Text,
				ExpandsToFit = true,
				CanEditCell = true,
				SetPropertyValue = (employee, value) => (employee.Address ??= new Address()).Street = value as string
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Location",
				PreferenceKey = LocationPreferenceKey,
				DataType = typeof(string),
				PropertyHasValue = employee => employee.Address != null,
				PropertyValue = employee => $"{employee.Address.City} {employee.Address.State}, {employee.Address.PostCode}",
				DisplayType = VisualGridCellDisplayType.Text,
				CanEditCell = false
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Notes",
				SortName = nameof(Employee.Notes),
				DataType = typeof(string),
				PropertyValue = e => e.Notes,
				DisplayType = VisualGridCellDisplayType.Text,
				ExpandsToFit = true,
				CanEditCell = true,
				SetPropertyValue = (e, o) => e.Notes = o as string
			},
			new VisualGridColumn<Employee> {
				ColumnName = "Manager",
				PropertyName = nameof(Employee.Manager),
				SortName = nameof(Employee.Manager),
				DataType = typeof(Employee),
				PropertyValue = e => e.Manager,
				DisplayType = VisualGridCellDisplayType.DropDownList,

				ExpandsToFit = true,
				CanEditCell = true,
				SetPropertyValue = (e, o) => e.Manager = (Employee)o
			},
			new VisualGridColumn<Employee> {
				PreferenceKey = EditCommandPreferenceKey,
				DisplayType = VisualGridCellDisplayType.EditCommand,
			}
		};
		var managerColumns = new IVisualGridColumn[] {
			_gridBindings.Single(column => column.SortName == nameof(Employee.ID)),
			new VisualGridColumn<Employee> {
				ColumnName = "Name",
				SortName = TestCrudDataSource.Columns.Name,
				DataType = typeof(string),
				PropertyValue = employee => $"{employee.Title} {employee.FirstName} {employee.LastName}".Trim(),
				ExpandsToFit = true
			},
			_gridBindings.Single(column => column.SortName == nameof(Employee.UIntField))
		};
		var managerBinding = new VisualGridReferenceBinding<Employee>(_dataSource, managerColumns, employee => $"{employee.Title} {employee.FirstName} {employee.LastName}".Trim()) {
			MaximumDropDownSize = new Size(520, 300)
		};
		_gridBindings.OfType<VisualGridColumn<Employee>>().Single(column => column.PropertyName == nameof(Employee.Manager)).ReferenceBinding = managerBinding;
		_visualGrid.GridBindings = _gridBindings;
		_visualGridDropDown.DisplayMember = (o) => ((Employee)o).FirstName;
		// These images are owned by the screen and borrowed by the worker-safe, read-only cells.
		using var icon = SystemIcons.Information.ToBitmap();
		_liveImages = new[] {
			icon.Resize(new Size(18, 18), ResizeMethod.AspectFit, ResizeAlignment.CenterCenter),
			icon.Resize(new Size(28, 28), ResizeMethod.AspectFit, ResizeAlignment.CenterCenter),
			icon.Resize(new Size(40, 40), ResizeMethod.AspectFit, ResizeAlignment.CenterCenter)
		};
		_liveImageColumn = new VisualGridColumn<LiveSample> {
			ColumnName = "Image",
			PreferenceKey = IconPreferenceKey,
			DataType = typeof(Image),
			DisplayType = VisualGridCellDisplayType.Image,
			PropertyValue = sample => sample.Icon
		};
		_liveGrid.GridBindings = new IVisualGridColumn[] {
			_liveImageColumn,
			new VisualGridColumn<LiveSample> { ColumnName = "ID", SortName = nameof(LiveSample.Id), DataType = typeof(int), PropertyValue = sample => sample.Id },
			new VisualGridColumn<LiveSample> { ColumnName = "Name", SortName = nameof(LiveSample.Name), DataType = typeof(string), PropertyValue = sample => sample.Name, ExpandsToFit = true },
			new VisualGridColumn<LiveSample> { ColumnName = "Load (%)", SortName = nameof(LiveSample.Load), DataType = typeof(double), PropertyValue = sample => Math.Round(sample.Load, 1) },
			new VisualGridColumn<LiveSample> { ColumnName = "Bytes", SortName = nameof(LiveSample.Bytes), DataType = typeof(long), PropertyValue = sample => sample.Bytes },
			new VisualGridColumn<LiveSample> { ColumnName = "Generation", SortName = nameof(LiveSample.Generation), DataType = typeof(long), PropertyValue = sample => sample.Generation },
			new VisualGridColumn<LiveSample> { ColumnName = "Captured (UTC)", SortName = nameof(LiveSample.CapturedUtc), DataType = typeof(string), PropertyValue = sample => sample.CapturedUtc.ToString("HH:mm:ss.fff") }
		};
		// Storage, refresh and cadence compose: each capture is a fresh list source, swapped in by the refreshable decorator, timed by the polling decorator.
		_liveSource = new PollingDataSource<LiveSample>(new ActionRefreshableDataSource<LiveSample, LiveSampleDataSource>(new LiveSampleDataSource(this, Array.Empty<LiveSample>()), () => new LiveSampleDataSource(this))) {
			AutoRefresh = false, RefreshInterval = TimeSpan.FromMilliseconds(750)
		};
		_liveGrid.ConfigureDataSource(_liveSource,
			selected => _liveSource.ReadRange(null, int.MaxValue, 0, null, SortDirection.None).Items.FirstOrDefault(sample => sample.Id == selected.Id));
		_liveGrid.DataBindingComplete += _ => { if (!_liveDisposed) UpdateLiveStatus(); };
		VisibleChanged += LiveSourcePolicyChanged;
		_contentTabs.SelectedIndexChanged += LiveSourcePolicyChanged;
		_liveTitleAlignment.SelectedIndex = 0;
		_liveImageAlignment.SelectedIndex = 4;
		_liveImageResize.SelectedIndex = 0;
		_livePageMode.SelectedIndex = 1;
	}

	/// <summary>The first preference binding, employee query and live capture for this screen.</summary>
	public Task Initialization { get; private set; } = Task.CompletedTask;

	/// <summary>Joins source collection before borrowed chart images and cancellation resources are released.</summary>
	public Task DisposalCompletion { get; private set; } = Task.CompletedTask;

	/// <summary>The preferences declared by this screen type and restored for its exact registration.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public override VisualGridShowcaseSettings ScreenSettings => (VisualGridShowcaseSettings)base.ScreenSettings;

	/// <summary>Joins first binding before the normal accepted-close preference capture.</summary>
	public override async Task SaveSettingsAsync(CancellationToken cancellationToken = default) {
		await Initialization.WaitAsync(cancellationToken);
		if (!IsDisposed && !Disposing)
			await base.SaveSettingsAsync(cancellationToken);
	}

	/// <summary>Refreshes the selected entity through the live source, optionally simulating its disappearance.</summary>
	public async Task<bool> RefreshSelectedLiveRowAsync(bool disappear = false) {
		if (disappear)
			_liveUpdatesCheckBox.Checked = false;
		await _liveWork;
		if (IsDisposed || _liveGrid.SelectedEntity is not LiveSample selected)
			return false;
		_disappearingSampleId.Value = disappear ? selected.Id : 0;
		using var restore = Tools.Scope.ExecuteOnDispose(() => _disappearingSampleId.Value = 0);
		var refreshed = await _liveGrid.RefreshSelectedEntityAsync();
		if (!IsDisposed)
			UpdateLiveStatus();
		return refreshed;
	}

	/// <summary>Joins the current capture or starts one new worker-produced snapshot.</summary>
	public Task RefreshLiveSnapshotAsync() {
		if (_liveWork is { IsCompleted: false })
			return _liveWork;
		return _liveWork = RefreshLiveSnapshotCoreAsync();
	}

	// Start initialization only after the native surface and its optional registration settings exist.
	protected override async void OnLoad(EventArgs e) {
		base.OnLoad(e);
		if (Tools.Runtime.IsDesignMode || _loaded)
			return;
		_loaded = true;
		Initialization = InitializeAsync();
		await RunDemoActionAsync(() => Initialization);
	}

	// The grid bindings apply their own values; keep the laboratory's mode selector in sync.
	protected override void CopyModelToUI() {
		base.CopyModelToUI();
		if (!_loaded || IsDisposed || Disposing)
			return;
		SynchronizeGridChoices();
	}

	// Bind both grid roles before their first queries, then publish the initial employee and live data.
	private async Task InitializeAsync() {
		if (HasSettings) {
			await BindGridPreferencesAsync(_visualGrid, nameof(VisualGridShowcaseSettings.RecordsGrid), _liveCancellation.Token);
			if (IsDisposed)
				return;
			await BindGridPreferencesAsync(_liveGrid, nameof(VisualGridShowcaseSettings.LiveGrid), _liveCancellation.Token);
			if (IsDisposed)
				return;
		}
		SynchronizeGridChoices();
		await Task.Run(() => FillDataSourceWithData(_dataSource, 1000));
		if (IsDisposed)
			return;
		await _visualGrid.SetDataSource(_dataSource);
		if (IsDisposed)
			return;
		_visualGrid.Capabilities = (DataSourceCapabilities)_flagsCheckedListBox.SelectedEnum;
		await _visualGridDropDown.SetParametersAsync(_gridBindings, null, (DataSourceCapabilities)_flagsCheckedListBox.SelectedEnum, _dataSource, autoPageSize: _autoSizeCheckBox.Checked);
		if (IsDisposed)
			return;
		await _visualGrid.RefreshGrid();
		if (IsDisposed)
			return;
		_optionsPanel.Enabled = true;
		await RefreshLiveSnapshotAsync();
		_liveInitialized = true;
		UpdateLiveSourcePolicy();
	}

	// Reflect restored paging choices without turning Options updates into another source query.
	private void SynchronizeGridChoices() {
		using (EnterUpdateScope(FinishedUpdateBehaviour.DoNothing)) {
			_livePageMode.SelectedIndex = (int)_liveGrid.PageMode;
			_autoSizeCheckBox.Checked = _visualGrid.AutoPageSize;
		}
	}

	// Populate an independent employee source with editable values and manager references.
	private void FillDataSourceWithData(TestCrudDataSource dataSource, int numRecords) {
		var titles = new[] { "Mr", "Sir", "Dr", "Ms", "Mrs", "Miss" };
		var firstNames = new[] { "Alex", "Avery", "Casey", "Dana", "Ellis", "Emery", "Jamie", "Jordan", "Kai", "Logan", "Morgan", "Quinn", "Riley", "Robin", "Sam", "Taylor" };
		var lastNames = new[] { "Adler", "Bennett", "Campbell", "Chen", "Dawson", "Evans", "Foster", "Grant", "Hayes", "Ito", "Jordan", "Kim", "Lewis", "Martin", "Patel", "Rivera" };
		for (var index = 0; index < numRecords; index++) {
			var employee = new Employee {
				ID = index,
				Title = titles.Randomize().First(),
				FirstName = firstNames[Tools.Maths.RNG.Next(firstNames.Length)],
				LastName = lastNames[Tools.Maths.RNG.Next(lastNames.Length)],
				DateOfBirth = new DateTime(1900 + Tools.Maths.RNG.Next(0, 100), Tools.Maths.RNG.Next(1, 13), Tools.Maths.RNG.Next(1, 29)),
				Salary = Tools.Maths.Gamble(0.1) ? null : (decimal?)Tools.Maths.RNG.Next(20000, 200000),
				UIntField = (uint)Tools.Maths.RNG.Next(0, 1000),
				Supervisor = Tools.Maths.Gamble(0.5) ? true : false,
				StartWorkTime = DateTime.Today.AddHours(Tools.Maths.RNG.Next(10, 20))
			};
			if (Tools.Maths.Gamble(0.9))
				employee.Address = new Address {
					Street = string.Format("{0} {1} {2}", RandomStreetNumber(), RandomStreetName(), RandomStreetType()),
					City = RandomCity(),
					State = RandomState(),
					PostCode = RandomPostCode()
				};

			dataSource.AddEmployee(employee);
		}
		foreach (var employee in dataSource.AllEmployees)
			employee.Manager = dataSource.RandomEmployee();
	}

	// Compose the first optional location line.
	private string RandomLocation1() => string.Format("{0} {1} {2}", RandomStreetNumber(), RandomStreetName(), RandomStreetType());

	// Choose one demonstration street name.
	private string RandomStreetName() => _streets.Randomize().First();

	// Generate a bounded demonstration street number.
	private string RandomStreetNumber() => Tools.Maths.RNG.Next(1, 100).ToString();

	// Choose one demonstration street suffix.
	private string RandomStreetType() => _streetTypes.Randomize().First();

	// Compose the second optional location line.
	private string RandomLocation2() => string.Format("{0}, {1} {2}", RandomCity(), RandomState(), RandomPostCode());

	// Choose one demonstration city.
	private string RandomCity() => _cities.Randomize().First();

	// Choose one demonstration state.
	private string RandomState() => _states.Randomize().First();

	// Generate a four-digit demonstration postcode.
	private string RandomPostCode() => Tools.Maths.RNG.Next(1001, 10000).ToString();

	// Apply the selected CRUD capabilities to both the main grid and reference picker.
	private void FlagsCheckedListBox_SelectedValueChanged(object sender, EventArgs args) {
		var value = _flagsCheckedListBox.SelectedEnum;
		if (value != null) {
			_visualGrid.Capabilities = (DataSourceCapabilities)value;
			_visualGridDropDown.Capabilities = (DataSourceCapabilities)value;
		}
	}

	// Record deselection without assuming the old entity still exists.
	private void VisualGrid_EntityDeselected(VisualGrid arg1, object arg2)
		=> _textWriter.WriteLine("{0}: Entity Deselected - ID: {1}", arg1.Name, arg2 != null ? ((Employee)arg2).ID.ToString() : "(unknown)");

	// Record the actual employee selected by the grid.
	private void VisualGrid_EntitySelected(VisualGrid arg1, object arg2) => _textWriter.WriteLine("{0}: Entity Selected - ID: {1}", arg1.Name, ((Employee)arg2).ID);

	// Expose the edited property and its before/after values in the event trace.
	private void VisualGrid_EntityEditing(VisualGrid arg1, VisualEntityPropertyChangedEventArgs args)
		=> _textWriter.WriteLine("{0}: Entity Changing - ID: {1}, Property: {2}, Old Value: {3}, New Value: {4}", arg1.Name, ((Employee)args.Entity).ID, args.PropertyName, args.OldValue, args.NewValue);

	// Record a completed employee deletion.
	private void VisualGrid_EntityDeleted(VisualGrid arg1, object arg2) => _textWriter.WriteLine("{0}: Entity Deleted - ID: {1}", arg1.Name, ((Employee)arg2).ID);

	// Record a completed employee creation.
	private void VisualGrid_EntityCreated(VisualGrid arg1, object arg2) => _textWriter.WriteLine("{0}: Entity Created - ID: {1}", arg1.Name, ((Employee)arg2).ID);

	// Record a completed employee save.
	private void VisualGrid_EntityUpdated(VisualGrid arg1, object arg2) => _textWriter.WriteLine("{0}: Entity Updated - ID: {1}", arg1.Name, ((Employee)arg2).ID);

	// Enable the explicit data-source deletion failure demonstration.
	private void GenerateDeleteErrorCheckBox_CheckedChanged(object sender, EventArgs args) => _dataSource.GenerateDeleteError = _generateDeleteErrorCheckBox.Checked;

	// Enable the explicit data-source creation failure demonstration.
	private void GenerateCreateErrorCheckBox_CheckedChanged(object sender, EventArgs args) => _dataSource.GenerateCreateError = _generateCreateErrorCheckBox.Checked;

	// Enable the explicit data-source update failure demonstration.
	private void CreateUpdateErrorCheckBox_CheckedChanged(object sender, EventArgs args) => _dataSource.GenerateUpdateError = _generateUpdateErrorCheckBox.Checked;

	// Open the same employee source and bindings through the standalone modal editor.
	private async void VisualGridDialogButton_Click(object sender, EventArgs args)
		=> await RunDemoActionAsync(() => VisualGridDialog.ShowAsync(this, "Employees", _gridBindings, _flagsCheckedListBox.SelectedEnum != null ? (DataSourceCapabilities)_flagsCheckedListBox.SelectedEnum : DataSourceCapabilities.Default, _dataSource));

	// Show the employee chosen by the independent reference picker.
	private void VisualGridDropDown_EntitySelectionChanged(VisualGridDropDown arg1, object arg2) {
		var selectedEmployee = arg2 as Employee;
		_textWriter.WriteLine("{0}: Selected {1}", arg1.Name, selectedEmployee != null ? selectedEmployee.FirstName : "(None)");
	}

	// Select the first available employee through the grid selection contract.
	private void SelectFirstEntityButton_Click(object sender, EventArgs args) => _visualGrid.SelectedEntity = _dataSource.FirstEntity;

	// Toggle left-click deselection on the editable grid.
	private void LeftClickCheckBox_CheckedChanged(object sender, EventArgs args) => _visualGrid.LeftClickToDeselect = _leftClickCheckBox.Checked;

	// Toggle the editable grid's existing context menu.
	private void RightClickCheckBox_CheckedChanged(object sender, EventArgs args) => _visualGrid.RightClickForContextMenu = _rightClickCheckBox.Checked;

	// Refresh the current employee query through the owned error-reporting path.
	private async void RefreshGrid_Click(object sender, EventArgs args) => await RunDemoActionAsync(_visualGrid.RefreshGrid);

	// Compare fitted paging in the employee grid and reference picker.
	private async void AutoSizeCheckBox_CheckedChanged(object sender, EventArgs args) {
		if (Updating)
			return;
		_visualGrid.AutoPageSize = _autoSizeCheckBox.Checked;
		await RunDemoActionAsync(() => _visualGridDropDown.SetParametersAsync(_gridBindings, null, (DataSourceCapabilities)_flagsCheckedListBox.SelectedEnum, _dataSource, autoPageSize: _autoSizeCheckBox.Checked));
	}

	// Toggle selection of a newly created employee.
	private void AutoSelectOnCreateCheckBox_CheckedChanged_1(object sender, EventArgs args) => _visualGrid.AutoSelectOnCreate = _autoSelectOnCreateCheckBox.Checked;

	// Toggle editing on the configured editable columns.
	private void AllowCellEditingCheckBox_CheckedChanged(object sender, EventArgs args) => _visualGrid.AllowCellEditing = _allowCellEditingCheckBox.Checked;

	// Choose whole-query refresh after an employee update.
	private void RefreshEntireGridOnUpdateCheckBox_CheckedChanged(object sender, EventArgs args)
		=> _visualGrid.RefreshEntireGridOnUpdate = _refreshEntireGridOnUpdateCheckBox.Checked;

	// Choose whole-query refresh after an employee deletion.
	private void RefreshEntireGridOnDeleteCheckBox_CheckedChanged(object sender, EventArgs args)
		=> _visualGrid.RefreshEntireGridOnDelete = _refreshEntireGridOnDeleteCheckBox.Checked;

	// Apply the same loading-feedback choice to both employee presentations.
	private void SuppressLoadingIndicatorCheckedChanged(object sender, EventArgs args) {
		_visualGrid.SuppressLoadingIndicator = _suppressLoadingIndicatorCheckBox.Checked;
		_visualGridDropDown.Grid.SuppressLoadingIndicator = _suppressLoadingIndicatorCheckBox.Checked;
	}

	// Capture immutable synthetic values on a worker while retaining cancellation ownership.
	private async Task<LiveSample[]> CollectLiveSamplesAsync(CancellationToken cancellationToken) {
		// The source invokes capture on its worker; simulated latency leaves the dispatcher free for input and resize.
		await Task.Delay(150, cancellationToken).ConfigureAwait(false);
		_sampleThreadId.Value = Environment.CurrentManagedThreadId;
		var generation = NextLiveGeneration();
		var captured = DateTime.UtcNow;
		return Enumerable.Range(1, 500).Select(id => CreateLiveSample(id, generation, captured)).ToArray();
	}

	// Re-read one synthetic identity, including the deliberate missing-row demonstration.
	private LiveSample RefreshLiveSample(LiveSample sample) {
		_sampleThreadId.Value = Environment.CurrentManagedThreadId;
		return sample.Id == _disappearingSampleId.Value ? null : CreateLiveSample(sample.Id, NextLiveGeneration(), DateTime.UtcNow);
	}

	// Advances the capture generation that workers share.
	private long NextLiveGeneration() {
		using (_liveGeneration.EnterWriteScope())
			return ++_liveGeneration.Value;
	}

	// Construct a deterministic row from one capture generation.
	private LiveSample CreateLiveSample(int id, long generation, DateTime captured) {
		return new(id, $"Sample {id:D4}", (Math.Sin(id * 0.4 + generation * 0.2) + 1) * 50,
					(32 + id * 3 + generation % 40) * 1024 * 1024, generation, captured, _liveImages[(id - 1) % _liveImages.Length]);
	}

	// Request a complete capture through the existing admission path.
	private async void LiveRefreshClicked(object sender, EventArgs args) => await RunDemoActionAsync(RefreshLiveSnapshotAsync);

	private async void LivePageRefreshClicked(object sender, EventArgs args) => await RunDemoActionAsync(_liveGrid.RefreshGrid);

	// Re-read only the selected row.
	private async void RefreshSelectedLiveClicked(object sender, EventArgs args) {
		await RunDemoActionAsync(async () => { await RefreshSelectedLiveRowAsync(); });
	}

	// Demonstrate a selected identity disappearing from the source.
	private async void RemoveSelectedLiveClicked(object sender, EventArgs args) {
		await RunDemoActionAsync(async () => { await RefreshSelectedLiveRowAsync(disappear: true); });
	}

	// Show the selected sample read-only; the dialog offers only OK and Copy.
	private async void InspectSelectedLiveClicked(object sender, EventArgs args) {
		await RunDemoActionAsync(async () => {
			if (_liveGrid.SelectedEntity is LiveSample sample)
				await VisualEntityEditorDialog.ShowReadOnlyAsync(this, $"Snapshot Sample {sample.Id}", sample);
		});
	}

	// Select the first row in the current visible snapshot.
	private void SelectFirstLiveClicked(object sender, EventArgs args) => _liveGrid.SelectedEntity = _liveGrid.VisibleEntities.FirstOrDefault();

	// Publish the completed snapshot and update native status on the owner dispatcher.
	private async Task RefreshLiveSnapshotCoreAsync() {
		await _liveSource.RefreshAsync(_liveCancellation.Token);
		await _liveGrid.RefreshDataSourceAsync(_liveCancellation.Token);
		if (!IsDisposed)
			UpdateLiveStatus();
	}

	// Describe the published generation and keep row actions aligned with actual selection.
	private void UpdateLiveStatus() {
		_liveStatus.Text = $"Synthetic Capture {_liveGeneration.Value:N0} • {_liveSource.Count:N0} Rows • Capture Thread {_sampleThreadId.Value} • UI Thread {Environment.CurrentManagedThreadId}"
			+ "\r\nSelect a row, keep clicking or resize during live updates. Search, sorting and the footer operate on the published snapshot. Disappearing rows return in the next full capture.";
		_refreshSelectedLiveButton.Enabled = _removeSelectedLiveButton.Enabled = _inspectSelectedLiveButton.Enabled = _liveGrid.SelectedEntity != null;
	}

	// Enable periodic capture only on the explicit live-updates choice.
	private void LiveUpdatesChanged(object sender, EventArgs args) => UpdateLiveSourcePolicy();

	private void LiveSourcePolicyChanged(object sender, EventArgs args) => UpdateLiveSourcePolicy();

	private void UpdateLiveSourcePolicy() {
		if (_liveSource == null || _liveDisposed)
			return;
		_liveSource.AutoRefresh = _liveUpdatesCheckBox.Checked;
		_liveSource.Enabled = _liveInitialized && Visible && _contentTabs.SelectedTab == _liveTab;
	}

	protected override void OnDestroyScreen() {
		EndLiveSource();
		base.OnDestroyScreen();
	}

	private void EndLiveSource() {
		if (_liveDisposed)
			return;
		_liveDisposed = true;
		if (_liveSource != null)
			_liveSource.Enabled = false;
		var presentation = _liveGrid?.RefreshCompletion ?? Task.CompletedTask;
		DisposalCompletion = ReleaseLiveSourceAsync(presentation);
		_ = DisposalCompletion.ContinueWith(task => {
			Tools.Exceptions.ExecuteIgnoringException(() => SystemLog.Logger.Exception(task.Exception, "Could not finalize the live grid demonstration."));
		}, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
	}

	private async Task ReleaseLiveSourceAsync(Task presentation) {
		var cancellation = _liveCancellation.CancelAsync();
		if (_liveSource != null)
			await _liveSource.DisposeAsync().ConfigureAwait(false);
		await cancellation.ConfigureAwait(false);
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => Task.WhenAll(_liveWork, presentation)).ConfigureAwait(false);
		_liveCancellation.Dispose();
		if (_liveImages != null)
			foreach (var image in _liveImages)
				image.Dispose();
		if (error != null && error is not OperationCanceledException)
			System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
	}

	// Keep selected-row actions available only while the grid has a real entity.
	private void LiveSelectionChanged(VisualGrid sender, object entity)
		=> _refreshSelectedLiveButton.Enabled = _removeSelectedLiveButton.Enabled = _inspectSelectedLiveButton.Enabled = _liveGrid.SelectedEntity != null;

	// Apply the laboratory presentation choices, then refresh the current immutable snapshot.
	private async void LivePresentationChanged(object sender, EventArgs args) {
		if (_liveSource == null || _liveImageAlignment.SelectedIndex < 0 || _liveImageResize.SelectedIndex < 0 || _liveTitleAlignment.SelectedIndex < 0)
			return;
		_liveGrid.GridTitleAlignment = new[] { ContentAlignment.MiddleLeft, ContentAlignment.MiddleCenter, ContentAlignment.MiddleRight }[_liveTitleAlignment.SelectedIndex];
		_liveImageColumn.ImageAlignment = (ResizeAlignment)(_liveImageAlignment.SelectedIndex + 1);
		_liveImageColumn.ImageResizeMethod = _liveImageResize.SelectedIndex == 0 ? null : (ResizeMethod)_liveImageResize.SelectedIndex;
		_liveGrid.PrepareReadOnlyCellsInBackground = _prepareLiveCellsCheckBox.Checked;
		_liveGrid.AutoSizeRowsOnRefresh = _measureLiveRowsCheckBox.Checked;
		_liveGrid.SuppressLoadingIndicator = !_liveLoadingFeedbackCheckBox.Checked;
		_liveGrid.SelectOnMouseUp = _liveMouseUpCheckBox.Checked;
		_liveGrid.LeftClickToDeselect = _liveToggleSelectionCheckBox.Checked;
		_liveGrid.RowStyleProvider = _liveRowStylesCheckBox.Checked ? ColorLiveSample : null;
		if (_loaded)
			await RunDemoActionAsync(_liveGrid.RefreshGrid);
	}

	private static VisualGridRowStyle ColorLiveSample(object entity)
		=> entity is LiveSample { Load: >= 75 } ? new VisualGridRowStyle(Color.DarkRed, Color.MistyRose) : default;

	// Apply a deliberate mode selection without feeding restored Options values back as edits.
	private async void LivePageModeChanged(object sender, EventArgs args) {
		if (Updating || _livePageMode.SelectedIndex < 0)
			return;
		_liveGrid.PageMode = (VisualGridPageMode)_livePageMode.SelectedIndex;
		if (_loaded)
			await RunDemoActionAsync(_liveGrid.RefreshGrid);
	}

	// Keep native asynchronous command errors and lifetime cancellation with the screen.
	private async Task RunDemoActionAsync(Func<Task> action) {
		try {
			await action();
		} catch (OperationCanceledException) when (_liveCancellation.IsCancellationRequested) {
		} catch (Exception error) {
			if (!IsDisposed)
				await ExceptionDialog.ShowAsync(this, error);
		}
	}

	// Refresh the laboratory selector from the grid before opening its mode list.
	private void LivePageModeDropDown(object sender, EventArgs args) => _livePageMode.SelectedIndex = (int)_liveGrid.PageMode;

	/// <summary>An immutable published row that borrows its image from the owning screen.</summary>
	public sealed record LiveSample(int Id, string Name, double Load, long Bytes, long Generation, DateTime CapturedUtc, Image Icon);

	/// <summary>One synthetic capture: the list fetched on load by the screen's worker collector, with its keyed row refresh.</summary>
	private sealed class LiveSampleDataSource : AsyncListDataSource<LiveSample> {
		private readonly VisualGridTestScreen _owner;

		public LiveSampleDataSource(VisualGridTestScreen owner) {
			_owner = owner;
			DefaultSortProperty = nameof(LiveSample.Id);
		}

		public LiveSampleDataSource(VisualGridTestScreen owner, IEnumerable<LiveSample> rows)
			: base(rows) {
			_owner = owner;
			DefaultSortProperty = nameof(LiveSample.Id);
		}

		public override DataSourceCapabilities Capabilities => DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify;

		protected override async Task<IEnumerable<LiveSample>> FetchAsync(CancellationToken cancellationToken)
			=> await _owner.CollectLiveSamplesAsync(cancellationToken).ConfigureAwait(false);

		protected override Task<LiveSample> RefreshMethodAsync(LiveSample entity) => Task.FromResult(_owner.RefreshLiveSample(entity));
	}

	/// <summary>Independent reusable column/paging values for the editable and live grids.</summary>
	[UserEditable]
	public class VisualGridShowcaseSettings : SettingsObject {
		/// <summary>The editable employee table's ordinary VisualGrid settings.</summary>
		[DisplayName("Editable records grid")]
		public VisualGridSettings RecordsGrid { get; set; }

		/// <summary>The live read-only snapshot table's separate ordinary settings.</summary>
		[DisplayName("Live snapshot grid")]
		public VisualGridSettings LiveGrid { get; set; }

		/// <summary>Restores both grids' complete declared schemas and page defaults.</summary>
		public override void RestoreDefaultValues() {
			base.RestoreDefaultValues();
			RecordsGrid = CreateRecordsGrid();
			LiveGrid = CreateLiveGrid();
		}

		// The editable laboratory uses the same value-only declaration for activation and Reset.
		private static VisualGridSettings CreateRecordsGrid() {
			return new VisualGridSettings {
				PageMode = VisualGridPageMode.Paged,
				PageSize = 25,
				Columns = new[] {
					new ApplicationGridColumnPreferences { Key = "ID", Title = "ID" },
					new ApplicationGridColumnPreferences { Key = "Name", Title = "Name" },
					new ApplicationGridColumnPreferences { Key = "DateOfBirth", Title = "DOB" },
					new ApplicationGridColumnPreferences { Key = "Salary", Title = "Salary" },
					new ApplicationGridColumnPreferences { Key = "UIntField", Title = "Unsigned Int Field" },
					new ApplicationGridColumnPreferences { Key = "Supervisor", Title = "Supervisor" },
					new ApplicationGridColumnPreferences { Key = "StartWorkTime", Title = "Start Work Time" },
					new ApplicationGridColumnPreferences { Key = "Address", Title = "Address (Street)" },
					new ApplicationGridColumnPreferences { Key = "Location", Title = "Location" },
					new ApplicationGridColumnPreferences { Key = "Notes", Title = "Notes" },
					new ApplicationGridColumnPreferences { Key = "Manager", Title = "Manager" },
					new ApplicationGridColumnPreferences { Key = "EditCommand", Title = "Edit" }
				}
			};
		}

		// The independent live snapshot table retains its original schema and Auto mode.
		private static VisualGridSettings CreateLiveGrid() {
			return new VisualGridSettings {
				PageMode = VisualGridPageMode.Auto,
				PageSize = 25,
				Columns = new[] {
					new ApplicationGridColumnPreferences { Key = "Icon", Title = "Image" },
					new ApplicationGridColumnPreferences { Key = "Id", Title = "ID" },
					new ApplicationGridColumnPreferences { Key = "Name", Title = "Name" },
					new ApplicationGridColumnPreferences { Key = "Load", Title = "Load (%)" },
					new ApplicationGridColumnPreferences { Key = "Bytes", Title = "Bytes" },
					new ApplicationGridColumnPreferences { Key = "Generation", Title = "Generation" },
					new ApplicationGridColumnPreferences { Key = "CapturedUtc", Title = "Captured (UTC)" }
				}
			};
		}
	}
}

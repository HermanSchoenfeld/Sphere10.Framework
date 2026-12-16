// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.AspNetCore.Blazor;

/// <summary>Maintains one grid's query, selection and edit buffer and serializes calls to its data source.</summary>
/// <typeparam name="TItem">The row type queried, selected and edited by this controller.</typeparam>
/// <remarks>
/// Each nested grid uses a separate controller. Compatible child-source replacements retain the current rows until a new page succeeds,
/// keeping those rows paired with the source that returned them. Edits remain buffered until an explicit save.
/// Asynchronous disposal waits for admitted source calls to finish. The data source remains owned by the caller.
/// Source calls are admitted one at a time by a gate. A source may raise its change notification on any thread, so the query version,
/// the notification flags, the owner's context and the disposal mark are kept under a lock that the renderer and the notification share.
/// </remarks>
public class BlazorGridController<TItem> : BlazorGridControllerBase<TItem> {
	private readonly AsyncSynchronizedGate _operations = new();
	private readonly SynchronizedObject _lock = new();
	private IDataSource<TItem> _source;
	private IDataSource<TItem> _itemsSource;
	private DataSourceCapabilities _allowedCapabilities;
	private DataSourceCapabilities _capabilities;
	private TItem[] _items = Array.Empty<TItem>();
	private BlazorGridColumn<TItem>[] _columns = Array.Empty<BlazorGridColumn<TItem>>();
	private IEqualityComparer<TItem> _entityComparer = ComparerFactory.Default.GetEqualityComparer<TItem>();
	private string[] _validationErrors = Array.Empty<string>();
	private Task _pendingRead = Task.CompletedTask;
	private TaskCompletionSource _readCompletion;
	private EditSession _edit;
	private TItem _selectedItem;
	private bool _hasSelection;
	private bool _isLoading;
	private bool _isRefreshing;
	private bool _hasLoaded;
	private bool _isSaving;
	private bool _disposed;
	private int _currentPage;
	private int _manualPageSize = 10;
	private int _viewportPageSize = 10;
	private BlazorGridPageMode _pageMode;
	private int _totalCount;
	private long _queryVersion;
	private long _configurationVersion;
	private long _writeVersion;
	private long _viewVersion;
	private string _searchTerm = string.Empty;
	private string _sortProperty;
	private SortDirection _sortDirection;
	private string _errorMessage;
	private SynchronizationContext _ownerContext;
	private IDataSource<TItem> _notifyingSource;
	private EventHandlerEx _sourceChangedHandler;
	private bool _sourceNotificationQueued;
	private bool _sourceChangePending;

	public override TItem[] Items => Tools.Array.Clone(_items);

	public override int CurrentPage => _currentPage;

	public override int PageSize => !UsesPages ? int.MaxValue : _pageMode == BlazorGridPageMode.Auto ? _viewportPageSize : _manualPageSize;

	public override int ManualPageSize => _manualPageSize;

	public override BlazorGridPageMode PageMode => _pageMode;

	public override int TotalCount => _totalCount;

	// A targeted removal retains the current page until the next complete query can load its replacement.
	public override int TotalPages => UsesPages ? Math.Max(_currentPage + 1, Math.Max(1, (int)(((long)_totalCount + PageSize - 1) / PageSize))) : 1;

	public override DataSourceCapabilities Capabilities => ReferenceEquals(_itemsSource, _source) ? _capabilities
		: _capabilities & (DataSourceCapabilities.ReadOnly | DataSourceCapabilities.CanNotify);

	public override string SearchTerm => _searchTerm;

	public override string SortProperty => _sortProperty;

	public override SortDirection SortDirection => _sortDirection;

	public override bool IsLoading => _isLoading;

	public override bool IsRefreshing => _isRefreshing;

	public override bool IsSaving => _isSaving;

	public override bool HasSelection => _hasSelection;

	public override TItem SelectedItem => _selectedItem;

	public override bool IsEditing => _edit != null;

	public override bool IsNewItem => _edit?.IsNew ?? false;

	public override TItem EditingItem => _edit == null ? default : _edit.Item;

	public override string[] ValidationErrors => Tools.Array.Clone(_validationErrors);

	public override string ErrorMessage => _errorMessage;

	public override BlazorGridColumn<TItem>[] Columns {
		get => Tools.Array.Clone(_columns);
		set {
			EnsureUsable();
			Guard.ArgumentNotNull(value, nameof(value));
			Guard.Argument(value.All(column => column != null), nameof(value), "Columns cannot contain null.");
			if (_columns.SequenceEqual(value))
				return;
			_columns = Tools.Array.Clone(value);
			InvalidateEdit();
			ClearProblems();
			OnChanged();
		}
	}

	public override IEqualityComparer<TItem> EntityComparer {
		get => _entityComparer;
		set {
			EnsureNoDraft();
			Guard.ArgumentNotNull(value, nameof(value));
			_entityComparer = value;
			ReconcileSelection();
			OnChanged();
		}
	}

	private bool UsesPages => HasCapability(DataSourceCapabilities.CanPage) && _pageMode != BlazorGridPageMode.Single;

	// The version of the latest query. A source's notification advances it from its own thread.
	private long QueryVersion {
		get {
			using (_lock.EnterReadScope())
				return _queryVersion;
		}
	}

	public override Task BindAsync(IDataSource<TItem> source, DataSourceCapabilities allowedCapabilities, int pageSize) => BindAsync(source, allowedCapabilities, pageSize, _pageMode);

	public override Task BindAsync(IDataSource<TItem> source, DataSourceCapabilities allowedCapabilities, int pageSize, BlazorGridPageMode pageMode)
		=> BindAsync(source, allowedCapabilities, pageSize, pageMode, null);

	/// <summary>Seeds restored query values before the first read while preserving the ordinary bind contract.</summary>
	public override Task BindAsync(IDataSource<TItem> source, DataSourceCapabilities allowedCapabilities, int pageSize, BlazorGridPageMode pageMode, BlazorGridSettings initialSettings) {
		EnsureUsable();
		using (_lock.EnterWriteScope())
			_ownerContext ??= SynchronizationContext.Current;
		Guard.ArgumentInRange(pageSize, 1, 9999, nameof(pageSize));
		ValidatePageMode(pageMode);
		if (initialSettings == null && ReferenceEquals(_source, source) && _allowedCapabilities == allowedCapabilities && _manualPageSize == pageSize && _pageMode == pageMode)
			return _pendingRead;
		ReleaseSourceNotifications();
		_source = source;
		_allowedCapabilities = allowedCapabilities;
		_manualPageSize = pageSize;
		_viewportPageSize = pageSize;
		_pageMode = pageMode;
		_hasLoaded = false;
		_capabilities = 0;
		_currentPage = 0;
		_totalCount = 0;
		_searchTerm = string.Empty;
		_sortProperty = null;
		_sortDirection = SortDirection.None;
		_items = Array.Empty<TItem>();
		_itemsSource = source;
		ClearSelectionCore();
		InvalidateEdit();
		if (initialSettings != null)
			ApplyViewSettingsCore(initialSettings);
		return QueueReadAsync();
	}

	public override Task RefreshAsync() => RefreshAsync(true);

	public override Task RefreshAsync(bool showLoadingIndicator) {
		EnsureNoDraft();
		return QueueReadAsync(showLoadingIndicator);
	}

	public override Task SetPageAsync(int page) {
		EnsureNoDraft();
		Guard.ArgumentGTE(page, 0, nameof(page));
		if (!RequireCapability(DataSourceCapabilities.CanPage) || !UsesPages)
			return Task.CompletedTask;
		_currentPage = Math.Min(page, TotalPages - 1);
		ClearVisibleItems();
		return QueueReadAsync();
	}

	public override Task SetPageSizeAsync(int pageSize) {
		EnsureNoDraft();
		Guard.ArgumentInRange(pageSize, 1, 9999, nameof(pageSize));
		if (_manualPageSize == pageSize)
			return _pendingRead;
		_manualPageSize = pageSize;
		if (_pageMode != BlazorGridPageMode.Paged || !UsesPages) {
			OnChanged();
			return Task.CompletedTask;
		}
		_currentPage = 0;
		ClearVisibleItems();
		return QueueReadAsync();
	}

	public override Task SetPageModeAsync(BlazorGridPageMode pageMode) {
		EnsureNoDraft();
		ValidatePageMode(pageMode);
		if (_pageMode == pageMode)
			return _pendingRead;
		_pageMode = pageMode;
		_currentPage = 0;
		ClearVisibleItems();
		return QueueReadAsync();
	}

	public override Task SetViewportPageSizeAsync(int pageSize) {
		EnsureNoDraft();
		Guard.ArgumentInRange(pageSize, 1, 9999, nameof(pageSize));
		if (_viewportPageSize == pageSize)
			return _pendingRead;
		var firstItem = (long)_currentPage * PageSize;
		_viewportPageSize = pageSize;
		if (_pageMode != BlazorGridPageMode.Auto || !UsesPages)
			return Task.CompletedTask;
		_currentPage = (int)Math.Min(int.MaxValue, firstItem / pageSize);
		// A viewport measurement is a silent query: keep committed rows and their latest selection available until publication.
		return QueueReadAsync(false);
	}

	public override Task ApplyViewSettingsAsync(BlazorGridSettings settings) {
		EnsureNoDraft();
		Guard.ArgumentNotNull(settings, nameof(settings));
		ApplyViewSettingsCore(settings);
		ClearVisibleItems();
		return QueueReadAsync();
	}

	public override async Task<TItem[]> ReadFilteredEntitiesAsync(CancellationToken cancellationToken = default) {
		EnsureUsable();
		cancellationToken.ThrowIfCancellationRequested();
		var source = _source;
		var search = _searchTerm;
		var sort = _sortProperty;
		var direction = _sortDirection;
		var allowed = _allowedCapabilities;
		var configuration = _configurationVersion;
		if (source == null || !HasCapability(DataSourceCapabilities.CanRead))
			return Array.Empty<TItem>();
		using var operation = await _operations.EnterScopeAsync(cancellationToken);
		EnsureBindingCurrent();
		var available = await source.CapabilitiesAsync;
		EnsureBindingCurrent();
		if ((available & allowed & DataSourceCapabilities.CanRead) != DataSourceCapabilities.CanRead)
			return Array.Empty<TItem>();
		var result = await source.ReadRangeAsync(search, int.MaxValue, 0, sort, direction);
		EnsureBindingCurrent();
		var items = (result.Items ?? Array.Empty<TItem>()).ToArray();
		EnsureBindingCurrent();
		return items;

		void EnsureBindingCurrent() {
			cancellationToken.ThrowIfCancellationRequested();
			if (!IsCurrentConfiguration(configuration) || !ReferenceEquals(_source, source))
				throw new OperationCanceledException("The grid's data binding changed or the grid was disposed before the filtered read completed.");
		}
	}

	/// <summary>Refreshes visible rows in place through the source. Null replacements remove their rows without deleting from the source.</summary>
	public override Task RefreshRowsAsync(IEnumerable<TItem> entities) => RefreshRowsCoreAsync(entities);

	public override Task<bool> RefreshEntityAsync(TItem entity) {
		Guard.Argument(entity is not null, nameof(entity), "An entity is required.");
		return RefreshRowsCoreAsync(new[] { entity });
	}

	public override Task<bool> RefreshSelectedEntityAsync() {
		EnsureNoDraft();
		return _hasSelection ? RefreshEntityAsync(_selectedItem) : Task.FromResult(false);
	}

	/// <summary>Removes matching visible rows without invoking source persistence or requerying the page.</summary>
	public override void RemoveRows(IEnumerable<TItem> entities) {
		EnsureNoDraft();
		Guard.ArgumentNotNull(entities, nameof(entities));
		var removed = entities.ToArray();
		Guard.Argument(removed.All(entity => entity is not null), nameof(entities), "Entities cannot contain null.");
		var retained = _items.Where(item => !removed.Any(entity => _entityComparer.Equals(item, entity))).ToArray();
		if (retained.Length == _items.Length)
			return;
		_totalCount = Math.Max(0, _totalCount - (_items.Length - retained.Length));
		_items = retained;
		_viewVersion++;
		ReconcileSelection();
		OnChanged();
	}

	public override Task SearchAsync(string searchTerm) {
		EnsureNoDraft();
		if (!RequireCapability(DataSourceCapabilities.CanSearch))
			return Task.CompletedTask;
		_searchTerm = searchTerm ?? string.Empty;
		_currentPage = 0;
		ClearVisibleItems();
		return QueueReadAsync();
	}

	public override Task SortAsync(string property, SortDirection direction) {
		EnsureNoDraft();
		Guard.Argument(direction is SortDirection.None or SortDirection.Ascending or SortDirection.Descending, nameof(direction), "Unknown sort direction.");
		if (!RequireCapability(DataSourceCapabilities.CanSort))
			return Task.CompletedTask;
		Guard.Argument(direction == SortDirection.None || !string.IsNullOrWhiteSpace(property), nameof(property), "A sort property is required.");
		_sortProperty = direction == SortDirection.None ? null : property;
		_sortDirection = direction;
		ClearVisibleItems();
		return QueueReadAsync();
	}

	public override void Select(TItem item) {
		EnsureNoDraft();
		var index = FindVisibleIndex(item);
		Guard.Argument(index >= 0, nameof(item), "Only a visible item can be selected.");
		_selectedItem = _items[index];
		_hasSelection = true;
		OnChanged();
	}

	public override void ClearSelection() {
		EnsureNoDraft();
		ClearSelectionCore();
		OnChanged();
	}

	public override void BeginCreate() {
		EnsureNoDraft();
		Guard.Ensure(!_isLoading, "Wait for loading to finish before editing.");
		if (!RequireCapability(DataSourceCapabilities.CanCreate))
			return;
		ClearSelectionCore();
		BeginEditCore(() => _source.New(), true);
	}

	public override void BeginEdit(TItem item) {
		EnsureNoDraft();
		Guard.Ensure(!_isLoading, "Wait for loading to finish before editing.");
		if (!RequireCapability(DataSourceCapabilities.CanUpdate))
			return;
		var index = FindVisibleIndex(item);
		Guard.Argument(index >= 0, nameof(item), "Only a visible item can be edited.");
		_selectedItem = _items[index];
		_hasSelection = true;
		BeginEditCore(() => _items[index], false);
	}

	public override void SetEditValue(BlazorGridColumn<TItem> column, object value) {
		EnsureUsable();
		Guard.Ensure(_edit != null && !_isSaving, "Begin an edit before changing values.");
		Guard.ArgumentNotNull(column, nameof(column));
		Guard.Argument(_edit.Values.ContainsKey(column), nameof(column), "The column is not editable for this item.");
		_edit.Values[column] = value;
		ClearProblems();
		OnChanged();
	}

	public override object GetEditValue(BlazorGridColumn<TItem> column) {
		EnsureUsable();
		Guard.ArgumentNotNull(column, nameof(column));
		Guard.Ensure(_edit != null, "There is no edit in progress.");
		return _edit.Values.TryGetValue(column, out var value) ? value : column.PropertyValue(_edit.Item);
	}

	public override void CancelEdit() {
		EnsureUsable();
		Guard.Ensure(!_isSaving, "Wait for the save to finish before cancelling.");
		_edit = null;
		ClearProblems();
		OnChanged();
		QueueSourceNotification();
	}

	public override async Task<bool> SaveAsync() {
		EnsureUsable();
		if (_edit == null || _isSaving)
			return false;
		var edit = _edit;
		var source = _source;
		var configuration = _configurationVersion;
		if (!RequireCapability(edit.IsNew ? DataSourceCapabilities.CanCreate : DataSourceCapabilities.CanUpdate))
			return false;
		var write = BeginWrite();
		var saved = false;
		using (Tools.Scope.ExecuteOnDispose(() => EndWrite(write))) {
			using var operation = await _operations.EnterScopeAsync();
			if (!IsCurrentEdit(edit, configuration))
				return false;
			var applied = new List<BlazorGridColumn<TItem>>();
			var committed = false;
			using var rollback = Tools.Scope.ExecuteOnDispose(() => {
				if (!committed)
					RestoreValues(edit, applied);
			});
			var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => {
				var available = await source.CapabilitiesAsync;
				if (!IsCurrentEdit(edit, configuration))
					return;
				_capabilities = EffectiveCapabilities(available);
				if (!RequireCapability(edit.IsNew ? DataSourceCapabilities.CanCreate : DataSourceCapabilities.CanUpdate)) {
					InvalidateEdit();
					OnChanged();
					return;
				}
				// Apply only changed buffered values; referenced objects retain their identity.
				foreach (var value in edit.Values.Where(value => ValuesDiffer(edit.OriginalValues[value.Key], value.Value))) {
					Guard.Ensure(value.Key.CanEdit(edit.Item), $"{value.Key.ColumnName} is no longer editable.");
					applied.Add(value.Key);
					value.Key.SetPropertyValue(edit.Item, value.Value);
				}
				var validation = await source.ValidateAsync(edit.Item, edit.IsNew ? CrudAction.Create : CrudAction.Update);
				if (!IsCurrentEdit(edit, configuration))
					return;
				if (!AcceptValidation(validation))
					return;
				var currentCapabilities = await source.CapabilitiesAsync;
				if (!IsCurrentEdit(edit, configuration))
					return;
				_capabilities = EffectiveCapabilities(currentCapabilities);
				if (!RequireCapability(edit.IsNew ? DataSourceCapabilities.CanCreate : DataSourceCapabilities.CanUpdate)) {
					_edit = null;
					return;
				}
				if (edit.IsNew)
					await source.CreateAsync(edit.Item);
				else
					await source.UpdateAsync(edit.Item);
				committed = true;
				if (!IsCurrentEdit(edit, configuration))
					return;
				_edit = null;
				saved = true;
			});
			if (error != null) {
				if (IsCurrentEdit(edit, configuration))
					_errorMessage = error.ToUserMessage();
			}
		}
		if (saved)
			await QueueReadAsync();
		else
			QueueSourceNotification();
		return saved;
	}

	public override async Task<bool> DeleteAsync() {
		EnsureNoDraft();
		if (!_hasSelection || !RequireCapability(DataSourceCapabilities.CanDelete))
			return false;
		var item = _selectedItem;
		var source = _source;
		var configuration = _configurationVersion;
		var write = BeginWrite();
		var deleted = false;
		using (Tools.Scope.ExecuteOnDispose(() => EndWrite(write))) {
			using var operation = await _operations.EnterScopeAsync();
			if (!IsCurrentConfiguration(configuration))
				return false;
			var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => {
				var available = await source.CapabilitiesAsync;
				if (!IsCurrentConfiguration(configuration))
					return;
				_capabilities = EffectiveCapabilities(available);
				if (!RequireCapability(DataSourceCapabilities.CanDelete))
					return;
				var validation = await source.ValidateAsync(item, CrudAction.Delete);
				if (!IsCurrentConfiguration(configuration) || !AcceptValidation(validation))
					return;
				var currentCapabilities = await source.CapabilitiesAsync;
				if (!IsCurrentConfiguration(configuration))
					return;
				_capabilities = EffectiveCapabilities(currentCapabilities);
				if (!RequireCapability(DataSourceCapabilities.CanDelete))
					return;
				await source.DeleteAsync(item);
				if (!IsCurrentConfiguration(configuration))
					return;
				ClearSelectionCore();
				deleted = true;
			});
			if (error != null) {
				if (IsCurrentConfiguration(configuration))
					_errorMessage = error.ToUserMessage();
			}
		}
		if (deleted)
			await QueueReadAsync();
		else
			QueueSourceNotification();
		return deleted;
	}

	internal IDataSource<TItem> ItemsSource => _itemsSource;

	internal long ViewVersion => _viewVersion;

	// Replaces a compatible hierarchy view while retaining its query, rows and selection until the new read completes.
	internal Task ReplaceSourceAsync(IDataSource<TItem> source) {
		EnsureUsable();
		Guard.ArgumentNotNull(source, nameof(source));
		ReleaseSourceNotifications();
		_source = source;
		InvalidateEdit();
		return QueueReadAsync(false);
	}

	protected override void DisposeInternal() {
		// A notification that arrives from now on finds the controller disposed and its query outdated
		if (_disposed)
			return;
		using (_lock.EnterWriteScope()) {
			_disposed = true;
			_ownerContext = null;
			_queryVersion++;
		}
		ReleaseSourceNotifications();
		InvalidateEdit();
		_source = null;
		_itemsSource = null;
		_items = Array.Empty<TItem>();
		_isLoading = false;
		_isRefreshing = false;
		ClearSelectionCore();
		// Outstanding source calls cannot be cancelled; their completions release the gate and are ignored.
	}

	protected override async ValueTask DisposeInternalAsync() {
		// The admitted source calls end before the gate admits the disposal, which then lets go at once
		DisposeInternal();
		await _pendingRead;
		using var drained = await _operations.EnterScopeAsync();
	}

	// Query capabilities are checked again by ReadAsync before the source is called, including the first restored query.
	private void ApplyViewSettingsCore(BlazorGridSettings settings) {
		_manualPageSize = Math.Clamp(settings.PageSize, 1, 9999);
		_pageMode = settings.PageMode is BlazorGridPageMode.Paged or BlazorGridPageMode.Auto or BlazorGridPageMode.Single ? settings.PageMode : BlazorGridPageMode.Paged;
		_currentPage = _pageMode == BlazorGridPageMode.Single ? 0 : Math.Clamp(settings.PageNumber, 0, int.MaxValue - 1);
		var sort = (_allowedCapabilities & DataSourceCapabilities.CanSort) == DataSourceCapabilities.CanSort
			&& !string.IsNullOrWhiteSpace(settings.SortColumnName)
			&& _columns.Any(column => column.SortName == settings.SortColumnName)
			&& settings.SortDirection is SortDirection.Ascending or SortDirection.Descending;
		_sortProperty = sort ? settings.SortColumnName : null;
		_sortDirection = sort ? settings.SortDirection : SortDirection.None;
	}

	private Task QueueReadAsync(bool showLoadingIndicator = true) {
		using (_lock.EnterWriteScope())
			_queryVersion++;
		_isLoading |= showLoadingIndicator || !_hasLoaded;
		_isRefreshing = true;
		ClearProblems();
		if (_readCompletion == null) {
			_readCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			_pendingRead = _readCompletion.Task;
			OnChanged();
			// The worker routes every completion/failure to the shared task returned to all callers.
			_ = DrainReadsAsync(_readCompletion);
		} else {
			OnChanged();
		}
		return _pendingRead;
	}

	private async Task DrainReadsAsync(TaskCompletionSource completion) {
		try {
			while (!_disposed && _edit == null) {
				var version = QueryVersion;
				await ReadAsync(version);
				if (version == QueryVersion)
					break;
			}
			_readCompletion = null;
			_isLoading = false;
			_isRefreshing = false;
			if (!_disposed)
				OnChanged();
			completion.TrySetResult();
		} catch (Exception error) {
			_readCompletion = null;
			_isLoading = false;
			_isRefreshing = false;
			completion.TrySetException(error);
		}
	}

	private async Task ReadAsync(long version) {
		using var operation = await _operations.EnterScopeAsync();

		// The read takes over a pending change of the source
		if (!IsCurrentQuery(version))
			return;
		var source = _source;
		bool sourceChanged;
		using (_lock.EnterWriteScope()) {
			sourceChanged = _sourceChangePending;
			_sourceChangePending = false;
		}
		var view = _viewVersion;
		if (source == null)
			return;
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			var capabilities = await source.CapabilitiesAsync;
			if (!IsCurrentQuery(version))
				return;
			_capabilities = EffectiveCapabilities(capabilities);
			ObserveSourceNotifications(source, capabilities);
			if (!HasCapability(DataSourceCapabilities.CanRead)) {
				ClearVisibleItems();
				_totalCount = 0;
				_currentPage = 0;
				_hasLoaded = true;
				return;
			}
			if (!HasCapability(DataSourceCapabilities.CanSearch))
				_searchTerm = string.Empty;
			if (!HasCapability(DataSourceCapabilities.CanSort)) {
				_sortProperty = null;
				_sortDirection = SortDirection.None;
			}
			var canPage = UsesPages;
			var page = canPage ? _currentPage : 0;
			var pageSize = PageSize;
			var result = await source.ReadRangeAsync(_searchTerm, pageSize, page, _sortProperty, _sortDirection);
			if (!IsCurrentQuery(version) || _edit != null || view != _viewVersion)
				return;
			Guard.Ensure(result.TotalCount >= 0, "The data source returned a negative total count.");
			var totalPages = canPage ? Math.Max(1, (int)(((long)result.TotalCount + pageSize - 1) / pageSize)) : 1;
			var lastPage = totalPages - 1;
			// Some sources report an empty obsolete page after the last row is deleted.
			if (canPage && result.TotalCount > 0 && result.Page > lastPage) {
				result = await source.ReadRangeAsync(_searchTerm, pageSize, lastPage, _sortProperty, _sortDirection);
				if (!IsCurrentQuery(version) || _edit != null || view != _viewVersion)
					return;
			}
			var previousHierarchy = _itemsSource as IHierarchicalDataSource<TItem>;
			var hierarchy = source as IHierarchicalDataSource<TItem>;
			var transferSelection = _hasSelection && previousHierarchy != null && hierarchy != null && !ReferenceEquals(previousHierarchy, hierarchy);
			var selectedKey = transferSelection ? previousHierarchy.GetNodeKey(_selectedItem) : null;
			_items = (result.Items ?? Array.Empty<TItem>()).ToArray();
			_itemsSource = source;
			_totalCount = Math.Max(0, result.TotalCount);
			var actualPages = canPage ? Math.Max(1, (int)(((long)_totalCount + pageSize - 1) / pageSize)) : 1;
			_currentPage = canPage ? Math.Clamp(result.Page, 0, actualPages - 1) : 0;
			_hasLoaded = true;
			_viewVersion++;
			if (transferSelection) {
				var selectedIndex = System.Array.FindIndex(_items, item => Equals(hierarchy.GetNodeKey(item), selectedKey));
				if (selectedIndex >= 0)
					_selectedItem = _items[selectedIndex];
				else
					ClearSelectionCore();
			} else {
				ReconcileSelection();
			}
		});
		if (error != null) {
			if (IsCurrentQuery(version))
				_errorMessage = error.ToUserMessage();
		}
		if (sourceChanged && !_disposed && ReferenceEquals(source, _source) && !IsCurrentQuery(version))
			using (_lock.EnterWriteScope())
				_sourceChangePending = true;
	}

	private async Task<bool> RefreshRowsCoreAsync(IEnumerable<TItem> entities) {
		EnsureNoDraft();
		Guard.ArgumentNotNull(entities, nameof(entities));
		if (!HasCapability(DataSourceCapabilities.CanRead) || _source == null || !ReferenceEquals(_itemsSource, _source))
			return false;
		var requested = entities.ToArray();
		Guard.Argument(requested.All(entity => entity is not null), nameof(entities), "Entities cannot contain null.");
		var rows = _items.Where(item => requested.Any(entity => _entityComparer.Equals(item, entity))).ToArray();
		if (rows.Length == 0)
			return false;
		var source = _source;
		var version = QueryVersion;
		var view = _viewVersion;
		using var operation = await _operations.EnterScopeAsync();
		if (!IsCurrentQuery(version) || _edit != null || view != _viewVersion)
			return false;
		var succeeded = false;
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => {
			var available = await source.CapabilitiesAsync;
			if (!IsCurrentQuery(version) || _edit != null || view != _viewVersion)
				return;
			_capabilities = EffectiveCapabilities(available);
			if (!RequireCapability(DataSourceCapabilities.CanRead))
				return;
			var refreshed = Tools.Array.Clone(rows);
			await source.RefreshRangeAsync(refreshed);
			if (!IsCurrentQuery(version) || _edit != null || view != _viewVersion)
				return;
			// Match against the captured visible identities, retaining the other rows and current query.
			var replacements = new List<TItem>(_items.Length);
			foreach (var item in _items) {
				var index = System.Array.FindIndex(rows, row => _entityComparer.Equals(row, item));
				if (index < 0)
					replacements.Add(item);
				else if (refreshed[index] is not null)
					replacements.Add(refreshed[index]);
			}
			_totalCount = Math.Max(0, _totalCount - (_items.Length - replacements.Count));
			_items = replacements.ToArray();
			_viewVersion++;
			ReconcileSelection();
			ClearProblems();
			OnChanged();
			succeeded = true;
		});
		if (error != null) {
			if (IsCurrentQuery(version) && view == _viewVersion) {
				_errorMessage = error.ToUserMessage();
				OnChanged();
			}
		}
		return succeeded;
	}

	private void BeginEditCore(Func<TItem> getItem, bool isNew) {
		ClearProblems();
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			Guard.Ensure(!typeof(TItem).IsValueType, "Editable rows must be reference types.");
			var item = getItem();
			Guard.Ensure(item is not null, "The data source returned an empty new item.");
			var values = _columns.Where(column => column.CanEdit(item)).ToDictionary(column => column, column => column.PropertyValue(item));
			_edit = new EditSession(item, isNew, values);
			// A silent read must not publish a replacement over a newly started draft.
			using (_lock.EnterWriteScope())
				_queryVersion++;
		}, out var error);
		if (error != null) {
			_errorMessage = error.ToUserMessage();
		}
		OnChanged();
	}

	private bool AcceptValidation(Result result) {
		Guard.Ensure(result != null, "The data source returned no validation result.");
		if (result.IsSuccess)
			return true;
		var errors = result.ErrorMessages.ToArray();
		_validationErrors = errors.Length == 0 ? new[] { "The data source rejected this change." } : errors;
		return false;
	}

	private static bool ValuesDiffer(object original, object value) {
		if (ReferenceEquals(original, value))
			return false;
		if (original == null || value == null)
			return true;
		return original is string || original.GetType().IsValueType ? !Equals(original, value) : true;
	}

	private void RestoreValues(EditSession edit, List<BlazorGridColumn<TItem>> applied) {
		foreach (var column in applied.AsEnumerable().Reverse()) {
			Tools.Exceptions.ExecuteCapturingException(() => {
				column.SetPropertyValue(edit.Item, edit.OriginalValues[column]);
			}, out var error);
			if (error != null) {
				if (!_disposed && ReferenceEquals(_edit, edit))
					_errorMessage = $"Could not restore {column.ColumnName}: {error.ToUserMessage()}";
			}
		}
	}

	private long BeginWrite() {
		_isSaving = true;
		ClearProblems();
		var write = ++_writeVersion;
		OnChanged();
		return write;
	}

	private void EndWrite(long write) {
		if (!_disposed && write == _writeVersion) {
			_isSaving = false;
			OnChanged();
		}
	}

	private void InvalidateEdit() {
		_configurationVersion++;
		_writeVersion++;
		_edit = null;
		_isSaving = false;
	}

	private DataSourceCapabilities EffectiveCapabilities(DataSourceCapabilities available) => available & (_allowedCapabilities | DataSourceCapabilities.CanNotify);

	private void ObserveSourceNotifications(IDataSource<TItem> source, DataSourceCapabilities available) {
		// A source that is already observed keeps its subscription
		using (_lock.EnterReadScope())
			if (ReferenceEquals(source, _notifyingSource) && available.HasFlag(DataSourceCapabilities.CanNotify))
				return;
		ReleaseSourceNotifications();
		if (!available.HasFlag(DataSourceCapabilities.CanNotify))
			return;

		// The handler runs on the source's thread, so it marks the change under the lock and leaves the rest to the renderer
		_sourceChangedHandler = () => {
			using (_lock.EnterWriteScope()) {
				if (_disposed || !ReferenceEquals(source, _notifyingSource))
					return;
				// A background publication rejects an old query before the renderer processes the notification.
				_queryVersion++;
				_sourceChangePending = true;
			}
			QueueSourceNotification();
		};
		using (_lock.EnterWriteScope())
			_notifyingSource = source;
		source.Changed += _sourceChangedHandler;
	}

	private void ReleaseSourceNotifications() {
		// The source is unsubscribed outside the lock
		IDataSource<TItem> source;
		using (_lock.EnterWriteScope()) {
			source = _notifyingSource;
			_notifyingSource = null;
			_sourceChangePending = false;
		}
		if (source != null && _sourceChangedHandler != null)
			source.Changed -= _sourceChangedHandler;
		_sourceChangedHandler = null;
	}

	private void QueueSourceNotification() {
		// One presentation is queued at a time and only for a pending change. It is posted to the owner's context outside the lock.
		SynchronizationContext context;
		using (_lock.EnterWriteScope()) {
			if (_disposed || !_sourceChangePending || _sourceNotificationQueued)
				return;
			_sourceNotificationQueued = true;
			context = _ownerContext;
		}
		if (context == null) {
			_ = Task.Run(PresentSourceNotificationsAsync);
			return;
		}
		Tools.Exceptions.ExecuteCapturingException(() => context.Post(_ => { _ = PresentSourceNotificationsAsync(); }, null), out var error);
		if (error != null) {
			using (_lock.EnterWriteScope())
				_sourceNotificationQueued = false;
			Tools.Exceptions.ExecuteIgnoringException(() => SystemLog.Logger.Exception(error, "Could not dispatch changed grid data."));
		}
	}

	private async Task PresentSourceNotificationsAsync() {
		// Reads follow the pending change until none is left, and a change that came meanwhile queues the next presentation
		using var completed = Tools.Scope.ExecuteOnDispose(() => {
			using (_lock.EnterWriteScope())
				_sourceNotificationQueued = false;
			if (!_disposed && _edit == null && !_isSaving)
				QueueSourceNotification();
		});
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => {
			while (!_disposed && _edit == null && !_isSaving) {
				using (_lock.EnterReadScope())
					if (!_sourceChangePending)
						break;
				if (_readCompletion != null)
					await _pendingRead;
				else
					await QueueReadAsync(false);
			}
		});
		if (error != null && !_disposed) {
			using (_lock.EnterWriteScope())
				_sourceChangePending = false;
			_errorMessage = error.ToUserMessage();
			OnChanged();
		}
	}

	private bool IsCurrentConfiguration(long version) => !_disposed && version == _configurationVersion;

	private bool IsCurrentEdit(EditSession edit, long version) => IsCurrentConfiguration(version) && ReferenceEquals(_edit, edit);

	private bool IsCurrentQuery(long version) => !_disposed && version == QueryVersion;

	private bool HasCapability(DataSourceCapabilities capability) => (Capabilities & capability) == capability;

	private bool RequireCapability(DataSourceCapabilities capability) {
		if (_source != null && HasCapability(capability))
			return true;
		_errorMessage = "The data source or current permissions do not allow this operation.";
		OnChanged();
		return false;
	}

	private int FindVisibleIndex(TItem item) {
		for (var index = 0; index < _items.Length; index++)
			if (_entityComparer.Equals(_items[index], item))
				return index;
		return -1;
	}

	private void ReconcileSelection() {
		if (!_hasSelection)
			return;
		var index = FindVisibleIndex(_selectedItem);
		if (index >= 0)
			_selectedItem = _items[index];
		else
			ClearSelectionCore();
	}

	private void ClearSelectionCore() {
		_hasSelection = false;
		_selectedItem = default;
	}

	private void ClearVisibleItems() {
		_items = Array.Empty<TItem>();
		_itemsSource = _source;
		ClearSelectionCore();
	}

	private void ClearProblems() {
		_errorMessage = null;
		_validationErrors = Array.Empty<string>();
	}

	private void EnsureNoDraft() {
		EnsureUsable();
		Guard.Ensure(_edit == null && !_isSaving, "Finish or cancel the current edit before changing the grid.");
	}

	private void EnsureUsable() => ObjectDisposedException.ThrowIf(_disposed, this);

	private static void ValidatePageMode(BlazorGridPageMode pageMode) => Guard.Argument(
		pageMode is BlazorGridPageMode.Paged or BlazorGridPageMode.Auto or BlazorGridPageMode.Single, nameof(pageMode), "Unknown page mode."
	);

	private sealed class EditSession {
		public EditSession(TItem item, bool isNew, Dictionary<BlazorGridColumn<TItem>, object> values) {
			Item = item;
			IsNew = isNew;
			OriginalValues = values;
			Values = new Dictionary<BlazorGridColumn<TItem>, object>(values);
		}

		public TItem Item { get; }

		public bool IsNew { get; }

		public Dictionary<BlazorGridColumn<TItem>, object> OriginalValues { get; }

		public Dictionary<BlazorGridColumn<TItem>, object> Values { get; }
	}
}

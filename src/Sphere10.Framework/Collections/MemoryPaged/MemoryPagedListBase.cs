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

namespace Sphere10.Framework;

/// <summary>
/// Implements page caching and lifecycle management for paged lists that keep only a subset of pages resident in memory.
/// Eviction, loading, and persistence hooks are surfaced via events so consumers can observe paging behavior.
/// </summary>
public abstract class MemoryPagedListBase<TItem> : PagedListBase<TItem>, IMemoryPagedList<TItem> {

	/// <inheritdoc />
	public event EventHandlerEx<object, IMemoryPage<TItem>> PageLoading;
	/// <inheritdoc />
	public event EventHandlerEx<object, IMemoryPage<TItem>> PageLoaded;
	/// <inheritdoc />
	public event EventHandlerEx<object, IMemoryPage<TItem>> PageSaving;
	/// <inheritdoc />
	public event EventHandlerEx<object, IMemoryPage<TItem>> PageSaved;
	/// <inheritdoc />
	public event EventHandlerEx<object, IMemoryPage<TItem>> PageUnloading;
	/// <inheritdoc />
	public event EventHandlerEx<object, IMemoryPage<TItem>> PageUnloaded;

	private readonly PageCache _loadedPages;

	protected bool Disposing;

	/// <param name="pageSize">Logical items per page.</param>
	/// <param name="maxMemory">Bytes of pages that may be cached at once.</param>
	/// <param name="autoLoad">Whether to load persisted pages now.</param>
	/// <param name="pageReapPolicy">The order in which cached pages are evicted when <paramref name="maxMemory"/> is reached.</param>
	protected MemoryPagedListBase(long pageSize, long maxMemory, bool autoLoad = false, CacheReapPolicy pageReapPolicy = Sphere10FrameworkDefaults.PageCacheReapPolicy)
		: base(false) {
		Guard.ArgumentInRange(pageSize, 1, int.MaxValue, nameof(pageSize));
		Guard.ArgumentInRange(maxMemory, pageSize, long.MaxValue, nameof(maxMemory));
		Guard.Argument(pageReapPolicy is not (CacheReapPolicy.None or CacheReapPolicy.ASAP), nameof(pageReapPolicy), "Pages must be evicted by usage, recency, age or size.");
		PageSize = pageSize;
		FlushOnDispose = false;
		Disposing = false;
		Pages = InternalPages.AsReadOnly().WithProjection(p => (IMemoryPage<TItem>)p);
		_loadedPages = new PageCache(this, maxMemory, pageReapPolicy);

		_loadedPages.ItemRemoved += (page, key) => {
			var memPage = (IMemoryPage<TItem>)InternalPages[page];

			// Uncaching a deleted page, do nothing
			if (memPage.State == PageState.Deleted)
				return;

			NotifyPageAccessing(memPage);
			NotifyPageUnloading(memPage);
			memPage.Unload();
			NotifyPageUnloaded(memPage);
			NotifyPageAccessed(memPage);
			if (memPage.State == PageState.Deleting)
				memPage.Dispose();
		};

		if (autoLoad && RequiresLoad)
			Load();
	}

	/// <summary>
	/// Exposes the pages managed by this list, including those that may be currently unloaded.
	/// </summary>
	public new IReadOnlyList<IMemoryPage<TItem>> Pages { get; }

	/// <summary>
	/// Maximum logical size of each page in items (not bytes).
	/// </summary>
	public long PageSize { get; }

	/// <summary>
	/// Number of pages currently cached in memory.
	/// </summary>
	public long CurrentOpenPages => _loadedPages.ItemCount;

	/// <summary>
	/// Indicates whether the list has been disposed.
	/// </summary>
	public bool Disposed { get; protected set; }

	/// <summary>
	/// Maximum number of bytes that can be occupied by loaded pages.
	/// </summary>
	public long MaxMemory => _loadedPages.MaxCapacity;

	/// <summary>
	/// The order in which cached pages are evicted when <see cref="MaxMemory"/> is reached.
	/// </summary>
	public CacheReapPolicy PageReapPolicy => _loadedPages.ReapPolicy;

	/// <summary>
	/// Returns <c>true</c> when any page in the list is dirty.
	/// </summary>
	public virtual bool Dirty => InternalPages.Any(p => p.Dirty);

	/// <summary>
	/// When set, calls to <see cref="Dispose"/> automatically flush dirty pages and unload cached ones.
	/// </summary>
	public bool FlushOnDispose { get; set; }

	/// <summary>The views of the list's bytes that are open. Byte buffers open them, and <see cref="CheckNoOpenViews"/> guards against them.</summary>
	internal int OpenViews { get; set; }

	/// <summary>
	/// Calculates the aggregate size of every page, respecting implementations that measure size differently.
	/// </summary>
	public long CalculateTotalSize() => InternalPages.Sum(p => p.Size);

	/// <inheritdoc />
	/// <remarks>Each scope pins the cached page with a counted pin, so scopes on one page may close in any order.</remarks>
	public sealed override PageScope<TItem> EnterOpenPageScope(IPage<TItem> page) {
		// dont need to do much since cache manages life-cycle of page
		CheckNotDisposed();
		using (_loadedPages.EnterWriteScope()) {
			var cachedItem = _loadedPages.Get(page.Number); // ensures page is fetched from streams if not cached
			return new PageScope<TItem>(_loadedPages, cachedItem);
		}
	}

	/// <summary>
	/// Saves the dirty cached pages in page order and keeps every page cached.
	/// </summary>
	public virtual void Save() {
		CheckNotDisposed();
		foreach (var page in _loadedPages.CachedItems.Select(item => item.Value).Where(page => page.State == PageState.Loaded && page.Dirty).OrderBy(page => page.Number))
			SavePage(page);
	}

	/// <summary>
	/// Saves all dirty pages and unloads everything currently cached.
	/// </summary>
	/// <exception cref="InvalidOperationException">A view of the list's bytes is open, and unloading would drop its page.</exception>
	public virtual void Flush() {
		CheckNoOpenViews();
		// Causes all dirty pages to be saved
		// and all loaded pages to be unloaded
		_loadedPages.Purge();
	}

	/// <summary>
	/// Disposes the list, optionally flushing dirty pages first and clearing page metadata.
	/// </summary>
	/// <exception cref="InvalidOperationException">A view of the list's bytes is open. Nothing is disposed.</exception>
	public virtual void Dispose() {
		CheckNoOpenViews();
		if (FlushOnDispose)
			Flush();
		Disposing = true;
		if (!RequiresLoad)
			Clear();
		Disposed = true;
	}

	/// <inheritdoc />
	/// <exception cref="InvalidOperationException">A view of the list's bytes is open, and clearing would drop its page.</exception>
	public override void Clear() {
		CheckNoOpenViews();
		base.Clear();
	}

	/// <inheritdoc />
	/// <exception cref="InvalidOperationException">A view of the list's bytes is open, and removing would shift or drop the viewed bytes.</exception>
	public override void RemoveRange(long index, long count) {
		if (count > 0)
			CheckNoOpenViews();
		base.RemoveRange(index, count);
	}

	/// <inheritdoc />
	/// <remarks>The cached pages leave the cache unsaved, so what they held beyond the store is dropped.</remarks>
	/// <exception cref="InvalidOperationException">A view of the list's bytes is open, and forgetting would drop its page.</exception>
	protected override void ForgetPages() {
		CheckNoOpenViews();
		// A page that is not dirty leaves the cache without being saved
		foreach (var item in _loadedPages.CachedItems)
			item.Value.Dirty = false;
		_loadedPages.Purge();
		base.ForgetPages();
	}

	/// <summary>Throws while a view of the list's bytes is open, before an operation moves or drops the viewed bytes.</summary>
	internal void CheckNoOpenViews() {
		if (OpenViews > 0)
			throw new InvalidOperationException("The operation would move or drop bytes that an open view refers to. Dispose the views first.");
	}

	/// <summary>
	/// Throws when pinned pages leave the cache no room to load another page. Byte buffers check before a write that loads a page, so that a
	/// write the cache cannot finish changes nothing.
	/// </summary>
	internal void CheckRoomToFetchAPage() {
		if (MaxMemory - _loadedPages.ProtectedSize < PageSize)
			throw new InvalidOperationException("Pinned pages fill the cache, so another page cannot open. Dispose a view or page scope first.");
	}

	protected override void OnAccessing() {
		base.OnAccessing();
		CheckNotDisposed();
	}

	#region Events

	protected override void OnPageDeleting(IPage<TItem> page) {
		base.OnPageDeleting(page);
		if (_loadedPages.ContainsCachedItem(page.Number))
			_loadedPages.Remove(page.Number);
	}

	protected virtual void OnPageLoading(IMemoryPage<TItem> page) {
	}

	protected virtual void OnPageLoaded(IMemoryPage<TItem> page) {
	}

	protected virtual void OnPageSaving(IMemoryPage<TItem> page) {
	}

	protected virtual void OnPageSaved(IMemoryPage<TItem> page) {
	}

	protected virtual void OnPageUnloading(IMemoryPage<TItem> page) {
	}

	protected virtual void OnPageUnloaded(IMemoryPage<TItem> page) {
	}

	/// <summary>
	/// Runs before an insert or remove inside the list starts moving items, which byte buffers do one block at a time and not atomically. A
	/// transactional list marks the move, so that pages a process saved before it ended partway are rolled back when the file next loads.
	/// </summary>
	internal virtual void OnMovingItems() {
	}

	private void NotifyPageLoading(IMemoryPage<TItem> page) {
		OnPageLoading(page);
		PageLoading?.Invoke(this, page);
	}

	private void NotifyPageLoaded(IMemoryPage<TItem> page) {
		OnPageLoaded(page);
		PageLoaded?.Invoke(this, page);
	}

	private void NotifyPageSaving(IMemoryPage<TItem> page) {
		OnPageSaving(page);
		PageSaving?.Invoke(this, page);
	}

	private void NotifyPageSaved(IMemoryPage<TItem> page) {
		OnPageSaved(page);
		PageSaved?.Invoke(this, page);
	}

	private void NotifyPageUnloading(IMemoryPage<TItem> page) {
		OnPageUnloading(page);
		PageUnloading?.Invoke(this, page);
	}

	private void NotifyPageUnloaded(IMemoryPage<TItem> page) {
		OnPageUnloaded(page);
		PageUnloaded?.Invoke(this, page);
	}

	#endregion

	#region Private methods

	private void CheckNotDisposed() => ObjectDisposedException.ThrowIf(Disposed, this);

	private void SavePage(IMemoryPage<TItem> page) {
		NotifyPageSaving(page);
		page.Save();
		NotifyPageSaved(page);
		if (page.Dirty)
			throw new InvalidOperationException("The page was modified by a save notification. Retry the operation to save those changes.");
	}

	#endregion

	private sealed class PageCache : CacheBase<long, IMemoryPage<TItem>> {
		private readonly MemoryPagedListBase<TItem> _owner;

		public PageCache(MemoryPagedListBase<TItem> owner, long maxMemory, CacheReapPolicy reapPolicy)
			: base(reapStrategy: reapPolicy, expirationStrategy: ExpirationPolicy.SinceLastAccessedTime, maxCapacity: maxMemory) {
			_owner = owner;
		}

		protected override IMemoryPage<TItem> Fetch(long key) {
			Guard.ArgumentInRange(key, 0, _owner.InternalPages.Count - 1, nameof(key), "Page not contained in list");
			var page = (IMemoryPage<TItem>)_owner.InternalPages[key];
			EnsureCapacity(_owner.PageSize);
			if (_owner.PageSize > Reaper.AvailableSpace(this))
				throw new InvalidOperationException("Cache capacity insufficient to open the requested page.");

			// Reserve before loading: callbacks may open other pages, but cannot spend this page's capacity.
			CurrentSize += _owner.PageSize;
			try {
				_owner.NotifyPageAccessing(page);
				_owner.NotifyPageLoading(page);
				page.Load();
				return page;
			} finally {
				CurrentSize -= _owner.PageSize;
			}
		}

		protected override long EstimateSize(IMemoryPage<TItem> value) => _owner.PageSize;

		protected override bool CheckStaleness(long key, CachedItem<IMemoryPage<TItem>> item) => false;

		/// <summary>Raises the load notifications with the new page pinned, so that pages opened by listeners cannot evict it.</summary>
		protected override void OnItemFetched(long key, IMemoryPage<TItem> value) {
			var item = InternalStorage[key];
			Protect(item);
			try {
				_owner.NotifyPageLoaded(value);
				_owner.NotifyPageAccessed(value);
			} finally {
				Unprotect(item);
			}
			if (value.State != PageState.Loaded || !InternalStorage.TryGetValue(key, out var current) || !ReferenceEquals(current, item))
				throw new InvalidOperationException("The page was unloaded or reopened by a load notification. Retry the operation to reopen it.");
		}

		protected override void OnItemRemoving(long key, CachedItem<IMemoryPage<TItem>> item) {
			// Uncaching a dirty page, ensure saved
			var page = item.Value;
			if (!page.Dirty || page.State is PageState.Deleting or PageState.Deleted)
				return;
			_owner.SavePage(page);
		}
	}

}


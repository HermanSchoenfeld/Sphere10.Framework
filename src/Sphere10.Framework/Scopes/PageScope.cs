// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;

namespace Sphere10.Framework;

/// <summary>Owns one open-page lifetime.</summary>
/// <remarks>Keep one concrete owner and dispose it once.</remarks>
public readonly struct PageScope<TItem> : IScope {
	private readonly CacheBase<long, IMemoryPage<TItem>> _cache;
	private readonly CachedItem<IMemoryPage<TItem>> _cachedItem;
	private readonly DynamicStreamPage<TItem> _streamPage;
	private readonly Action _close;

	/// <summary>Pins a cached page until the scope is disposed.</summary>
	/// <remarks>
	/// Create it under the cache's write lock, together with the fetch of the page, so that the page cannot be evicted in between. Pins are counted,
	/// so scopes on one page may close in any order and the page stays pinned until the last one closes.
	/// </remarks>
	internal PageScope(CacheBase<long, IMemoryPage<TItem>> cache, CachedItem<IMemoryPage<TItem>> cachedItem) {
		Guard.ArgumentNotNull(cache, nameof(cache));
		Guard.ArgumentNotNull(cachedItem, nameof(cachedItem));
		cache.Protect(cachedItem);
		_cache = cache;
		_cachedItem = cachedItem;
		_streamPage = null;
		_close = null;
	}

	/// <summary>Opens a dynamic stream page until the scope is disposed.</summary>
	internal PageScope(DynamicStreamPage<TItem> streamPage) {
		Guard.ArgumentNotNull(streamPage, nameof(streamPage));
		streamPage.Open();
		_cache = null;
		_cachedItem = null;
		_streamPage = streamPage;
		_close = null;
	}

	/// <summary>Creates a scope for a custom provider's synchronous page cleanup.</summary>
	public PageScope(Action close) {
		Guard.ArgumentNotNull(close, nameof(close));
		_cache = null;
		_cachedItem = null;
		_streamPage = null;
		_close = close;
	}

	/// <summary>Releases the page by unpinning a cached page, closing a stream page or running the custom cleanup.</summary>
	public void Dispose() {
		if (_cachedItem is not null)
			_cache.Unprotect(_cachedItem);
		else if (_streamPage is not null)
			_streamPage.Close();
		else
			_close();
	}

	/// <summary>Disposes at once in the calling thread, as <see cref="Dispose"/> does, and returns a completed task.</summary>
	public ValueTask DisposeAsync() {
		Dispose();
		return ValueTask.CompletedTask;
	}
}

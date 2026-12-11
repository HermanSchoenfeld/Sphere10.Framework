// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Helper utilities for consuming Notion paginated list endpoints.
/// </summary>
public static class NotionPaginationHelper {
	/// <summary>
	/// Iterates through every page returned by <paramref name="listFn"/> and
	/// collects all results into a single <see cref="List{T}"/>.
	/// </summary>
	/// <typeparam name="T">The item type contained in each page.</typeparam>
	/// <param name="listFn">
	/// A delegate that accepts a <c>start_cursor</c> value (<see langword="null"/> for the
	/// first page) and returns the corresponding <see cref="PaginatedList{T}"/>.
	/// </param>
	/// <param name="cancellationToken">
	/// A token that can be used to cancel the operation before all pages are fetched.
	/// </param>
	/// <returns>A list containing every item across all pages.</returns>
	public static async Task<List<T>> CollectPaginatedAsync<T>(
		Func<string, Task<PaginatedList<T>>> listFn,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(listFn, nameof(listFn));
		var results = new List<T>();
		string cursor = null;
		do {
			cancellationToken.ThrowIfCancellationRequested();
			var page = await listFn(cursor).ConfigureAwait(false);
			if (page?.Results != null)
				results.AddRange(page.Results);
			if (page == null || !page.HasMore)
				break;
			cursor = page.NextCursor;
		} while (true);
		return results;
	}
}

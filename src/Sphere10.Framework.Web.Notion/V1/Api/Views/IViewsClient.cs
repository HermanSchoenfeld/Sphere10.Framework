// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The views of the workspace's databases and the queries made through them. A view shows a data source as a table, board, calendar
/// or other layout, with its own filter and sorts. A view query lists the pages a view shows.
/// </summary>
public interface IViewsClient {

	/// <summary>Lists the views of a database or of a data source, a page at a time.</summary>
	/// <param name="request">Names the database or the data source, and says where the page starts and how many views it holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of views.</returns>
	Task<PaginatedList<View>> ListAsync(ListViewsRequest request, CancellationToken cancellationToken = default);

	/// <summary>Creates a view of a data source.</summary>
	/// <param name="request">The data source, the name and layout of the view, and optionally its database, filter, sorts and configuration.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new view.</returns>
	Task<View> CreateAsync(CreateViewRequest request, CancellationToken cancellationToken = default);

	/// <summary>Fetches a view.</summary>
	/// <param name="viewId">The ID of the view.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The view.</returns>
	Task<View> RetrieveAsync(string viewId, CancellationToken cancellationToken = default);

	/// <summary>Changes the name, filter, sorts or configuration of a view.</summary>
	/// <param name="request">Names the view and holds the changes.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The view after the change.</returns>
	Task<View> UpdateAsync(UpdateViewRequest request, CancellationToken cancellationToken = default);

	/// <summary>Deletes a view.</summary>
	/// <param name="viewId">The ID of the view.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The deleted view.</returns>
	Task<View> DeleteAsync(string viewId, CancellationToken cancellationToken = default);

	/// <summary>Creates a query of a view, which lists the pages the view shows and is kept by Notion until it expires or is deleted.</summary>
	/// <param name="request">Names the view and says how many pages the first page of results holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The query, with its ID, its expiry, the number of pages it found and the first page of results.</returns>
	Task<ViewQueryResponse> CreateQueryAsync(CreateViewQueryRequest request, CancellationToken cancellationToken = default);

	/// <summary>Fetches a page of the results of a view query that was created before.</summary>
	/// <param name="request">Names the view and the query, and says where the page starts and how many results it holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of references to the pages the query found.</returns>
	Task<PaginatedList<PageReference>> GetQueryResultsAsync(GetViewQueryResultsRequest request, CancellationToken cancellationToken = default);

	/// <summary>Deletes a view query before it expires.</summary>
	/// <param name="request">Names the view and the query.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>Notion's confirmation that the query is deleted.</returns>
	Task<DeletedViewQueryResponse> DeleteQueryAsync(DeleteViewQueryRequest request, CancellationToken cancellationToken = default);
}

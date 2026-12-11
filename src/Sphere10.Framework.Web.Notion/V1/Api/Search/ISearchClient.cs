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

/// <summary>The search over the pages and data sources shared with the integration.</summary>
public interface ISearchClient {

	/// <summary>
	/// Searches the pages and data sources shared with the integration, parents and children alike, a page of results at a time. A
	/// result is one whose title holds the query text, and without a query text every shared page and data source is a result.
	/// Duplicated linked databases are left out, and the results stay within what the integration's capabilities allow.
	/// </summary>
	/// <param name="request">The query text, the filter, the order and the page of results.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of pages and data sources.</returns>
	Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default);
}

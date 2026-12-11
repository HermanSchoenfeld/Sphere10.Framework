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

/// <summary>The data sources of the workspace's databases, with their property schema, their page templates and the pages they hold.</summary>
public interface IDataSourcesClient {

	/// <summary>Fetches a data source with its property schema.</summary>
	/// <param name="request">Names the data source.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The data source.</returns>
	Task<DataSource> RetrieveAsync(RetrieveDataSourceRequest request, CancellationToken cancellationToken = default);

	/// <summary>Adds a data source to a database.</summary>
	/// <param name="request">The database that receives the data source, its property schema, and optionally its title and icon.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new data source.</returns>
	Task<DataSource> CreateAsync(CreateDataSourceRequest request, CancellationToken cancellationToken = default);

	/// <summary>Changes the title, icon, property schema, trash state or parent database of a data source.</summary>
	/// <param name="request">Names the data source and holds the changes.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The data source after the change.</returns>
	Task<DataSource> UpdateAsync(UpdateDataSourceRequest request, CancellationToken cancellationToken = default);

	/// <summary>Lists the page templates of a data source, a page at a time.</summary>
	/// <param name="request">Names the data source, optionally filters the templates by name, and chooses the page.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of templates.</returns>
	Task<ListDataSourceTemplatesResponse> ListDataSourceTemplatesAsync(ListDataSourceTemplatesRequest request, CancellationToken cancellationToken = default);

	/// <summary>Lists what a data source holds, filtered and sorted as asked, a page at a time. The results are pages, and for a wiki also data sources.</summary>
	/// <param name="request">Names the data source and holds the filter, the sorts, the properties to return and the page of results.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of results.</returns>
	Task<QueryDataSourceResponse> QueryAsync(QueryDataSourceRequest request, CancellationToken cancellationToken = default);
}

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

/// <summary>The databases of the workspace. A database is the container of one or more data sources, which hold its schema and its pages.</summary>
public interface IDatabasesClient {

	/// <summary>Fetches a database with its title, its parent and the data sources it holds.</summary>
	/// <param name="databaseId">The ID of the database.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The database.</returns>
	Task<Database> RetrieveAsync(string databaseId, CancellationToken cancellationToken = default);

	/// <summary>Creates a database under a page or at the top of the workspace, with the property schema of its first data source.</summary>
	/// <param name="databasesCreateParameters">The parent, and optionally the title, description, icon, cover, inline display and first data source.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new database.</returns>
	Task<Database> CreateAsync(DatabasesCreateRequest databasesCreateParameters, CancellationToken cancellationToken = default);

	/// <summary>Changes the title, description, icon, cover, parent, trash state, lock or inline display of a database.</summary>
	/// <param name="databasesUpdateRequest">Names the database and holds the changes.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The database after the change.</returns>
	Task<Database> UpdateAsync(DatabasesUpdateRequest databasesUpdateRequest, CancellationToken cancellationToken = default);
}

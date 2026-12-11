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

/// <summary>Sends the database calls of the Notion API through a REST client.</summary>
public sealed class DatabasesClient : IDatabasesClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the database endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public DatabasesClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<Database> RetrieveAsync(string databaseId, CancellationToken cancellationToken = default) {
		// The database is named in the address, so a missing or blank ID is refused.
		Guard.ArgumentNotNullOrWhitespace(databaseId, nameof(databaseId));
		return _client.GetAsync<Database>($"/v1/databases/{databaseId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<Database> CreateAsync(DatabasesCreateRequest databasesCreateParameters, CancellationToken cancellationToken = default) {
		// A database needs a parent. The request is the body as it stands.
		Guard.ArgumentNotNull(databasesCreateParameters, nameof(databasesCreateParameters));
		Guard.ArgumentNotNull(databasesCreateParameters.Parent, nameof(databasesCreateParameters.Parent));
		return _client.PostAsync<Database>("/v1/databases", databasesCreateParameters, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<Database> UpdateAsync(DatabasesUpdateRequest databasesUpdateRequest, CancellationToken cancellationToken = default) {
		// The database is named in the address. The request is the body, and its ID stays out of the JSON.
		Guard.ArgumentNotNull(databasesUpdateRequest, nameof(databasesUpdateRequest));
		Guard.ArgumentNotNullOrEmpty(databasesUpdateRequest.DatabaseId, nameof(databasesUpdateRequest.DatabaseId));
		return _client.PatchAsync<Database>($"/v1/databases/{databasesUpdateRequest.DatabaseId}", databasesUpdateRequest, cancellationToken: cancellationToken);
	}
}

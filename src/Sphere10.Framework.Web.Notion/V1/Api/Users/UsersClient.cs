// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Sends the user calls of the Notion API through a REST client.</summary>
public sealed class UsersClient : IUsersClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the user endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public UsersClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<User> RetrieveAsync(string userId, CancellationToken cancellationToken = default) {
		// The user is named in the address.
		Guard.ArgumentNotNullOrEmpty(userId, nameof(userId));
		return _client.GetAsync<User>($"/v1/users/{userId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<ListUsersResponse> ListAsync(CancellationToken cancellationToken = default)
		=> _client.GetAsync<ListUsersResponse>("/v1/users", cancellationToken: cancellationToken);

	/// <inheritdoc />
	public Task<ListUsersResponse> ListAsync(ListUsersRequest listUsersRequest, CancellationToken cancellationToken = default) {
		// The page is chosen in the query string. A parameter without a value is left out of the address, as is every parameter of a missing request.
		var query = new Dictionary<string, string> {
			["start_cursor"] = listUsersRequest?.StartCursor,
			["page_size"] = listUsersRequest?.PageSize?.ToString()
		};
		return _client.GetAsync<ListUsersResponse>("/v1/users", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<User> MeAsync(CancellationToken cancellationToken = default)
		=> _client.GetAsync<User>("/v1/users/me", cancellationToken: cancellationToken);
}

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

/// <summary>Sends the custom emoji calls of the Notion API through a REST client.</summary>
public sealed class EmojisClient : IEmojisClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the custom emoji endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public EmojisClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<ListEmojisResponse> ListAsync(ListEmojisRequest request, CancellationToken cancellationToken = default) {
		// The page is chosen in the query string. A parameter without a value is left out of the address.
		Guard.ArgumentNotNull(request, nameof(request));
		var query = new Dictionary<string, string> {
			["start_cursor"] = request.StartCursor,
			["page_size"] = request.PageSize?.ToString()
		};
		return _client.GetAsync<ListEmojisResponse>("/v1/custom_emojis", query, cancellationToken: cancellationToken);
	}
}

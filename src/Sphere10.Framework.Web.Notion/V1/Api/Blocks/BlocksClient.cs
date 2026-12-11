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

/// <summary>Sends the block calls of the Notion API through a REST client.</summary>
public sealed class BlocksClient : IBlocksClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the block endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public BlocksClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<IBlock> RetrieveAsync(string blockId, CancellationToken cancellationToken = default) {
		// The block is named in the address.
		Guard.ArgumentNotNullOrWhitespace(blockId, nameof(blockId));
		return _client.GetAsync<IBlock>($"/v1/blocks/{blockId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<IBlock> UpdateAsync(string blockId, IUpdateBlock updateBlock, CancellationToken cancellationToken = default) {
		// The block is named in the address and the update is the body.
		Guard.ArgumentNotNullOrWhitespace(blockId, nameof(blockId));
		return _client.PatchAsync<IBlock>($"/v1/blocks/{blockId}", updateBlock, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<RetrieveChildrenResponse> RetrieveChildrenAsync(BlockRetrieveChildrenRequest request, CancellationToken cancellationToken = default) {
		// The parent is named in the address and the page is chosen in the query string. A parameter without a value is left out of the address.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.BlockId, nameof(request.BlockId));
		var query = new Dictionary<string, string> {
			["start_cursor"] = request.StartCursor,
			["page_size"] = request.PageSize?.ToString()
		};
		return _client.GetAsync<RetrieveChildrenResponse>($"/v1/blocks/{request.BlockId}/children", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<AppendChildrenResponse> AppendChildrenAsync(BlockAppendChildrenRequest request, CancellationToken cancellationToken = default) {
		// The parent is named in the address. The request is the body, which holds the children and their position without the parent's ID.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrWhitespace(request.BlockId, nameof(request.BlockId));
		return _client.PatchAsync<AppendChildrenResponse>($"/v1/blocks/{request.BlockId}/children", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task DeleteAsync(string blockId, CancellationToken cancellationToken = default) {
		// The block is named in the address.
		Guard.ArgumentNotNullOrWhitespace(blockId, nameof(blockId));
		return _client.DeleteAsync($"/v1/blocks/{blockId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<QueryMeetingNotesResponse> QueryMeetingNotesAsync(QueryMeetingNotesRequest request, CancellationToken cancellationToken = default)
		=> _client.PostAsync<QueryMeetingNotesResponse>("/v1/blocks/meeting_notes/query", request, cancellationToken: cancellationToken);
}

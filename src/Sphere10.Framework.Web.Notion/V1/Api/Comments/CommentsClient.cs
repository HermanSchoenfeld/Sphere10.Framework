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

/// <summary>Sends the comment calls of the Notion API through a REST client.</summary>
public sealed class CommentsClient : ICommentsClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the comment endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public CommentsClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<Comment> CreateAsync(CreateCommentRequest createCommentParameters, CancellationToken cancellationToken = default)
		=> _client.PostAsync<Comment>("/v1/comments", createCommentParameters, cancellationToken: cancellationToken);

	/// <inheritdoc />
	public Task<RetrieveCommentsResponse> RetrieveAsync(RetrieveCommentsRequest parameters, CancellationToken cancellationToken = default) {
		// The page or block and the page of comments are chosen in the query string. A page size that was not given is passed as empty text.
		Guard.ArgumentNotNull(parameters, nameof(parameters));
		var query = new Dictionary<string, string> {
			["block_id"] = parameters.BlockId,
			["start_cursor"] = parameters.StartCursor,
			["page_size"] = parameters.PageSize?.ToString()
		};
		return _client.GetAsync<RetrieveCommentsResponse>("/v1/comments", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<Comment> RetrieveSingleAsync(RetrieveSingleCommentRequest request, CancellationToken cancellationToken = default) {
		// The comment is named in the address.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrEmpty(request.CommentId, nameof(request.CommentId));
		return _client.GetAsync<Comment>($"/v1/comments/{request.CommentId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<Comment> UpdateAsync(UpdateCommentRequest request, CancellationToken cancellationToken = default) {
		// The comment is named in the address and the request is the body.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrEmpty(request.CommentId, nameof(request.CommentId));
		return _client.PatchAsync<Comment>($"/v1/comments/{request.CommentId}", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task DeleteAsync(string commentId, CancellationToken cancellationToken = default) {
		// The comment is named in the address.
		Guard.ArgumentNotNullOrEmpty(commentId, nameof(commentId));
		return _client.DeleteAsync($"/v1/comments/{commentId}", cancellationToken: cancellationToken);
	}
}

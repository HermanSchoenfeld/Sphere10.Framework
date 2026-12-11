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

/// <summary>Comments on pages and blocks.</summary>
public interface ICommentsClient {

	/// <summary>Adds a comment that starts a discussion on a page, or one that replies to a discussion.</summary>
	/// <param name="createCommentParameters">The text of the comment, and the page or the discussion it is added to.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new comment.</returns>
	Task<Comment> CreateAsync(CreateCommentRequest createCommentParameters, CancellationToken cancellationToken = default);

	/// <summary>Lists the unresolved comments of a page or block, a page of comments at a time.</summary>
	/// <param name="parameters">The page or block, where the page of comments starts and how many comments it holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of comments.</returns>
	Task<RetrieveCommentsResponse> RetrieveAsync(RetrieveCommentsRequest parameters, CancellationToken cancellationToken = default);

	/// <summary>Fetches a comment by its ID.</summary>
	/// <param name="request">The ID of the comment.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The comment.</returns>
	Task<Comment> RetrieveSingleAsync(RetrieveSingleCommentRequest request, CancellationToken cancellationToken = default);

	/// <summary>Replaces the text of a comment.</summary>
	/// <param name="request">The ID of the comment and its new text.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The updated comment.</returns>
	Task<Comment> UpdateAsync(UpdateCommentRequest request, CancellationToken cancellationToken = default);

	/// <summary>Deletes a comment.</summary>
	/// <param name="commentId">The ID of the comment.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task DeleteAsync(string commentId, CancellationToken cancellationToken = default);
}

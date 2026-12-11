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

/// <summary>Blocks, the content of pages.</summary>
public interface IBlocksClient {

	/// <summary>Fetches a block by its ID.</summary>
	/// <param name="blockId">The ID of the block.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The block, as the type its reply names.</returns>
	Task<IBlock> RetrieveAsync(string blockId, CancellationToken cancellationToken = default);

	/// <summary>Updates the content of a block. The update must be of the block's own type, because the type of a block cannot change.</summary>
	/// <param name="blockId">The ID of the block.</param>
	/// <param name="updateBlock">The new content, as the update class of the block's type.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The updated block.</returns>
	Task<IBlock> UpdateAsync(string blockId, IUpdateBlock updateBlock, CancellationToken cancellationToken = default);

	/// <summary>
	/// Lists the children of a block, a page at a time. Only the first level is returned, so a complete picture of a block needs a
	/// further call for each child that has children of its own.
	/// </summary>
	/// <param name="request">The parent block, where the page starts and how many children it holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of child blocks.</returns>
	Task<RetrieveChildrenResponse> RetrieveChildrenAsync(BlockRetrieveChildrenRequest request, CancellationToken cancellationToken = default);

	/// <summary>Creates new blocks as children of a block.</summary>
	/// <param name="request">The parent block, the new children and where they are placed.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new first-level children.</returns>
	Task<AppendChildrenResponse> AppendChildrenAsync(BlockAppendChildrenRequest request, CancellationToken cancellationToken = default);

	/// <summary>Moves a block to the trash. A page is a block too, so the ID of a page trashes that page.</summary>
	/// <param name="blockId">The ID of the block.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task DeleteAsync(string blockId, CancellationToken cancellationToken = default);

	/// <summary>Queries the meeting notes blocks of the workspace, a page at a time.</summary>
	/// <param name="request">The filter, the order and the page of the query.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of meeting notes blocks.</returns>
	Task<QueryMeetingNotesResponse> QueryMeetingNotesAsync(QueryMeetingNotesRequest request, CancellationToken cancellationToken = default);
}

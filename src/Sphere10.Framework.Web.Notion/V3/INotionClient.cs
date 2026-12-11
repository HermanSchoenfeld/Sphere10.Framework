// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// Notion's private API, the one its own applications use. It returns what the official API leaves out, such as the presentation of
/// pages and blocks, the views of databases and a version number per record, and it returns many records in one call.
/// </summary>
/// <remarks>
/// Notion does not document or support this API and changes it without notice, so a caller should be ready for a call to fail and
/// for records to carry members these types do not name. Reading needs no token for a public page and the <c>token_v2</c> cookie of
/// a signed-in user for anything else. The client is a REST client itself, whose own calls reach an endpoint these members do not
/// cover. Dispose the client when done with it.
/// </remarks>
public interface INotionClient : IRestClient, IDisposable {

	/// <summary>
	/// Fetches a page with everything needed to show it: its blocks to any depth, the rows of the databases on it and signed addresses
	/// of its files.
	/// </summary>
	/// <param name="pageId">The ID of the page, with or without dashes, or its address.</param>
	/// <param name="options">What to gather besides the page's own blocks, or null for everything but relation pages.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<ExtendedRecordMap> GetPageAsync(string pageId, GetPageOptions options = null, CancellationToken cancellationToken = default);

	/// <summary>Fetches the first part of a page as Notion returns it: the page, its first blocks and the records they mention.</summary>
	/// <param name="pageId">The ID of the page, with or without dashes, or its address.</param>
	/// <param name="limit">How many blocks to return at most.</param>
	/// <param name="chunkNumber">The part of the page to return, from zero.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<PageChunk> LoadPageChunkAsync(string pageId, int limit = 100, int chunkNumber = 0, CancellationToken cancellationToken = default);

	/// <summary>Fetches blocks by ID in one call. A block Notion withholds comes back as a box without a record.</summary>
	/// <param name="blockIds">The IDs of the blocks, with dashes.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<PageChunk> GetBlocksAsync(IEnumerable<string> blockIds, CancellationToken cancellationToken = default);

	/// <summary>
	/// Fetches views of databases by ID in one call, each with its version, format and stored query. A view Notion withholds comes
	/// back as a box without a record. The block of a database names its views in the order of their tabs.
	/// </summary>
	/// <param name="collectionViewIds">The IDs of the views, with dashes.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<PageChunk> GetCollectionViewsAsync(IEnumerable<string> collectionViewIds, CancellationToken cancellationToken = default);

	/// <summary>
	/// Fetches the current state of records of any table in one call. This is the cheapest way to learn which of many records
	/// changed, since each carries its <c>version</c> and edit time.
	/// </summary>
	/// <param name="records">The records to fetch, each by its table and ID.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<PageChunk> SyncRecordValuesAsync(IEnumerable<RecordPointer> records, CancellationToken cancellationToken = default);

	/// <summary>Fetches users by ID.</summary>
	/// <param name="userIds">The IDs of the users, with dashes.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<RecordValues<User>> GetUsersAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default);

	/// <summary>Fetches the rows a view of a database shows, with the view's own filter, sort and grouping applied.</summary>
	/// <param name="collectionId">The ID of the collection.</param>
	/// <param name="collectionViewId">The ID of the view.</param>
	/// <param name="collectionView">The view, whose filter, sort and grouping the query takes over. Null queries every row.</param>
	/// <param name="options">The limit, search text and time zone of the query, or null for the defaults.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<CollectionInstance> QueryCollectionAsync(
		string collectionId,
		string collectionViewId,
		CollectionView collectionView = null,
		QueryCollectionOptions options = null,
		CancellationToken cancellationToken = default
	);

	/// <summary>Asks Notion for temporary signed addresses of files it hosts.</summary>
	/// <param name="urls">The files, each by its stable source and the block that holds it.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<SignedUrlResponse> GetSignedFileUrlsAsync(IEnumerable<SignedUrlRequest> urls, CancellationToken cancellationToken = default);

	/// <summary>Finds the files of a record map's blocks that Notion hosts and stores a signed address for each in the map.</summary>
	/// <param name="recordMap">The map, whose <see cref="ExtendedRecordMap.SignedUrls"/> is replaced.</param>
	/// <param name="blockIds">The blocks to sign the files of, or null for every block of the map.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task AddSignedUrlsAsync(ExtendedRecordMap recordMap, IEnumerable<string> blockIds = null, CancellationToken cancellationToken = default);

	/// <summary>Fetches the pages that relation columns of a record map's rows point to and adds them to the map, following relations of those pages in turn.</summary>
	/// <param name="recordMap">The map to complete.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task FetchRelationPagesAsync(RecordMap recordMap, CancellationToken cancellationToken = default);

	/// <summary>Searches below a page, or a whole workspace, as Notion's quick find does.</summary>
	/// <param name="request">What to search for, where, and in which order.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	Task<SearchResults> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default);
}

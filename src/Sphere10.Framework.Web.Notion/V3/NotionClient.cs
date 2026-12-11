// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// A client of Notion's private API. Create it with the <c>token_v2</c> cookie of a signed-in user, or without one for public pages:
/// <code>
/// using var notion = new NotionClient(tokenV2);
/// var page = await notion.GetPageAsync("https://www.notion.so/My-page-0123456789abcdef0123456789abcdef");
/// var title = page.GetTitle(page.GetBlock(page.GetPageContentBlockIds()[0]));
/// </code>
/// </summary>
/// <remarks>
/// The client is the Framework's <see cref="RestClient"/> with the session cookie on every request and with Notion's error replies
/// raised as <see cref="NotionApiException"/>. Derive from it to replace the HTTP pipeline, for example with one that answers without
/// a network. See <see cref="INotionClient"/> for what the private API is and is not.
/// </remarks>
public class NotionClient : RestClient, INotionClient {

	/// <summary>A file of a block that Notion hosts, by its stable source. The main file of a block is also found by the block's ID.</summary>
	private record SignableFile(string Url, string BlockId, bool IsPrimary);

	/// <summary>One view of a database on a page, with what a query of it needs.</summary>
	private record CollectionViewInstance(string CollectionId, string ViewId, CollectionView View, string SpaceId);

	private readonly string _tokenV2;
	private readonly string _activeUserId;
	private readonly string _userAgent;
	private readonly string _userTimeZone;

	/// <summary>Creates a client that signs its requests with a session token.</summary>
	/// <param name="tokenV2">The value of the <c>token_v2</c> cookie of a signed-in user, or null to read public pages only.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public NotionClient(string tokenV2 = null, ILogger logger = null)
		: this(new NotionClientOptions { TokenV2 = tokenV2 }, logger) {
	}

	/// <summary>Creates a client from options.</summary>
	/// <param name="options">The session token, and optionally the address, acting user, time zone, retry policy and time limit.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public NotionClient(NotionClientOptions options, ILogger logger = null)
		: base(options?.BaseUrl ?? NotionClientOptions.DefaultBaseUrl, new JsonSerializerSettings(), logger) {
		// The options decide how every request is signed, repeated and limited.
		Guard.ArgumentNotNull(options, nameof(options));
		_tokenV2 = options.TokenV2;
		_activeUserId = options.ActiveUserId;
		_userAgent = options.UserAgent;
		_userTimeZone = options.UserTimeZone ?? NotionClientOptions.DefaultUserTimeZone;
		RetryPolicy = options.RetryPolicy;
		RequestTimeout = options.RequestTimeout;
	}

	/// <inheritdoc />
	public async Task<ExtendedRecordMap> GetPageAsync(string pageId, GetPageOptions options = null, CancellationToken cancellationToken = default) {
		// Load the first part of the page. A page that does not exist, or that the caller may not read, comes back without blocks.
		options ??= new GetPageOptions();
		var chunk = await LoadPageChunkAsync(pageId, options.ChunkLimit, options.ChunkNumber, cancellationToken);
		if (chunk?.RecordMap?.Blocks is not { Count: > 0 })
			throw new NotionApiException(HttpStatusCode.NotFound, "NotFound", null, $"Notion page not found: {pageId}");
		var recordMap = new ExtendedRecordMap();
		recordMap.Merge(chunk.RecordMap);
		var rootId = NotionId.Parse(pageId);
		if (!recordMap.Blocks.ContainsKey(rootId))
			rootId = recordMap.Blocks.Keys.First();

		// Fetch the blocks the page refers to that the first part left out, until none is missing. A block Notion does not return
		// stays in the map as an empty box, so it is asked for once.
		while (options.FetchMissingBlocks) {
			var missing = recordMap.GetPageContentBlockIds(rootId).Where(id => !recordMap.Blocks.ContainsKey(id)).ToArray();
			if (missing.Length == 0)
				break;
			recordMap.Merge((await GetBlocksAsync(missing, cancellationToken))?.RecordMap);
			foreach (var id in missing.Where(id => !recordMap.Blocks.ContainsKey(id)))
				recordMap.Blocks[id] = new RecordBox<Block>();
		}

		// Query every view of every database on the page, a few at a time, so the map holds the rows each view shows.
		if (options.FetchCollections) {
			var instances = recordMap.GetPageContentBlockIds(rootId)
				.Select(recordMap.GetBlock)
				.Where(block => block is { IsCollectionView: true, ViewIds: not null } && recordMap.GetCollectionId(block) != null)
				.SelectMany(block => block.ViewIds.Select(viewId => new CollectionViewInstance(recordMap.GetCollectionId(block), viewId,
					recordMap.GetCollectionView(viewId), block.SpaceId)))
				.ToArray();
			var parallelism = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, options.Concurrency), CancellationToken = cancellationToken };
			await Parallel.ForEachAsync(instances, parallelism, async (instance, token) => {
				// A public page can show a database its reader may not query, which Notion refuses. The page then comes without those rows.
				CollectionInstance data;
				try {
					var queryOptions = new QueryCollectionOptions { Limit = options.CollectionReducerLimit, SpaceId = instance.SpaceId };
					data = await QueryCollectionAsync(instance.CollectionId, instance.ViewId, instance.View, queryOptions, token);
				} catch (NotionApiException) when (!options.ThrowOnCollectionErrors) {
					return;
				}

				// The queries run side by side and the map is not safe for that, so each adds its rows in turn.
				using (Tools.Threads.EnterLockScope(recordMap)) {
					recordMap.Merge(data.RecordMap);
					if (!recordMap.CollectionQueries.TryGetValue(instance.CollectionId, out var views))
						recordMap.CollectionQueries[instance.CollectionId] = views = new Dictionary<string, CollectionQueryResult>();
					views[instance.ViewId] = data.Result;
				}
			});
		}

		// The remaining extras each complete the map in place.
		if (options.FetchRelationPages)
			await FetchRelationPagesAsync(recordMap, cancellationToken);
		if (options.SignFileUrls)
			await AddSignedUrlsAsync(recordMap, null, cancellationToken);
		return recordMap;
	}

	/// <inheritdoc />
	public Task<PageChunk> LoadPageChunkAsync(string pageId, int limit = 100, int chunkNumber = 0, CancellationToken cancellationToken = default) {
		// The page may be given by its ID in either form or by its address.
		var id = NotionId.Parse(pageId);
		Guard.Argument(id != null, nameof(pageId), $"Not a Notion page ID or address: {pageId}");
		var body = new JObject {
			["pageId"] = id,
			["limit"] = limit,
			["chunkNumber"] = chunkNumber,
			["cursor"] = new JObject { ["stack"] = new JArray() },
			["verticalColumns"] = false
		};
		return PostAsync<PageChunk>("loadPageChunk", body, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<PageChunk> GetBlocksAsync(IEnumerable<string> blockIds, CancellationToken cancellationToken = default) {
		// Blocks are records of the block table.
		Guard.ArgumentNotNull(blockIds, nameof(blockIds));
		return SyncRecordValuesAsync(blockIds.Select(id => new RecordPointer(RecordPointer.BlockTable, id)), cancellationToken);
	}

	/// <inheritdoc />
	public Task<PageChunk> GetCollectionViewsAsync(IEnumerable<string> collectionViewIds, CancellationToken cancellationToken = default) {
		// Views are records of the collection view table.
		Guard.ArgumentNotNull(collectionViewIds, nameof(collectionViewIds));
		return SyncRecordValuesAsync(collectionViewIds.Select(id => new RecordPointer(RecordPointer.CollectionViewTable, id)), cancellationToken);
	}

	/// <inheritdoc />
	public Task<PageChunk> SyncRecordValuesAsync(IEnumerable<RecordPointer> records, CancellationToken cancellationToken = default) {
		// A version of minus one asks for the current state of each record, whatever the caller holds.
		Guard.ArgumentNotNull(records, nameof(records));
		var requests = new JArray(records.Select(record => new JObject { ["table"] = record.Table, ["id"] = record.Id, ["version"] = -1 }));
		return PostAsync<PageChunk>("syncRecordValuesMain", new JObject { ["requests"] = requests }, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<RecordValues<User>> GetUsersAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default) {
		// Users are records of the user table.
		Guard.ArgumentNotNull(userIds, nameof(userIds));
		var requests = new JArray(userIds.Select(id => new JObject { ["id"] = id, ["table"] = RecordPointer.UserTable }));
		return PostAsync<RecordValues<User>>("getRecordValues", new JObject { ["requests"] = requests }, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<CollectionInstance> QueryCollectionAsync(
		string collectionId,
		string collectionViewId,
		CollectionView collectionView = null,
		QueryCollectionOptions options = null,
		CancellationToken cancellationToken = default
	) {
		// A board groups by its columns and any other view by its group setting.
		Guard.ArgumentNotNullOrEmpty(collectionId, nameof(collectionId));
		Guard.ArgumentNotNullOrEmpty(collectionViewId, nameof(collectionViewId));
		options ??= new QueryCollectionOptions();
		var format = collectionView?.Format;
		var isBoard = collectionView?.Type == "board";
		var groupBy = isBoard ? format?.BoardColumnsBy : format?.CollectionGroupBy;
		var userTimeZone = options.UserTimeZone ?? _userTimeZone;

		// The view's quick filters and its saved filter both narrow the rows.
		var filters = new JArray();
		foreach (var quickFilter in format?.PropertyFilters?.Select(entry => entry["filter"]).OfType<JObject>() ?? []) {
			var filter = new JObject();
			if (quickFilter["filter"] != null)
				filter["filter"] = quickFilter["filter"].DeepClone();
			if (quickFilter["property"] != null)
				filter["property"] = quickFilter["property"].DeepClone();
			filters.Add(filter);
		}
		foreach (var savedFilter in collectionView?.Query2?["filter"]?["filters"] as JArray ?? [])
			filters.Add(savedFilter.DeepClone());

		// A view without grouping asks for one list of rows. The view's saved query supplies its sort and aggregations.
		var loader = new JObject { ["type"] = "reducer" };
		var reducers = new JObject();
		loader["reducers"] = reducers;
		if (groupBy is null or { Type: JTokenType.Null }) {
			reducers[CollectionQueryResult.ResultsReducer] = new JObject { ["type"] = "results", ["limit"] = options.Limit,
				["loadContentCover"] = options.LoadContentCover };
			loader["sort"] = new JArray();
		} else {
			// A grouped view asks for its groups in their order, and for each group the rows in it and how many there are.
			var groups = (format.BoardColumns ?? format.CollectionGroups ?? []).OfType<JObject>().ToArray();
			var groupOrder = new JArray();
			var groupsReducer = new JObject { ["type"] = "groups", ["version"] = "v2", ["groupBy"] = groupBy.DeepClone() };
			if (collectionView.Query2?["filter"] is { } viewFilter)
				groupsReducer["filter"] = viewFilter.DeepClone();
			groupsReducer["groupSortPreference"] = groupOrder;
			groupsReducer["limit"] = options.Limit;
			reducers[isBoard ? "board_columns" : $"{collectionView.Type}_groups"] = groupsReducer;
			foreach (var group in groups) {
				// A group is the rows whose grouped column has the group's value. The group without a value holds the rows where it is empty.
				var property = group["property"];
				var value = group["value"]?["value"];
				var valueType = (string)group["value"]?["type"];
				var isUncategorized = value is null or { Type: JTokenType.Null or JTokenType.Undefined };
				var dateRange = isUncategorized ? null : (value as JObject)?["range"];
				var innerValue = isUncategorized ? null : (value as JObject)?["value"] ?? value;
				var label = isUncategorized ? "uncategorized" : dateRange != null ? (string)(dateRange["start_date"] ?? dateRange["end_date"]) : innerValue.ToString();

				// The order of the groups names each by its column and value. What the view leaves out of a group is left out here too.
				var groupValue = new JObject();
				if (valueType != null)
					groupValue["type"] = valueType;
				if (!isUncategorized)
					groupValue["value"] = value.DeepClone();
				var orderEntry = new JObject();
				var rowFilter = new JObject();
				if (property != null) {
					orderEntry["property"] = property.DeepClone();
					rowFilter["property"] = property.DeepClone();
				}
				orderEntry["value"] = groupValue;
				groupOrder.Add(orderEntry);

				// The rows of the group are found by a filter on the column, whose operator depends on the column's type.
				var groupFilter = new JObject();
				var filterOperator = isUncategorized
					? "is_empty"
					: valueType switch {
						"checkbox" => "checkbox_is",
						"url" or "text" => "string_starts_with",
						"select" => "enum_is",
						"multi_select" => "enum_contains",
						"created_time" => "date_is_within",
						_ => null
					};
				if (filterOperator != null)
					groupFilter["operator"] = filterOperator;
				if (!isUncategorized)
					groupFilter["value"] = new JObject { ["type"] = "exact", ["value"] = (dateRange ?? innerValue).DeepClone() };
				rowFilter["filter"] = groupFilter;
				var rowsOfGroup = new JObject { ["operator"] = "and", ["filters"] = new JArray(rowFilter) };

				// One reducer counts the rows of the group and one lists them.
				reducers[$"{(isBoard ? "board" : "group_aggregation")}:{valueType}:{label}"] = new JObject {
					["type"] = "aggregation",
					["aggregation"] = new JObject { ["aggregator"] = "count" },
					["filter"] = rowsOfGroup
				};
				reducers[$"results:{valueType}:{label}"] = new JObject { ["type"] = "results", ["limit"] = options.Limit, ["filter"] = rowsOfGroup.DeepClone() };
			}
		}
		foreach (var saved in collectionView?.Query2?.Properties() ?? [])
			loader[saved.Name] = saved.Value.DeepClone();
		loader["filter"] = new JObject { ["filters"] = filters, ["operator"] = "and" };
		loader["searchQuery"] = options.SearchQuery ?? string.Empty;
		loader["userTimeZone"] = userTimeZone;

		// Notion needs the workspace named for a collection the caller reaches through a shared page.
		var body = new JObject {
			["collection"] = new JObject { ["id"] = collectionId },
			["collectionView"] = new JObject { ["id"] = collectionViewId },
			["source"] = new JObject { ["type"] = "collection", ["id"] = collectionId },
			["loader"] = loader
		};
		var headers = string.IsNullOrEmpty(options.SpaceId) ? null : new Dictionary<string, string> { ["x-notion-space-id"] = options.SpaceId };
		return PostAsync<CollectionInstance>("queryCollection", body, new Dictionary<string, string> { ["src"] = "initial_load" }, headers,
			cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<SignedUrlResponse> GetSignedFileUrlsAsync(IEnumerable<SignedUrlRequest> urls, CancellationToken cancellationToken = default) {
		// The files are signed in the order given.
		Guard.ArgumentNotNull(urls, nameof(urls));
		return PostAsync<SignedUrlResponse>("getSignedFileUrls", new JObject { ["urls"] = JArray.FromObject(urls.ToArray()) }, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public async Task AddSignedUrlsAsync(ExtendedRecordMap recordMap, IEnumerable<string> blockIds = null, CancellationToken cancellationToken = default) {
		// Collect every file Notion hosts that a block's presentation or properties mention. Rows and other blocks outside the page
		// are included by default, since they may be shown from the same map.
		Guard.ArgumentNotNull(recordMap, nameof(recordMap));
		recordMap.SignedUrls = new Dictionary<string, string>();
		var files = new List<SignableFile>();
		foreach (var block in (blockIds ?? recordMap.Blocks.Keys.ToArray()).Select(recordMap.GetBlock).Where(block => block != null)) {
			// The main file of a page is its cover and that of any other block its source.
			var primaryUrl = block.Type == BlockType.Page ? block.Format?.PageCover : block.Properties?.GetValueOrDefault(PropertyMap.Source)?.FirstOrDefault()?.Text;
			var primarySource = NotionFileUrl.GetStableSource(primaryUrl);
			var texts = new[] { block.Format == null ? null : JToken.FromObject(block.Format), block.Properties == null ? null : JToken.FromObject(block.Properties) }
				.OfType<JContainer>()
				.SelectMany(container => container.Descendants().OfType<JValue>())
				.Where(value => value.Type == JTokenType.String)
				.Select(value => (string)value);
			foreach (var source in texts.Prepend(primaryUrl).Select(NotionFileUrl.GetStableSource).Where(source => source != null).Distinct())
				files.Add(new SignableFile(source, block.Id, source == primarySource));
		}
		if (files.Count == 0)
			return;

		// Each file is keyed by its source, and a block's main file by the block's ID too.
		var signed = await GetSignedFileUrlsAsync(files.Select(file => new SignedUrlRequest(file.Url, file.BlockId)), cancellationToken);
		for (var i = 0; i < files.Count && i < signed.SignedUrls.Length; i++) {
			if (signed.SignedUrls[i] == null)
				continue;
			recordMap.SignedUrls[files[i].Url] = signed.SignedUrls[i];
			if (files[i].IsPrimary)
				recordMap.SignedUrls[files[i].BlockId] = signed.SignedUrls[i];
		}
	}

	/// <inheritdoc />
	public async Task FetchRelationPagesAsync(RecordMap recordMap, CancellationToken cancellationToken = default) {
		// Each round fetches the pages that the rows now in the map relate to. Those pages can be rows with relations of their own,
		// so the rounds go on until nothing is missing, to a depth of ten.
		Guard.ArgumentNotNull(recordMap, nameof(recordMap));
		for (var round = 0; round < 10; round++) {
			var related = new HashSet<string>(StringComparer.Ordinal);
			foreach (var row in recordMap.Blocks.Values.Select(box => box?.Value)
				.Where(block => block is { ParentTable: RecordPointer.CollectionTable, Properties: not null })) {
				// A relation holds one mention of a page per related row.
				var schema = recordMap.GetCollection(row.ParentId)?.Schema;
				foreach (var (columnId, decorations) in row.Properties.Where(property => schema != null && schema.TryGetValue(property.Key, out var column)
					&& column.Type == "relation")) {
					foreach (var pageId in decorations.Where(decoration => decoration.Text == Decoration.MentionText)
						.Select(decoration => decoration.FindFormat(DecorationType.Page)?.Text))
						if (!string.IsNullOrEmpty(pageId))
							related.Add(pageId);
				}
			}
			var missing = related.Where(id => !recordMap.Blocks.ContainsKey(id)).ToArray();
			if (missing.Length == 0)
				return;

			// A page Notion does not return stays in the map as an empty box, so it is asked for once.
			recordMap.Merge((await GetBlocksAsync(missing, cancellationToken))?.RecordMap);
			foreach (var id in missing.Where(id => !recordMap.Blocks.ContainsKey(id)))
				recordMap.Blocks[id] = new RecordBox<Block>();
		}
	}

	/// <inheritdoc />
	public Task<SearchResults> SearchAsync(SearchRequest request, CancellationToken cancellationToken = default) {
		// A search runs below a page, or across a workspace when no page is given.
		Guard.ArgumentNotNull(request, nameof(request));
		var ancestorId = NotionId.Parse(request.AncestorId);
		Guard.Argument(ancestorId != null || !string.IsNullOrEmpty(request.SpaceId), nameof(request), "A search needs an ancestor page or a workspace");
		var body = new JObject { ["type"] = ancestorId != null ? "BlocksInAncestor" : "BlocksInSpace" };
		if (ancestorId != null) {
			body["source"] = "quick_find_public";
			body["ancestorId"] = ancestorId;
		} else {
			body["source"] = "quick_find";
			body["spaceId"] = request.SpaceId;
		}
		body["sort"] = JObject.FromObject(request.Sort ?? new SearchSort());
		body["limit"] = request.Limit;
		body["query"] = request.Query ?? string.Empty;
		body["filters"] = JObject.FromObject(request.Filters ?? new SearchFilters());
		return PostAsync<SearchResults>("search", body, cancellationToken: cancellationToken);
	}

	/// <summary>Adds the session cookie, and the acting user when one was chosen. A client without a token sends neither and reads public pages.</summary>
	/// <param name="httpRequest">The request about to be sent.</param>
	protected override void PrepareHttpRequestInternal(HttpRequestMessage httpRequest) {
		// The handler keeps no cookies of its own, so the header is the only cookie sent.
		if (!string.IsNullOrEmpty(_tokenV2))
			httpRequest.Headers.TryAddWithoutValidation("Cookie", $"token_v2={_tokenV2}");
		if (!string.IsNullOrEmpty(_activeUserId))
			httpRequest.Headers.Add("x-notion-active-user-header", _activeUserId);
		if (!string.IsNullOrEmpty(_userAgent))
			httpRequest.Headers.TryAddWithoutValidation("User-Agent", _userAgent);
	}

	/// <summary>Creates a handler that keeps no cookies, so a reply of Notion cannot replace the session the options chose.</summary>
	protected override HttpMessageHandler CreateHttpMessageHandler()
		=> new HttpClientHandler { UseCookies = false };

	/// <summary>Makes a <see cref="NotionApiException"/> of an error reply.</summary>
	/// <param name="response">The reply that reports the error.</param>
	protected override async Task<Exception> BuildExceptionAsync(HttpResponseMessage response) {
		// Notion describes an error as JSON. A reply that is not JSON, such as a gateway's page, keeps its status alone.
		var body = await response.Content.ReadAsStringAsync();
		var error = string.IsNullOrWhiteSpace(body) ? null : Tools.Exceptions.TryOrDefault(() => JsonConvert.DeserializeObject<NotionApiError>(body), null);
		return new NotionApiException(
			response.StatusCode,
			error?.Name,
			error?.ErrorId,
			error?.Message ?? $"Notion answered {(int)response.StatusCode} {response.ReasonPhrase}"
		);
	}
}

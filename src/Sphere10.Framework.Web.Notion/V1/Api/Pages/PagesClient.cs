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

/// <summary>Sends the page calls of the Notion API through a REST client.</summary>
public sealed class PagesClient : IPagesClient {

	private readonly IRestClient _client;

	/// <summary>Creates the client of the page endpoints.</summary>
	/// <param name="client">The REST client that sends the requests, usually a <see cref="NotionClient"/>.</param>
	public PagesClient(IRestClient client) {
		Guard.ArgumentNotNull(client, nameof(client));
		_client = client;
	}

	/// <inheritdoc />
	public Task<Page> CreateAsync(PagesCreateParameters pagesCreateParameters, CancellationToken cancellationToken = default) {
		// A page needs its parent and its property values. The parameters are the body.
		Guard.ArgumentNotNull(pagesCreateParameters, nameof(pagesCreateParameters));
		Guard.ArgumentNotNull(pagesCreateParameters.Parent, nameof(pagesCreateParameters.Parent));
		Guard.ArgumentNotNull(pagesCreateParameters.Properties, nameof(pagesCreateParameters.Properties));
		return _client.PostAsync<Page>("/v1/pages", pagesCreateParameters, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<Page> RetrieveAsync(string pageId, CancellationToken cancellationToken = default) {
		// The page is named in the address.
		Guard.ArgumentNotNullOrEmpty(pageId, nameof(pageId));
		return _client.GetAsync<Page>($"/v1/pages/{pageId}", cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<Page> UpdateAsync(string pageId, PagesUpdateParameters pagesUpdateParameters, CancellationToken cancellationToken = default) {
		// The page is named in the address and the parameters are the body.
		Guard.ArgumentNotNullOrEmpty(pageId, nameof(pageId));
		return _client.PatchAsync<Page>($"/v1/pages/{pageId}", pagesUpdateParameters, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<IPropertyItemObject> RetrievePagePropertyItemAsync(
		RetrievePropertyItemParameters retrievePropertyItemParameters,
		CancellationToken cancellationToken = default) {
		// The page and the property are named in the address.
		Guard.ArgumentNotNull(retrievePropertyItemParameters, nameof(retrievePropertyItemParameters));
		Guard.ArgumentNotNullOrEmpty(retrievePropertyItemParameters.PageId, nameof(retrievePropertyItemParameters.PageId));
		Guard.ArgumentNotNullOrEmpty(retrievePropertyItemParameters.PropertyId, nameof(retrievePropertyItemParameters.PropertyId));

		// The page of a list of values is chosen in the query string. A parameter without a value is left out of the address.
		var query = new Dictionary<string, string> {
			["start_cursor"] = retrievePropertyItemParameters.StartCursor,
			["page_size"] = retrievePropertyItemParameters.PageSize?.ToString()
		};
		return _client.GetAsync<IPropertyItemObject>(
			$"/v1/pages/{retrievePropertyItemParameters.PageId}/properties/{retrievePropertyItemParameters.PropertyId}",
			query,
			cancellationToken: cancellationToken
		);
	}

	/// <inheritdoc />
	public Task<PageMarkdownResponse> RetrieveAsMarkdownAsync(RetrievePageAsMarkdownRequest request, CancellationToken cancellationToken = default) {
		// The page is named in the address, and the query string says whether transcripts are included.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrEmpty(request.PageId, nameof(request.PageId));
		var query = new Dictionary<string, string> {
			["include_transcript"] = request.IncludeTranscript ? "true" : "false",
			["markdown_version"] = request.MarkdownVersion
		};
		return _client.GetAsync<PageMarkdownResponse>($"/v1/pages/{request.PageId}/markdown", query, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<Page> MoveAsync(MovePageRequest request, CancellationToken cancellationToken = default) {
		// The page is named in the address, and the request without the page's ID is the body.
		Guard.ArgumentNotNull(request, nameof(request));
		Guard.ArgumentNotNullOrEmpty(request.PageId, nameof(request.PageId));
		Guard.ArgumentNotNull(request.Parent, nameof(request.Parent));
		return _client.PostAsync<Page>($"/v1/pages/{request.PageId}/move", request, cancellationToken: cancellationToken);
	}

	/// <inheritdoc />
	public Task<PageMarkdownResponse> UpdateMarkdownAsync(string pageId, UpdatePageMarkdownBody body, CancellationToken cancellationToken = default) {
		// The page is named in the address and the operation is the body.
		Guard.ArgumentNotNull(pageId, nameof(pageId));
		Guard.ArgumentNotNull(body, nameof(body));
		return _client.PatchAsync<PageMarkdownResponse>($"/v1/pages/{pageId}/markdown", body, cancellationToken: cancellationToken);
	}
}

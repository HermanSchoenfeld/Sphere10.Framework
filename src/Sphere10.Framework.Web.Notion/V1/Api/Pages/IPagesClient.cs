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

/// <summary>The pages of the workspace, with their property values and their content as Markdown.</summary>
public interface IPagesClient {

	/// <summary>
	/// Creates a page in a database or under another page. Under a database the property values must fit the database's schema, and
	/// under a page the only valid property is the title.
	/// </summary>
	/// <param name="pagesCreateParameters">The parent and the property values of the new page, and optionally its content, icon, cover, template and position.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The new page.</returns>
	Task<Page> CreateAsync(PagesCreateParameters pagesCreateParameters, CancellationToken cancellationToken = default);

	/// <summary>Fetches a page with its property values.</summary>
	/// <param name="pageId">The ID of the page.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The page.</returns>
	Task<Page> RetrieveAsync(string pageId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Updates the property values, icon, cover, lock and trash state of a page, and applies a template to it. A property that the update
	/// does not name stays as it is.
	/// </summary>
	/// <param name="pageId">The ID of the page.</param>
	/// <param name="pagesUpdateParameters">What changes on the page.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The updated page.</returns>
	Task<Page> UpdateAsync(string pageId, PagesUpdateParameters pagesUpdateParameters, CancellationToken cancellationToken = default);

	/// <summary>
	/// Fetches one property of a page. Depending on the type of the property the reply is its value, or a list of values that is read
	/// a page at a time.
	/// </summary>
	/// <param name="retrievePropertyItemParameters">The page and the property, and for a list of values where the page of values starts and how many it holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The property item, or a page of property items.</returns>
	Task<IPropertyItemObject> RetrievePagePropertyItemAsync(
		RetrievePropertyItemParameters retrievePropertyItemParameters,
		CancellationToken cancellationToken = default);

	/// <summary>Fetches the content of a page as Notion's enhanced Markdown.</summary>
	/// <param name="request">The page, and whether the transcripts of its meeting notes are included.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The Markdown of the page, whether it was cut short, and the blocks that could not be loaded.</returns>
	Task<PageMarkdownResponse> RetrieveAsMarkdownAsync(RetrievePageAsMarkdownRequest request, CancellationToken cancellationToken = default);

	/// <summary>Moves a page under a new parent, which is a database or another page.</summary>
	/// <param name="request">The page and its new parent.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The page after the move.</returns>
	Task<Page> MoveAsync(MovePageRequest request, CancellationToken cancellationToken = default);

	/// <summary>
	/// Changes the content of a page with Notion's enhanced Markdown. One call inserts content, replaces a range of it, searches and
	/// replaces within it, or replaces all of it.
	/// </summary>
	/// <param name="pageId">The ID of the page.</param>
	/// <param name="body">
	/// The operation, one of <see cref="InsertContentMarkdownBody"/>, <see cref="ReplaceContentRangeMarkdownBody"/>,
	/// <see cref="UpdateContentMarkdownBody"/> and <see cref="ReplaceContentMarkdownBody"/>.
	/// </param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The Markdown of the page after the change.</returns>
	Task<PageMarkdownResponse> UpdateMarkdownAsync(string pageId, UpdatePageMarkdownBody body, CancellationToken cancellationToken = default);
}

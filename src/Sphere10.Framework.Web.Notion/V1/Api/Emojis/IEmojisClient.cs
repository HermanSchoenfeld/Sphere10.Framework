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

/// <summary>The custom emojis of the workspace.</summary>
public interface IEmojisClient {

	/// <summary>Lists the custom emojis of the workspace, a page at a time.</summary>
	/// <param name="request">Where the page starts and how many emojis it holds.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of custom emojis.</returns>
	Task<ListEmojisResponse> ListAsync(ListEmojisRequest request, CancellationToken cancellationToken = default);
}

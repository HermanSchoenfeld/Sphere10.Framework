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

/// <summary>The users of the workspace and the integration's own bot user.</summary>
public interface IUsersClient {

	/// <summary>Fetches a user by its ID.</summary>
	/// <param name="userId">The ID of the user.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The user, who is a person or a bot.</returns>
	Task<User> RetrieveAsync(string userId, CancellationToken cancellationToken = default);

	/// <summary>Lists the first page of the users of the workspace. A page may hold fewer users than its size.</summary>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The first page of users.</returns>
	Task<ListUsersResponse> ListAsync(CancellationToken cancellationToken = default);

	/// <summary>Lists the users of the workspace, a page at a time. A page may hold fewer users than its size.</summary>
	/// <param name="listUsersRequest">Where the page starts and how many users it holds, or null for the first page.</param>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>A page of users.</returns>
	Task<ListUsersResponse> ListAsync(ListUsersRequest listUsersRequest, CancellationToken cancellationToken = default);

	/// <summary>Fetches the bot user of the token that the client signs its requests with.</summary>
	/// <param name="cancellationToken">Cancels the call.</param>
	/// <returns>The bot, whose owner is the workspace or the person who authorized the integration.</returns>
	Task<User> MeAsync(CancellationToken cancellationToken = default);
}

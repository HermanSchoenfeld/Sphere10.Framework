// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// The first token of every packet that <see cref="ClientWebSocketsDataSource{TItem}"/> and <see cref="ServerWebSocketsDataSource{TItem}"/> exchange.
/// The client sends a request verb; the server answers with the matching reply verb followed by its item count.
/// </summary>
internal static class WebSocketsDataSourceVerbs {
	public const string New = "new";
	public const string Read = "read";
	public const string Refresh = "refresh";
	public const string Update = "update";
	public const string Delete = "delete";
	public const string NewReturn = "newreturn";
	public const string CreateReturn = "createreturn";
	public const string ReadReturn = "readreturn";
	public const string RefreshReturn = "refreshreturn";
	public const string UpdateReturn = "updatereturn";
	public const string ValidateReturn = "validatereturn";
	public const string DeleteReturn = "deletereturn";
	public const string CountReturn = "countreturn";
}

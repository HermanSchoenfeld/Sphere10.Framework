// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.Notion;

/// <summary>
/// Notion through both of its APIs. A caller takes the client of the API it needs from here, and the two clients end together when
/// this is disposed.
/// </summary>
/// <remarks>
/// The official API (<see cref="V1"/>) is documented and stable, reads and writes, and sees what an integration was given. The
/// private API (<see cref="V3"/>) is the one Notion's own applications use: it returns the presentation the official API leaves out
/// and many records in one call, but Notion changes it without notice. Each API keeps its own object model in its own namespace.
/// </remarks>
public interface INotionApi : IDisposable {

	/// <summary>The client of the official API, version 1.</summary>
	V1.INotionClient V1 { get; }

	/// <summary>The client of the private API, version 3.</summary>
	V3.INotionClient V3 { get; }

	/// <summary>
	/// Whether the private API is signed with the <c>token_v2</c> cookie of a user. Without it <see cref="V3"/> reads public pages only.
	/// </summary>
	bool HasPrivateSession { get; }
}

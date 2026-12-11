// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// The Notion API version 1, the official API of integrations. Each property is the client of one family of endpoints. The client is
/// a REST client itself, whose own calls reach an endpoint the families do not cover.
/// </summary>
/// <remarks>Dispose the client when done with it.</remarks>
public interface INotionClient : IRestClient, IDisposable {

	/// <summary>The OAuth token endpoints: create, refresh, introspect and revoke.</summary>
	IAuthenticationClient Authentication { get; }

	/// <summary>The users of the workspace and the integration's own bot user.</summary>
	IUsersClient Users { get; }

	/// <summary>Databases, each of which holds one or more data sources.</summary>
	IDatabasesClient Databases { get; }

	/// <summary>Pages and their properties.</summary>
	IPagesClient Pages { get; }

	/// <summary>The search over the pages and data sources shared with the integration.</summary>
	ISearchClient Search { get; }

	/// <summary>Blocks, the content of pages.</summary>
	IBlocksClient Blocks { get; }

	/// <summary>Comments on pages and blocks.</summary>
	ICommentsClient Comments { get; }

	/// <summary>File uploads, in one part or several.</summary>
	IFileUploadsClient FileUploads { get; }

	/// <summary>Data sources, the tables of a database, and the queries over their rows.</summary>
	IDataSourcesClient DataSources { get; }

	/// <summary>The views of a database.</summary>
	IViewsClient Views { get; }

	/// <summary>The custom emojis of the workspace.</summary>
	IEmojisClient Emojis { get; }
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using OfficialApi = Sphere10.Framework.Web.Notion.V1;
using PrivateApi = Sphere10.Framework.Web.Notion.V3;

namespace Sphere10.Framework.Web.Notion;

/// <summary>
/// Notion through both of its APIs. Create it with the token of an integration, and with the <c>token_v2</c> cookie of a user when the
/// private API is to read what is not public, then take the client of the API a call needs:
/// <code>
/// using var notion = new NotionApi("secret_...", tokenV2);
/// var page = await notion.V1.Pages.RetrieveAsync(pageId);
/// var records = await notion.V3.GetPageAsync(pageId);
/// </code>
/// </summary>
/// <remarks>
/// A client is created when it is first asked for, so an API that is never called costs nothing, and both end with this object. Use the
/// constructor that takes clients to combine clients made elsewhere, such as ones that answer without a network.
/// </remarks>
public class NotionApi : SyncDisposable, INotionApi {

	private readonly SynchronizedLazyLoad<OfficialApi.INotionClient> _v1;
	private readonly SynchronizedLazyLoad<PrivateApi.INotionClient> _v3;
	private readonly bool _ownsClients;

	/// <summary>Creates the clients from the two tokens, with the defaults of each API for everything else.</summary>
	/// <param name="authToken">The token of the integration, or the access token of an OAuth connection, for the official API.</param>
	/// <param name="tokenV2">The <c>token_v2</c> cookie of a signed-in user for the private API, or null to read public pages only there.</param>
	/// <param name="logger">Receives each request and reply at debug level, or null for no logging.</param>
	public NotionApi(string authToken, string tokenV2 = null, ILogger logger = null)
		: this(new NotionApiOptions { V1 = { AuthToken = authToken }, V3 = { TokenV2 = tokenV2 } }, logger) {
	}

	/// <summary>Creates the clients from options.</summary>
	/// <param name="options">The options of the client of each API.</param>
	/// <param name="logger">Receives each request, reply and repetition at debug level, or null for no logging.</param>
	public NotionApi(NotionApiOptions options, ILogger logger = null) {
		// Each client is made from its own options the first time it is asked for, and belongs to this object.
		Guard.ArgumentNotNull(options, nameof(options));
		Guard.ArgumentNotNull(options.V1, nameof(options) + "." + nameof(options.V1));
		Guard.ArgumentNotNull(options.V3, nameof(options) + "." + nameof(options.V3));
		_v1 = new SynchronizedLazyLoad<OfficialApi.INotionClient>(() => new OfficialApi.NotionClient(options.V1, logger));
		_v3 = new SynchronizedLazyLoad<PrivateApi.INotionClient>(() => new PrivateApi.NotionClient(options.V3, logger));
		_ownsClients = true;
		HasPrivateSession = !string.IsNullOrWhiteSpace(options.V3.TokenV2);
	}

	/// <summary>Combines two clients made elsewhere.</summary>
	/// <param name="v1">The client of the official API.</param>
	/// <param name="v3">The client of the private API.</param>
	/// <param name="hasPrivateSession">Whether the client of the private API is signed with the <c>token_v2</c> cookie of a user.</param>
	/// <param name="ownsClients">Whether the clients end with this object. When false they are left to their creator.</param>
	public NotionApi(OfficialApi.INotionClient v1, PrivateApi.INotionClient v3, bool hasPrivateSession, bool ownsClients = false) {
		// The clients exist already, so they are taken at once and an owner ends them even when they were never asked for.
		Guard.ArgumentNotNull(v1, nameof(v1));
		Guard.ArgumentNotNull(v3, nameof(v3));
		_v1 = new SynchronizedLazyLoad<OfficialApi.INotionClient>(() => v1);
		_v3 = new SynchronizedLazyLoad<PrivateApi.INotionClient>(() => v3);
		_ = _v1.Value;
		_ = _v3.Value;
		_ownsClients = ownsClients;
		HasPrivateSession = hasPrivateSession;
	}

	/// <inheritdoc />
	public OfficialApi.INotionClient V1 => _v1.Value;

	/// <inheritdoc />
	public PrivateApi.INotionClient V3 => _v3.Value;

	/// <inheritdoc />
	public bool HasPrivateSession { get; }

	/// <summary>Ends the clients this object owns. A client that was never asked for was never created.</summary>
	protected override void DisposeInternal() {
		// Clients made elsewhere are left to their creator.
		if (!_ownsClients)
			return;
		if (_v1.Loaded)
			_v1.Value.Dispose();
		if (_v3.Loaded)
			_v3.Value.Dispose();
	}
}

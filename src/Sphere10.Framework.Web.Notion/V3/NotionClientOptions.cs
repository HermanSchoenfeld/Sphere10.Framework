// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// What a <see cref="NotionClient"/> needs to reach Notion's private API. Without a token only public pages can be read. With the
/// <c>token_v2</c> cookie of a signed-in user the client reads whatever that user can.
/// </summary>
public class NotionClientOptions {

	/// <summary>The address of the private API.</summary>
	public const string DefaultBaseUrl = "https://app.notion.com/api/v3";

	/// <summary>The time zone date filters are evaluated in unless another is given.</summary>
	public const string DefaultUserTimeZone = "America/New_York";

	/// <summary>
	/// The value of the <c>token_v2</c> cookie of a signed-in browser session, or null to read public pages only. It grants everything
	/// its user can do in Notion, so treat it as a password.
	/// </summary>
	public string TokenV2 { get; set; }

	/// <summary>The value of the <c>User-Agent</c> header, or null to send none.</summary>
	public string UserAgent { get; set; } = "dotnet-notion-client";

	/// <summary>The ID of the user to act as, for a token whose browser session holds several accounts. Null for the token's own user.</summary>
	public string ActiveUserId { get; set; }

	/// <summary>The address of the API, or null for <see cref="DefaultBaseUrl"/>.</summary>
	public string BaseUrl { get; set; }

	/// <summary>The IANA time zone that date filters of collection queries are evaluated in, or null for <see cref="DefaultUserTimeZone"/>.</summary>
	public string UserTimeZone { get; set; }

	/// <summary>
	/// Decides which failed requests are sent again. The default is a <see cref="NotionRetryPolicy"/>, since Notion limits the rate of
	/// its private API tightly. Null sends every request once.
	/// </summary>
	public IRestRetryPolicy RetryPolicy { get; set; } = new NotionRetryPolicy();

	/// <summary>How long one attempt may take before it fails with a <see cref="TimeoutException"/>, or null for no limit of the client's own.</summary>
	public TimeSpan? RequestTimeout { get; set; }
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// What a <see cref="NotionClient"/> needs to reach the Notion API version 1: the integration's token, and optionally another address,
/// API version, retry policy and time limit.
/// </summary>
public class NotionClientOptions {

	/// <summary>The address of the public Notion API.</summary>
	public const string DefaultBaseUrl = "https://api.notion.com/";

	/// <summary>The API version the object model of this library was written against.</summary>
	public const string DefaultNotionVersion = "2026-03-11";

	/// <summary>The token of the integration, or the access token of an OAuth connection, sent as the bearer of every request.</summary>
	public string AuthToken { get; set; }

	/// <summary>The address of the API, or null for <see cref="DefaultBaseUrl"/>.</summary>
	public string BaseUrl { get; set; }

	/// <summary>The value of the <c>Notion-Version</c> header, or null for <see cref="DefaultNotionVersion"/>.</summary>
	public string NotionVersion { get; set; }

	/// <summary>Decides which failed requests are sent again. Null, the default, sends every request once.</summary>
	public IRestRetryPolicy RetryPolicy { get; set; }

	/// <summary>How long one attempt may take before it fails with a <see cref="TimeoutException"/>, or null for no limit of the client's own.</summary>
	public TimeSpan? RequestTimeout { get; set; }
}

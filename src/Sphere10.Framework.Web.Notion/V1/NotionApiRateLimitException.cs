// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;

namespace Sphere10.Framework.Web.Notion.V1;

public sealed class NotionApiRateLimitException : NotionApiException {
	public TimeSpan? RetryAfter { get; }

	public NotionApiRateLimitException(
		HttpStatusCode statusCode,
		NotionAPIErrorCode? notionAPIErrorCode,
		string message,
		TimeSpan? retryAfter)
		: base(statusCode, notionAPIErrorCode, message) {
		RetryAfter = retryAfter;
		Data.Add("RetryAfter", retryAfter);
	}
}

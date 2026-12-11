// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Sphere10.Framework.Web.Notion.V1;

[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
public class NotionApiException : Exception {
	public NotionApiException(HttpStatusCode statusCode, NotionAPIErrorCode? notionAPIErrorCode, string message)
		: this(statusCode, notionAPIErrorCode, message, null) {
	}

	private NotionApiException(
		HttpStatusCode statusCode,
		NotionAPIErrorCode? notionAPIErrorCode,
		string message,
		Exception innerException) : base(message, innerException) {
		NotionAPIErrorCode = notionAPIErrorCode;
		StatusCode = statusCode;
		InitializeData();
	}

	private void InitializeData() {
		Data.Add("StatusCode", StatusCode);
		Data.Add("NotionApiErrorCode", NotionAPIErrorCode);
	}

	public NotionAPIErrorCode? NotionAPIErrorCode { get; }

	public HttpStatusCode StatusCode { get; }
}

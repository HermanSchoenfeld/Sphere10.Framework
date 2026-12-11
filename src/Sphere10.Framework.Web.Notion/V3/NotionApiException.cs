// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>An error reply of Notion's private API.</summary>
public class NotionApiException : Exception {

	/// <summary>Creates the exception.</summary>
	/// <param name="statusCode">The HTTP status of the reply.</param>
	/// <param name="name">The kind of failure Notion named, or null when the reply did not say.</param>
	/// <param name="errorId">The ID Notion gave the failure, or null when the reply had none.</param>
	/// <param name="message">What went wrong.</param>
	public NotionApiException(HttpStatusCode statusCode, string name, string errorId, string message)
		: base(message) {
		StatusCode = statusCode;
		Name = name;
		ErrorId = errorId;
	}

	/// <summary>The HTTP status of the reply.</summary>
	public HttpStatusCode StatusCode { get; }

	/// <summary>The kind of failure Notion named, such as <c>ValidationError</c>, or null when the reply did not say.</summary>
	public string Name { get; }

	/// <summary>The ID Notion gave the failure, or null when the reply had none.</summary>
	public string ErrorId { get; }
}

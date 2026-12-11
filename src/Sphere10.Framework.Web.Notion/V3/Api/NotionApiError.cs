// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The body of an error reply of the private API.</summary>
internal class NotionApiError {

	/// <summary>The ID Notion gave the failure, which its support can look up.</summary>
	[JsonProperty("errorId")]
	public string ErrorId { get; set; }

	/// <summary>The kind of failure, such as <c>ValidationError</c> or <c>UnauthorizedError</c>.</summary>
	[JsonProperty("name")]
	public string Name { get; set; }

	/// <summary>What went wrong.</summary>
	[JsonProperty("message")]
	public string Message { get; set; }
}

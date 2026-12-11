// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The reply to a request for signed file addresses.</summary>
public class SignedUrlResponse {

	/// <summary>The signed address of each file in the order asked, null for a file Notion would not sign.</summary>
	[JsonProperty("signedUrls")]
	public string[] SignedUrls { get; set; } = [];
}

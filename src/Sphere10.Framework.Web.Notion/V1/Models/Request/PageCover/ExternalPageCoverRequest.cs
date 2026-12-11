// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class ExternalPageCoverRequest : IPageCoverRequest {
	public string Type { get; set; } = PageCoverRequestTypes.External;

	[JsonProperty("external")]
	public Info External { get; set; }

	public class Info {
		/// <summary>
		/// The URL of the external file.
		/// </summary>
		[JsonProperty("url")]
		public string Url { get; set; }
	}
}

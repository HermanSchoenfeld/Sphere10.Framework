// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public class FileUploadIconRequest : IPageIconRequest {
	[JsonProperty("type")]
	public string Type => "file_upload";

	[JsonProperty("file_upload")]
	public FileUploadRequest FileUpload { get; set; }

	/// <summary>
	/// Additional data for future compatibility
	/// If you encounter properties that are not yet supported, please open an issue on GitHub.
	/// </summary>
	[JsonExtensionData]
	public IDictionary<string, object> AdditionalData { get; set; }

	public class FileUploadRequest {
		[JsonProperty("id")]
		public string Id { get; set; }

		/// <summary>
		/// Additional data for future compatibility
		/// If you encounter properties that are not yet supported, please open an issue on GitHub.
		/// </summary>
		[JsonExtensionData]
		public IDictionary<string, object> AdditionalData { get; set; }
	}
}

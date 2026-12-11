// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Describes the file upload that <see cref="IFileUploadsClient.CreateAsync"/> starts.</summary>
public class CreateFileUploadRequest {

	/// <summary>
	/// How the file is sent. A file larger than 20 MB is sent in several parts, and a file that is hosted publicly elsewhere for the
	/// time being is imported from its address. The default is a single part.
	/// </summary>
	[JsonProperty("mode")]
	[JsonConverter(typeof(StringEnumConverter))]
	public FileUploadMode Mode { get; set; }

	/// <summary>
	/// The name of the file. It is required for an upload in several parts or from an address, and otherwise replaces the name the
	/// file is sent under. It must include an extension, unless <see cref="ContentType"/> implies one.
	/// </summary>
	[JsonProperty("filename")]
	public string FileName { get; set; }

	/// <summary>
	/// The MIME type of the file, which is recommended for an upload in several parts. It must match the type of the content that is
	/// sent and the extension of <see cref="FileName"/>, if it has one.
	/// </summary>
	[JsonProperty("content_type")]
	public string ContentType { get; set; }

	/// <summary>
	/// The number of parts of an upload in several parts, from 1 to 1000. It must equal the number of parts that are sent, and so the
	/// number of the last part.
	/// </summary>
	[JsonProperty("number_of_parts")]
	public int? NumberOfParts { get; set; }

	/// <summary>The HTTPS address of a publicly reachable file, for an upload that Notion imports from an address.</summary>
	[JsonProperty("external_url")]
	public string ExternalUrl { get; set; }
}

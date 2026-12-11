// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>How the content of a file upload reaches Notion.</summary>
public enum FileUploadMode {

	/// <summary>The file is sent in one request.</summary>
	[EnumMember(Value = "single_part")]
	SinglePart,

	/// <summary>The file is sent in numbered parts and the upload is then completed, which a file larger than 20 MB needs.</summary>
	[EnumMember(Value = "multi_part")]
	MultiPart,

	/// <summary>Notion imports the file from a public address where it is hosted for the time being.</summary>
	[EnumMember(Value = "external_url")]
	ExternalUrl
}

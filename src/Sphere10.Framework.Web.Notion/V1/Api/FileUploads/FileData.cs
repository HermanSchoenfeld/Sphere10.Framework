// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A file, or one part of a file, as it is sent to a file upload.</summary>
public class FileData {

	/// <summary>The name of the file.</summary>
	public string FileName { get; set; }

	/// <summary>The content that is sent.</summary>
	public Stream Data { get; set; }

	/// <summary>The MIME type of the file.</summary>
	public string ContentType { get; set; }
}

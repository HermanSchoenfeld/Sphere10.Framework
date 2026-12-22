// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>A file that arrives with a submission for one photo, video or attachment field.</summary>
public class FormFileUpload {

	/// <summary>The identifier of the field the file is for.</summary>
	public string FieldName { get; set; }

	/// <summary>The file's name as the visitor's device gave it.</summary>
	public string FileName { get; set; }

	/// <summary>The file's media type as the visitor's device gave it.</summary>
	public string ContentType { get; set; }

	/// <summary>The size of the file in bytes.</summary>
	public long Length { get; set; }

	/// <summary>The content of the file, which the processor reads once and the caller disposes.</summary>
	public Stream Content { get; set; }
}

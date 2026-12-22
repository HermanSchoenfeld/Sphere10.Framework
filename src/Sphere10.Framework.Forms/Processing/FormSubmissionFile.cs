// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>A file stored with a submission. Its content is in the host's file store under <see cref="Key"/>.</summary>
public class FormSubmissionFile {

	/// <summary>The identifier of the field the file was uploaded for.</summary>
	public string Field { get; set; }

	/// <summary>The key of the file in the file store, which is also the value of the field.</summary>
	public Guid Key { get; set; }

	/// <summary>The file's name as the visitor's device gave it.</summary>
	public string FileName { get; set; }

	/// <summary>The file's media type as the visitor's device gave it.</summary>
	public string ContentType { get; set; }

	/// <summary>The size of the file in bytes.</summary>
	public long Length { get; set; }
}

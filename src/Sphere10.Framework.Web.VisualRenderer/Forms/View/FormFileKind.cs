// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>What a file field of a form takes.</summary>
public enum FormFileKind {
	/// <summary>Any file.</summary>
	Attachment,

	/// <summary>A picture.</summary>
	Photo,

	/// <summary>A video.</summary>
	Video,

	/// <summary>A signature, drawn in a box with a mouse, a finger or a pen.</summary>
	Signature
}

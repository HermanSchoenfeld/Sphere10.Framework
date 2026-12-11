// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new content of a PDF block.</summary>
[SuppressMessage("ReSharper", "InconsistentNaming")]
public class PDFUpdateBlock : UpdateBlock {

	/// <summary>The PDF file of the block, with its name and caption.</summary>
	[JsonProperty("pdf")]
	public IFileObjectInput PDF { get; set; }
}

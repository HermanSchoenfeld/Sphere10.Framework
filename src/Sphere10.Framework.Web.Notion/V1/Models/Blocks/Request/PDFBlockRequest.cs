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

[SuppressMessage("ReSharper", "InconsistentNaming")]
public class PDFBlockRequest : BlockObjectRequest, IColumnChildrenBlockRequest, INonColumnBlockRequest {
	[JsonProperty("pdf")]
	public FileObject PDF { get; set; }

	public override BlockType Type => BlockType.PDF;
}

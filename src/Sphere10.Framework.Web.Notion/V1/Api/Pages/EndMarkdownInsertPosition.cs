// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Places inserted Markdown at the end of the page.</summary>
public class EndMarkdownInsertPosition : MarkdownInsertPosition {

	/// <summary>Notion's name for the place, <c>end</c>.</summary>
	public override string Type => "end";
}

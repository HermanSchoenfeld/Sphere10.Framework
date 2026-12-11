// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// One change to the content of a page that <see cref="IPagesClient.UpdateMarkdownAsync"/> sends. The operations are
/// <see cref="InsertContentMarkdownBody"/>, <see cref="ReplaceContentRangeMarkdownBody"/>, <see cref="UpdateContentMarkdownBody"/> and
/// <see cref="ReplaceContentMarkdownBody"/>.
/// </summary>
public abstract class UpdatePageMarkdownBody {

	/// <summary>Notion's name for the operation, which is also the name of the member that holds its details.</summary>
	[JsonProperty("type")]
	public abstract string Type { get; }
}

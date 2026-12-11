// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Chooses the page whose content <see cref="IPagesClient.RetrieveAsMarkdownAsync"/> fetches as Markdown.</summary>
public class RetrievePageAsMarkdownRequest {

	/// <summary>
	/// The ID of the page. The ID of a block that a cut-short reply listed as not loaded is accepted too, and fetches that block with
	/// the blocks under it.
	/// </summary>
	public string PageId { get; set; }

	/// <summary>
	/// Whether the transcripts of meeting notes are included in full. When false, a placeholder with the address of the meeting note
	/// stands in for each transcript.
	/// </summary>
	public bool IncludeTranscript { get; set; }

	/// <summary>
	/// The Markdown dialect of the reply: <c>v2</c> for Notion-flavoured Markdown, which Notion recommends, or <c>v1</c> for the older
	/// one. Null leaves the choice to the API version.
	/// </summary>
	public string MarkdownVersion { get; set; }
}

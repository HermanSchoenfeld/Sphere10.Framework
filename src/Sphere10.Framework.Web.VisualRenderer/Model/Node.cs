// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// The root of every visual element: pages, blocks and the records of a database. Each class is the element of the same name in the
/// markup, and each plain property an attribute of the same name in camelCase.
/// </summary>
[JsonObject(MemberSerialization.OptIn)]
public abstract record Node {

	/// <summary>The node's anchor, unique in its page. Null lets the renderer number it.</summary>
	[XmlAttribute("id")]
	[JsonProperty("id", Order = -20, NullValueHandling = NullValueHandling.Ignore)]
	public string Id { get; init; }

	/// <summary>The identifier of the object the node was made from, such as a Notion block.</summary>
	[XmlAttribute("sourceId")]
	public string SourceId { get; init; }

	/// <summary>The type of the object the node was made from, such as <c>bulleted-list-item</c>. Null names the node's own class.</summary>
	[XmlAttribute("sourceType")]
	public string SourceType { get; init; }

	/// <summary>The kind of object the node was made from: a block, a page or a database.</summary>
	[XmlAttribute("objectType"), DefaultValue("block")]
	public string ObjectType { get; init; } = "block";

	/// <summary>What the text renderer writes in the node's place, an empty string included. Null lets it write the node's text.</summary>
	[XmlAttribute("plainText")]
	public string PlainText { get; init; }
}

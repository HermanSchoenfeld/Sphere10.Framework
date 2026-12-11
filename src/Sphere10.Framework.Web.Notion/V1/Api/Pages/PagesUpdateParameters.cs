// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>
/// Describes what <see cref="IPagesClient.UpdateAsync"/> changes on a page. A member left null is not sent, so that part of the page
/// stays as it is.
/// </summary>
public class PagesUpdateParameters {

	/// <summary>The new icon of the page, or null to leave the icon as it is.</summary>
	[JsonProperty("icon")]
	public IPageIconRequest Icon { get; set; }

	/// <summary>The new cover image of the page, or null to leave the cover as it is.</summary>
	[JsonProperty("cover")]
	public IPageCoverRequest Cover { get; set; }

	/// <summary>True moves the page to the trash and false restores it. Null leaves the page where it is.</summary>
	[JsonProperty("in_trash")]
	public bool? InTrash { get; set; }

	/// <summary>
	/// The property values to change by the name or ID of each property, or null for none. A property that is not named stays as it
	/// is.
	/// </summary>
	[JsonProperty("properties")]
	public IDictionary<string, PropertyValue> Properties { get; set; }

	/// <summary>
	/// The template to apply to the page, a <see cref="DefaultPageTemplate"/> or <see cref="TemplateIdPageTemplate"/>, or null for
	/// none. Together with <see cref="EraseContent"/> the content of the template replaces the content of the page.
	/// </summary>
	[JsonProperty("template")]
	public PageTemplate Template { get; set; }

	/// <summary>True erases all content of the page before the template, if any, is applied. Null leaves the content.</summary>
	[JsonProperty("erase_content")]
	public bool? EraseContent { get; set; }

	/// <summary>Whether the page is locked against editing in the Notion app, or null to leave the lock as it is.</summary>
	[JsonProperty("is_locked")]
	public bool? IsLocked { get; set; }
}

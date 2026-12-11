// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

public interface IObjectModificationData {
	/// <summary>
	///     Date and time when this object was created.
	/// </summary>
	[JsonProperty("created_time")]
	DateTime CreatedTime { get; set; }

	/// <summary>
	///     Date and time when this object was updated.
	/// </summary>
	[JsonProperty("last_edited_time")]
	DateTime LastEditedTime { get; set; }

	/// <summary>
	///     User who created the object.
	/// </summary>
	[JsonProperty("created_by")]
	PartialUser CreatedBy { get; set; }

	/// <summary>
	///     User who last modified the object.
	/// </summary>
	[JsonProperty("last_edited_by")]
	PartialUser LastEditedBy { get; set; }
}

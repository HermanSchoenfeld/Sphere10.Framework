// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>A timestamp of a page that a sort can order by.</summary>
[SuppressMessage("ReSharper", "UnusedMember.Global")]
public enum Timestamp {

	/// <summary>No timestamp that this model knows.</summary>
	[EnumMember(Value = null)]
	Unknown,

	/// <summary>When the page was created.</summary>
	[EnumMember(Value = "created_time")]
	CreatedTime,

	/// <summary>When the page was last edited.</summary>
	[EnumMember(Value = "last_edited_time")]
	LastEditedTime
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The kinds of object a search can be limited to.</summary>
public enum SearchObjectType {

	/// <summary>Pages.</summary>
	[EnumMember(Value = "page")]
	Page,

	/// <summary>Data sources.</summary>
	[EnumMember(Value = "data_source")]
	DataSource
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Runtime.Serialization;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The kind of object a data source query is limited to.</summary>
public enum QueryResultType {

	/// <summary>No kind that this model knows.</summary>
	[EnumMember(Value = null)]
	Unknown,

	/// <summary>Pages only.</summary>
	[EnumMember(Value = "page")]
	Page,

	/// <summary>Data sources only, which a wiki holds beside its pages.</summary>
	[EnumMember(Value = "data_source")]
	DataSource
}

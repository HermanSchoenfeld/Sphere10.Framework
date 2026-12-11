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

/// <summary>The direction of a sort.</summary>
[SuppressMessage("ReSharper", "UnusedMember.Global")]
public enum Direction {

	/// <summary>No direction that this model knows.</summary>
	[EnumMember(Value = null)]
	Unknown,

	/// <summary>From the lowest value to the highest.</summary>
	[EnumMember(Value = "ascending")]
	Ascending,

	/// <summary>From the highest value to the lowest.</summary>
	[EnumMember(Value = "descending")]
	Descending
}

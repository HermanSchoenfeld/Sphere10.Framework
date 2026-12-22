// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// The value of one property of a database record. A value names its property by key; a record whose values name none holds them in the
/// order of its database's properties.
/// </summary>
public abstract record VisualValue {

	/// <summary>The key of the property the value belongs to, or null when the record's values follow the order of the properties.</summary>
	[XmlAttribute("property")]
	public string Property { get; init; }
}

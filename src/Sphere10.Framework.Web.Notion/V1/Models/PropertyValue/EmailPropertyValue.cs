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
///     Email property value object.
/// </summary>
public class EmailPropertyValue : PropertyValue {
	public override PropertyValueType Type => PropertyValueType.Email;

	/// <summary>
	///     Describes an email address.
	/// </summary>
	[JsonProperty("email", NullValueHandling = NullValueHandling.Include)]
	public string Email { get; set; }
}

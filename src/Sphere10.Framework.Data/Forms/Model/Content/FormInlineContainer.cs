// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Data.Forms;

/// <summary>An inline element that holds text, such as bold text or a link.</summary>
public abstract record FormInlineContainer : FormInline {

	/// <summary>The text it holds: strings and inline elements.</summary>
	[JsonProperty("content", ItemConverterType = typeof(FormContentJsonConverter))]
	public object[] Content { get; init; } = [];
}

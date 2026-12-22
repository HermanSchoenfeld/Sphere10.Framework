// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>An inline element that holds text, such as <see cref="Bold"/> or <see cref="Link"/>. They nest freely, as in HTML.</summary>
public abstract record InlineContainer : Inline {

	/// <summary>The text inside: strings and <see cref="Inline"/> elements, in order.</summary>
	[JsonProperty("content", ItemConverterType = typeof(VisualContentJsonConverter))]
	public object[] Content { get; init; } = [];
}

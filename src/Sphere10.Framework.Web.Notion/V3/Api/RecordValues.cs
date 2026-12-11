// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>The reply of a call that fetches records of one table by ID, in the order they were asked for.</summary>
/// <typeparam name="T">The type of record.</typeparam>
public class RecordValues<T> {

	/// <summary>The records, each null inside its box when the caller may not read it.</summary>
	[JsonProperty("results")]
	public RecordBox<T>[] Results { get; set; } = [];
}

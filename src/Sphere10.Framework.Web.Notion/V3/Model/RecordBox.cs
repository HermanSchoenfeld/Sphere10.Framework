// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>
/// A record as the private API returns it: the record itself with the access the caller has to it. Notion nests some records in two
/// boxes, which reading flattens, so <see cref="Value"/> is always the record or null when Notion withheld it.
/// </summary>
/// <typeparam name="T">The type of record, such as <see cref="Block"/> or <see cref="Collection"/>.</typeparam>
[JsonConverter(typeof(RecordBoxConverter))]
public class RecordBox<T> : IRecordBox {

	/// <summary>The access the caller has to the record: <c>editor</c>, <c>reader</c>, <c>read_and_write</c> or <c>none</c>.</summary>
	public string Role { get; set; }

	/// <summary>The record, or null when the caller may not read it.</summary>
	public T Value { get; set; }

	/// <inheritdoc />
	object IRecordBox.Value {
		get => Value;
		set => Value = (T)value;
	}

	/// <inheritdoc />
	Type IRecordBox.ValueType => typeof(T);
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.Notion.V3;

/// <summary>What <see cref="RecordBoxConverter"/> needs of a <see cref="RecordBox{T}"/> without knowing its record type.</summary>
internal interface IRecordBox {

	/// <summary>The access the caller has to the record.</summary>
	string Role { get; set; }

	/// <summary>The record.</summary>
	object Value { get; set; }

	/// <summary>The type of the record.</summary>
	Type ValueType { get; }
}

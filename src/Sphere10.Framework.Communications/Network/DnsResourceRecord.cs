// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>One answer, authority or additional record of a DNS message, with its time-to-live field as the message holds it and its value as text.</summary>
public sealed record DnsResourceRecord(string Section, string Name, ushort Type, ushort Class, uint RawTimeToLiveField, int DataBytes, string Value) {
	/// <summary>The record's time to live in seconds. Null for an OPT record (type 41), whose field holds other data.</summary>
	public uint? TimeToLiveSeconds => Type == 41 ? null : RawTimeToLiveField;
}

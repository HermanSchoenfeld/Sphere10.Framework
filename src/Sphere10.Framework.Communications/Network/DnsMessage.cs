// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>A decoded DNS message with its header fields, its questions and its resource records, as <c>Tools.Network.TryDecodeDnsMessage</c> returns it.</summary>
public sealed record DnsMessage(ushort TransactionId, bool IsResponse, ushort Flags, byte BaseResponseCode, bool Truncated,
	DnsQuestion[] Questions, DnsResourceRecord[] Records);

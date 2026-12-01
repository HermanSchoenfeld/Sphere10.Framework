// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>Which way a packet travelled at the place it was captured, as a PCAPNG packet block records it in its flags. Each value is
/// the format's own number for that direction.</summary>
public enum PcapngPacketDirection {
	/// <summary>The capture did not say, so no flags are written for the packet.</summary>
	Unknown = 0,

	/// <summary>The packet was received.</summary>
	Inbound = 1,

	/// <summary>The packet was sent.</summary>
	Outbound = 2
}

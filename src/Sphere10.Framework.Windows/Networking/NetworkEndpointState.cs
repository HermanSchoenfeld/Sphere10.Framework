// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Sphere10.Framework.Windows;

/// <summary>
/// The state of a <see cref="NetworkEndpointInfo"/>. The TCP states have the names of <see cref="System.Net.NetworkInformation.TcpState"/>, and
/// the members are in the order of the words tables show.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<NetworkEndpointState>))]
public enum NetworkEndpointState {

	/// <summary>No state, for a row that is not an endpoint.</summary>
	[Description("")]
#if NET9_0_OR_GREATER
	[JsonStringEnumMemberName("")]
#endif
	None,

	/// <summary>A UDP endpoint, or a TCP table entry without a state.</summary>
	Bound,

	/// <summary>The connection is closed.</summary>
	Closed,

	/// <summary>The remote side closed, and the local application has not yet.</summary>
	CloseWait,

	/// <summary>Both sides closed at the same time.</summary>
	Closing,

	/// <summary>The transmission control block is being deleted.</summary>
	DeleteTcb,

	/// <summary>The connection is open.</summary>
	Established,

	/// <summary>The local side closed and waits for the acknowledgement.</summary>
	FinWait1,

	/// <summary>The local close was acknowledged, and the remote side has not closed yet.</summary>
	FinWait2,

	/// <summary>The remote side closed first, and the local close waits for its acknowledgement.</summary>
	LastAck,

	/// <summary>The endpoint waits for connections.</summary>
	Listen,

	/// <summary>A connection request was received and answered.</summary>
	SynReceived,

	/// <summary>A connection request was sent.</summary>
	SynSent,

	/// <summary>The connection is closed and waits out late packets.</summary>
	TimeWait,

	/// <summary>Windows reported a state it does not name.</summary>
	Unknown
}

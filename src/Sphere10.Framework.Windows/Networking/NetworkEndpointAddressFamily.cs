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

/// <summary>The Internet address family of a <see cref="NetworkEndpointInfo"/>. Members read as the words tables show, and are in the order of those words.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<NetworkEndpointAddressFamily>))]
public enum NetworkEndpointAddressFamily {

	/// <summary>No address family, for a row that is not an endpoint.</summary>
	[Description("")]
#if NET9_0_OR_GREATER
	[JsonStringEnumMemberName("")]
#endif
	None,

	/// <summary>Internet protocol version 4.</summary>
	IPv4,

	/// <summary>Internet protocol version 6.</summary>
	IPv6
}

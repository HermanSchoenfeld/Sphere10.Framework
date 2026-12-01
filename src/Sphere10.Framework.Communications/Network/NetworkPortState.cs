// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>What one attempt to connect to a TCP port found.</summary>
public enum NetworkPortState {
	/// <summary>Something accepted the connection.</summary>
	Open,

	/// <summary>The host answered and refused the connection, because nothing listens on the port.</summary>
	Closed,

	/// <summary>Nothing answered in time. A firewall may be dropping the attempt, or the host may be unreachable.</summary>
	NoReply
}

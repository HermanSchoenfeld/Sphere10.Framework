// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>What <see cref="KademliaRoutingTable.Add"/> did with a contact.</summary>
public enum KademliaContactAdmission {
	/// <summary>The contact joined a bucket.</summary>
	Added,

	/// <summary>The contact was known and is now the most recently seen in its bucket.</summary>
	Updated,

	/// <summary>The contact's bucket is full and cannot split, so the contact waits among the bucket's replacements.</summary>
	Pending,

	/// <summary>
	/// The contact is not admitted until it answers a request of the node, because it only sent one. It is new, or it claims a known identifier whose
	/// last request failed from another endpoint.
	/// </summary>
	Unverified,

	/// <summary>The contact was refused, because it names the node itself or claims, from another endpoint, a known identifier that still answers.</summary>
	Refused
}

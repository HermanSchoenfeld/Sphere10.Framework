// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// Decides for a <see cref="KademliaNode"/> which pairs it stores for other nodes and which values its lookups accept, by rules that only the
/// application knows, such as a value that must hash to its key or carry a signature.
/// </summary>
/// <remarks>
/// <para>Kademlia itself accepts any value under any key, so without a validator one node can answer a key with a value of its own. A network whose
/// values can be checked against their keys gives every node the same validator, and a value that fails it is then neither stored nor returned.</para>
/// <para>The node calls a validator from several threads at once and outside its locks. A validator leaves the value it is given unchanged, as the
/// node goes on to store or return that array. One that throws refuses the value.</para>
/// </remarks>
public interface IKademliaValueValidator {
	/// <summary>
	/// Decides whether the node holds a pair that another node asks it to store. The request has proven its endpoint, and its value is within
	/// <see cref="KademliaSettings.MaxValueLength"/>. The limits of the storage are checked afterwards.
	/// </summary>
	/// <param name="sender">The node that sent the STORE, at the endpoint it came from.</param>
	/// <param name="key">The key to store under.</param>
	/// <param name="value">The value to store.</param>
	/// <param name="isCached">Whether a lookup sent the pair to be cached, rather than a node that publishes or replicates it.</param>
	/// <returns>Success to store the pair, or an error that says why not, which the node logs and answers by declining the STORE.</returns>
	Result ValidateStore(KademliaContact sender, KademliaID key, byte[] value, bool isCached);

	/// <summary>
	/// Decides whether a value lookup accepts a value that another node returned for a key. A value that is refused counts as a failed request of
	/// the node that returned it, and the lookup goes on to the other nodes.
	/// </summary>
	/// <param name="source">The node that returned the value.</param>
	/// <param name="key">The key that was looked up.</param>
	/// <param name="value">The value that was returned, which is within <see cref="KademliaSettings.MaxValueLength"/>.</param>
	/// <returns>Success to take the value as the lookup's result, or an error that says why not, which the node logs.</returns>
	Result ValidateFoundValue(KademliaContact source, KademliaID key, byte[] value);
}

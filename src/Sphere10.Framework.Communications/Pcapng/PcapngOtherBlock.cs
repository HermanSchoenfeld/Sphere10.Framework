// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// A block of a type <see cref="PcapngBlockSerializer"/> does not take apart, such as name resolution or interface statistics. Its body
/// is kept as the file holds it, so that the block is written back unchanged.
/// </summary>
/// <param name="Type">The number the block begins with.</param>
/// <param name="Body">The bytes between the block's two lengths, a multiple of four of them.</param>
public sealed record PcapngOtherBlock(PcapngBlockType Type, byte[] Body)
	: PcapngBlock(Type);

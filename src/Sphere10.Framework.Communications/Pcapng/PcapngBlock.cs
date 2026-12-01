// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// One block of a PCAPNG file, which is a sequence of blocks. The records that derive from it hold the fields of each kind of block as the
/// file records them, and <see cref="PcapngBlockSerializer"/> writes and reads them.
/// </summary>
/// <param name="Type">What the block is, as the number it begins with.</param>
public abstract record PcapngBlock(PcapngBlockType Type);

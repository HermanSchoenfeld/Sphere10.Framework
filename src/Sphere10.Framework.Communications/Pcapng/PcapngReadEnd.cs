// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>Why a <see cref="PcapngReader"/> stopped handing back packets.</summary>
public enum PcapngReadEnd {
	/// <summary>The reader has not reached an end, because packets are still being read or the caller stopped asking for them.</summary>
	NotEnded,

	/// <summary>The stream ended after a whole block.</summary>
	EndOfStream,

	/// <summary>The next block would take the reader beyond the bytes it may read.</summary>
	ByteLimit,

	/// <summary>The stream ended in the middle of a block, as a file does that was cut short while it was written.</summary>
	CutShort
}

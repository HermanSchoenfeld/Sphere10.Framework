using System;

namespace Sphere10.Framework.Tests.ObjectSpaces;

[Flags]
public enum TestTraits {
	MemoryMapped = 1 << 0,
	FileMapped = 1 << 1,
	Merklized = 1 << 2,
	PersistentIgnorant = 1 << 3,

	/// <summary>A file space encrypted with <see cref="TestsHelper.EncryptionKey"/>.</summary>
	Encrypted = 1 << 4
}


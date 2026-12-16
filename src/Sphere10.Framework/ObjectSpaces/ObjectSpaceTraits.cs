using System;
using System.Runtime.Serialization;

namespace Sphere10.Framework;

/// <summary>
/// Flags describing optional behaviors for an object space.
/// </summary>
[Flags]
public enum ObjectSpaceTraits {
	/// <summary>No optional ObjectSpace behavior flags are enabled.</summary>
	[EnumMember(Value = "none")]
	None = 0,

	/// <summary>
	/// Enables merkle-tree indexing for integrity verification.
	/// </summary>
	[EnumMember(Value = "merkleized")]
	Merkleized = 1 << 0,

	/// <summary>
	/// Automatically persists tracked changes without manual save calls.
	/// </summary>
	[EnumMember(Value = "autosave")]
	AutoSave = 1 << 1,

	/// <summary>
	/// Enables reference-counting garbage collection for non-root dimension objects.
	/// Objects in non-root dimensions with zero incoming references are automatically collected.
	/// </summary>
	[EnumMember(Value = "garbagecollect")]
	GarbageCollect = 1 << 2,

	/// <summary>
	/// Stores the ObjectSpace configuration and factory, and metadata for each dimension's ObjectStream.
	/// </summary>
	[EnumMember(Value = "metadata")]
	MetaData = 1 << 3,

	/// <summary>
	/// Uses big-endian metadata and storage payloads. Otherwise little-endian encoding is used.
	/// </summary>
	[EnumMember(Value = "bigendian")]
	BigEndian = 1 << 4,

	/// <summary>
	/// Makes a flush find the objects to save by comparison, which is persistence ignorance without a dirty flag. Every tracked
	/// object is hashed as it would be stored and saved when the hash differs from the one taken when it was loaded or last saved,
	/// so a change inside a list, an array or a nested object is found as an assignment is. A set dirty flag still saves an object
	/// without a comparison. A save then also accepts a dimension object it reaches and does not know as a new object.
	/// Requires <see cref="AutoSave"/>. It changes behavior only and is not stored, so a space can be opened with or without it.
	/// </summary>
	[EnumMember(Value = "compareatflush")]
	CompareAtFlush = 1 << 5,

	/// <summary>
	/// Makes a commit let go of every object the space tracks, so that no instance outlives the transaction that used it.
	/// An object is read again from storage the next time it is asked for. An instance from before the commit is no longer
	/// known to the space. It changes behavior only and is not stored, so a space can be opened with or without it.
	/// </summary>
	[EnumMember(Value = "releaseoncommit")]
	ReleaseOnCommit = 1 << 6,

}


// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;

namespace Sphere10.Framework;

/// <summary>
/// A BSOB collection, which keeps many small binary objects under binary keys in one file and only the hash of each key with the index of its latest record in
/// memory. It looks up the index of each key's latest record, commits and rolls back its changes under its access scope, and purges the records that no key needs.
/// </summary>
/// <remarks>
/// <see cref="BSOBDictionary"/>, <see cref="BSOBDictionary{TTrait}"/> and <see cref="BSOBHashSet"/> implement it, whose keys are a set's items. Each implements the
/// <see cref="ILookup{TKey, TElement}"/> of record indexes explicitly, so LINQ over the collection names its item type.
/// </remarks>
public interface IBSOBCollection : ILookup<byte[], long>, ITransactionalObject, ICriticalObject, ILoadable, IDisposable {

	/// <summary>Removes every record, so the file holds none once committed.</summary>
	void Clear();

	/// <summary>Commits the collection, then replaces its file with one holding only the latest record of each key, which drops replaced and removed records.</summary>
	void Purge();
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Application;

/// <summary>A definition store that keeps its definitions in memory, for tests and for a host that declares its forms in code.</summary>
/// <remarks>It is not synchronized. A host that shares one across threads wraps it in a <c>SynchronizedRepository</c>.</remarks>
public class MemoryFormDefinitionStore : DictionaryRepositoryAdapter<FormDefinition, string>, IFormDefinitionStore {
	private readonly Dictionary<string, FormDefinition> _definitions;

	/// <summary>Creates an empty store.</summary>
	public MemoryFormDefinitionStore()
		: this(new Dictionary<string, FormDefinition>()) {
	}

	/// <summary>Creates the store over the dictionary it keeps, which it needs for listing.</summary>
	/// <param name="definitions">The dictionary the definitions are kept in.</param>
	private MemoryFormDefinitionStore(Dictionary<string, FormDefinition> definitions)
		: base(definitions, definition => definition.Name)
		=> _definitions = definitions;

	/// <inheritdoc />
	public IDataSource<FormDefinition> GetDefinitions() => new ListDataSource<FormDefinition>(_definitions.Values.ToArray());
}

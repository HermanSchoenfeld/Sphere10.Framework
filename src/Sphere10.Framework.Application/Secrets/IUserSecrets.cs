// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;

namespace Sphere10.Framework.Application;

/// <summary>
/// Named secrets of the current user, such as API keys and tokens, kept in an encrypted file rather than in settings records or
/// configuration that may be copied, backed up or committed.
/// </summary>
/// <remarks>
/// Every member reads or writes the file at once, so processes of the same user share the secrets. Names are compared ordinally and
/// are case-sensitive.
/// </remarks>
public interface IUserSecrets {

	/// <summary>The names of the stored secrets, in no particular order.</summary>
	IReadOnlyCollection<string> Names { get; }

	/// <summary>Reads the secret called <paramref name="name"/>, and returns false when there is none.</summary>
	bool TryGet(string name, out string value);

	/// <summary>Reads the secret called <paramref name="name"/>.</summary>
	/// <exception cref="KeyNotFoundException">No secret has that name.</exception>
	string Get(string name);

	/// <summary>Stores <paramref name="value"/> as the secret called <paramref name="name"/>, replacing any it had.</summary>
	void Set(string name, string value);

	/// <summary>Removes the secret called <paramref name="name"/>, and returns false when there was none.</summary>
	bool Remove(string name);

	/// <summary>Whether a secret called <paramref name="name"/> is stored.</summary>
	bool Contains(string name);
}

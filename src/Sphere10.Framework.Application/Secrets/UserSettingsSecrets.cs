// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;

namespace Sphere10.Framework.Application;

/// <summary>
/// The default user secrets: <see cref="UserSecretsBase.FileName"/> in the user settings folder, <c>{UserDataDir}/{ProductName}</c>
/// unless the host registered another directory, with its key in a <see cref="UserSecretsKey"/> record of that folder.
/// </summary>
/// <remarks>
/// The user settings provider must keep its records in a directory, as <see cref="DirectoryFileSettingsProvider"/> does, behind any
/// decorators. A provider that keeps them elsewhere, such as a Blazor circuit's browser storage, is refused when the secrets are created.
/// </remarks>
public class UserSettingsSecrets : UserSecretsBase {
	private readonly DirectoryFileSettingsProvider _settings;

	/// <summary>Keeps the secrets beside the records of the current <see cref="UserSettings.Provider"/>.</summary>
	/// <exception cref="NotSupportedException">The user settings provider does not keep its records in a directory.</exception>
	public UserSettingsSecrets()
		: this(UserSettings.Provider) {
	}

	/// <summary>Keeps the secrets beside the records of <paramref name="userSettings"/>.</summary>
	/// <exception cref="NotSupportedException"><paramref name="userSettings"/> does not keep its records in a directory.</exception>
	public UserSettingsSecrets(ISettingsProvider userSettings) => _settings = GetDirectoryProvider(userSettings);

	/// <summary>
	/// The directory provider beneath <paramref name="provider"/> and its decorators, which reads its records from the folder each time.
	/// </summary>
	/// <exception cref="NotSupportedException">No directory provider is beneath <paramref name="provider"/>.</exception>
	public static DirectoryFileSettingsProvider GetDirectoryProvider(ISettingsProvider provider) {
		// Decorators such as the cache are looked through, because the key must be read from the folder, not from a cached record
		Guard.ArgumentNotNull(provider, nameof(provider));
		while (provider is SettingsProviderDecorator decorator)
			provider = decorator.Inner;
		return provider as DirectoryFileSettingsProvider
			?? throw new NotSupportedException($"User secrets need a settings provider that keeps its records in a folder, not {provider.GetType().ToStringCS()}.");
	}

	/// <inheritdoc />
	protected override string ResolveFilePath() => Path.GetFullPath(Path.Combine(_settings.BaseDirectory, FileName));

	/// <inheritdoc />
	protected override StreamEncryptionKey LoadOrCreateKey(string filePath, bool create) => UserSecretsKey.LoadOrCreate(_settings, create);
}

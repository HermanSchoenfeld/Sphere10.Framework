// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// The container secrets, the registration that chooses between them and the settings folder's, and the encrypted key record. These
/// tests change environment variables and the application secret, which the whole process shares, so they run alone.
/// </summary>
[TestFixture, NonParallelizable]
public class ContainerUserSecretsTests {
	// A mount table of a container with a volume at /var/lib/localnotion and one whose name holds a space
	private static readonly string[] MountTable = [
		"605 520 0:46 / / rw,relatime master:303 - overlay overlay rw,lowerdir=/var/lib/docker/overlay2/l/A",
		"606 605 0:49 / /proc rw,nosuid,nodev,noexec,relatime - proc proc rw",
		"612 605 8:1 /var/lib/docker/volumes/local-notion-state/_data /var/lib/localnotion rw,relatime - ext4 /dev/sda1 rw",
		"613 605 8:1 /var/lib/docker/containers/B/hostname /etc/hostname rw,relatime - ext4 /dev/sda1 rw",
		"614 605 8:1 /home/user/My\\040Data /mnt/my\\040data rw,relatime - ext4 /dev/sda1 rw"
	];

	/// <summary>A folder is on a mount when a mount point below the root is the folder or one of its parents.</summary>
	[TestCase("/var/lib/localnotion", true)]
	[TestCase("/var/lib/localnotion/", true)]
	[TestCase("/var/lib/localnotion/sites/a", true)]
	[TestCase("/var/lib/localnotion2", false)]
	[TestCase("/var/lib", false)]
	[TestCase("/root/.local/share/LocalNotion", false)]
	[TestCase("/mnt/my data/secrets", true)]
	[TestCase("/mnt/my", false)]
	public void AFolderIsOnAMountBelowTheRoot(string folder, bool expected)
		=> Assert.That(ContainerUserSecrets.IsOnMount(folder, MountTable), Is.EqualTo(expected));

	/// <summary>The file that the variable names is the one used, and its key record is kept beside it.</summary>
	[Test]
	public void TheVariableNamesTheFile() {
		// The variable names a file in a folder of its own
		using var folder = new UserSecretsTests.TestFolder();
		var path = Path.Combine(folder.Path, "volume", "secrets.dat");
		using var variable = SetVariable(ContainerUserSecrets.FileVariable, path);
		using var secret = SetApplicationSecret("ContainerUserSecretsTests");

		// The secret is stored there, with the key record beside it
		var secrets = new ContainerUserSecrets();
		secrets.Set("name", "value");
		Assert.That(secrets.FilePath, Is.EqualTo(Path.GetFullPath(path)));
		Assert.That(File.Exists(path), Is.True);
		Assert.That(File.Exists(Path.Combine(folder.Path, "volume", $"{nameof(UserSecretsKey)}.setting")), Is.True);
		Assert.That(new ContainerUserSecrets().Get("name"), Is.EqualTo("value"));
	}

	/// <summary>Without the variable the file is kept in the user settings folder.</summary>
	[Test]
	public void WithoutTheVariableTheSettingsFolderIsUsed() {
		using var folder = new UserSecretsTests.TestFolder();
		using var variable = SetVariable(ContainerUserSecrets.FileVariable, null);
		using var provider = UserSettings.UseProvider(new UserSecretsTests.PlainProvider(folder.Path));
		Assert.That(new ContainerUserSecrets().FilePath, Is.EqualTo(Path.Combine(Path.GetFullPath(folder.Path), UserSecretsBase.FileName)));
	}

	/// <summary>The key record holds the key encrypted with the application secret, and without that secret no key is created.</summary>
	[Test]
	public void TheKeyRecordIsEncryptedWithTheApplicationSecret() {
		// A key is created with an application secret
		using var folder = new UserSecretsTests.TestFolder();
		var settings = new DirectoryFileSettingsProvider(folder.Path);
		StreamEncryptionKey key;
		using (SetApplicationSecret("ContainerUserSecretsTests"))
			key = UserSecretsKey.LoadOrCreate(settings);

		// The same secret reads back a key that opens what the first encrypted, and the record's text does not show it
		using (SetApplicationSecret("ContainerUserSecretsTests")) {
			var reread = UserSecretsKey.LoadOrCreate(settings);
			var storage = new MemoryStream();
			using (var written = new EncryptedStorageStream(storage, key, leaveOpen: true))
				written.Write([1, 2, 3]);
			storage.Position = 0;
			var bytes = new byte[3];
			using (var read = new EncryptedStorageStream(storage, reread))
				read.ReadExactly(bytes);
			Assert.That(bytes, Is.EqualTo(new byte[] { 1, 2, 3 }));
			var storedKey = ((ISettingsProvider)settings).Get<UserSecretsKey>().Key;
			Assert.That(storedKey, Is.Not.Empty);
			Assert.That(File.ReadAllText(settings.DetermineFilepath(typeof(UserSecretsKey))), Does.Not.Contain(storedKey));
		}

		// Without an application secret an encrypting provider creates no key
		using var noSecret = SetApplicationSecret(null);
		Assert.That(() => UserSecretsKey.LoadOrCreate(new DirectoryFileSettingsProvider(Path.Combine(folder.Path, "other"))), Throws.InvalidOperationException);
	}

	/// <summary>The Application module registers the container secrets in a container, the settings folder's elsewhere, and leaves a host's own.</summary>
	[TestCase("true", typeof(ContainerUserSecrets))]
	[TestCase(null, typeof(UserSettingsSecrets))]
	public void TheModuleRegistersTheSecretsForWhereItRuns(string container, Type expected) {
		// The module registers its services with the container variable set or not
		using var folder = new UserSecretsTests.TestFolder();
		using var variable = SetVariable(ContainerUserSecrets.ContainerVariable, container);
		using var provider = UserSettings.UseProvider(new UserSecretsTests.PlainProvider(folder.Path));
		var services = new ServiceCollection();
		new ModuleConfiguration().RegisterComponents(services);
		using (var built = services.BuildServiceProvider())
			Assert.That(built.GetRequiredService<IUserSecrets>(), Is.TypeOf(expected));

		// A host's own registration stays the only one
		var hosted = new ServiceCollection();
		var own = new UserSettingsSecrets(new UserSecretsTests.PlainProvider(folder.Path));
		hosted.AddSingleton<IUserSecrets>(own);
		new ModuleConfiguration().RegisterComponents(hosted);
		Assert.That(hosted.Count(descriptor => descriptor.ServiceType == typeof(IUserSecrets)), Is.EqualTo(1));
	}

	// Sets an environment variable until the scope is disposed, which restores its previous value
	private static ActionScope SetVariable(string name, string value) {
		var previous = Environment.GetEnvironmentVariable(name);
		Environment.SetEnvironmentVariable(name, value);
		return Tools.Scope.ExecuteOnDispose(() => Environment.SetEnvironmentVariable(name, previous));
	}

	// Sets the application secret until the scope is disposed, which restores the previous one
	private static ActionScope SetApplicationSecret(string secret) {
		var previous = EncryptedStringAttribute.ApplicationSharedSecret;
		EncryptedStringAttribute.ApplicationSharedSecret = secret;
		return Tools.Scope.ExecuteOnDispose(() => EncryptedStringAttribute.ApplicationSharedSecret = previous);
	}
}

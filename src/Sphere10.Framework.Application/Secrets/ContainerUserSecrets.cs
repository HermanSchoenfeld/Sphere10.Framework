// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Sphere10.Framework.Application;

/// <summary>
/// User secrets inside a container: the file that <see cref="FileVariable"/> names, normally on a volume, with its
/// <see cref="UserSecretsKey"/> record beside it on the same volume.
/// </summary>
/// <remarks>
/// Without the variable the file is kept in the user settings folder, as <see cref="UserSettingsSecrets"/> keeps it. Either way a
/// warning is logged when the kernel's mount table shows no mount holding the folder, because the container's own layer, and the
/// secrets with it, are lost when the container is recreated. The Application module registers this class when
/// <see cref="ContainerVariable"/> is <c>true</c>, as .NET container images set it, unless the host registered its own
/// <see cref="IUserSecrets"/>.
/// </remarks>
public class ContainerUserSecrets : UserSecretsBase {
	/// <summary>The environment variable that names the secrets file.</summary>
	public const string FileVariable = "SPHERE10_USER_SECRETS_FILE";

	/// <summary>The environment variable that .NET container images set to <c>true</c>.</summary>
	public const string ContainerVariable = "DOTNET_RUNNING_IN_CONTAINER";

	// The kernel's table of the mounts this process sees
	private const string MountTablePath = "/proc/self/mountinfo";

	private readonly ILogger _logger;

	/// <summary>Logs the warning about a folder outside every mount to <paramref name="logger"/>, or to <see cref="SystemLog"/> without one.</summary>
	public ContainerUserSecrets(ILogger logger = null) => _logger = logger ?? SystemLog.Logger;

	/// <summary>Whether this process runs in a container, as <see cref="ContainerVariable"/> says.</summary>
	public static bool IsRunningInContainer => string.Equals(Environment.GetEnvironmentVariable(ContainerVariable), "true", StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Whether a mount other than the root file system holds <paramref name="folder"/>, according to the lines of a
	/// <c>/proc/self/mountinfo</c> table, whose fifth field is the mount point with octal escapes.
	/// </summary>
	public static bool IsOnMount(string folder, IEnumerable<string> mountTable) {
		// The root is the container's own layer, so only a deeper mount point that is the folder or one of its parents counts
		Guard.ArgumentNotNullOrEmpty(folder, nameof(folder));
		Guard.ArgumentNotNull(mountTable, nameof(mountTable));
		var path = folder.TrimEnd('/');
		foreach (var line in mountTable) {
			var fields = line.Split(' ');
			if (fields.Length < 5)
				continue;
			var mountPoint = Regex.Replace(fields[4], @"\\([0-7]{3})", escape => ((char)Convert.ToInt32(escape.Groups[1].Value, 8)).ToString()).TrimEnd('/');
			if (mountPoint.Length > 0 && (path == mountPoint || path.StartsWith(mountPoint + "/", StringComparison.Ordinal)))
				return true;
		}
		return false;
	}

	/// <inheritdoc />
	protected override string ResolveFilePath() {
		// The variable names the file on the container's volume, and without it the settings folder serves, as outside a container
		var configured = Environment.GetEnvironmentVariable(FileVariable);
		var path = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
			? Path.Combine(UserSettingsSecrets.GetDirectoryProvider(UserSettings.Provider).BaseDirectory, FileName)
			: configured);

		// The warning needs the mount table, so where there is none nothing is known and nothing is said
		var folder = Path.GetDirectoryName(path) ?? path;
		if (File.Exists(MountTablePath) && !IsOnMount(folder, File.ReadLines(MountTablePath)))
			_logger.Warning(
				$"User secrets are kept in {path}, which no mounted volume holds, so they are lost when the container is recreated. Mount a volume at " +
				$"{folder}, or set {FileVariable} to a file on one."
			);
		return path;
	}

	/// <inheritdoc />
	protected override StreamEncryptionKey LoadOrCreateKey(string filePath, bool create)
		=> UserSecretsKey.LoadOrCreate(new DirectoryFileSettingsProvider(Path.GetDirectoryName(filePath) ?? filePath), create);
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;
using System.IO;
namespace Sphere10.Framework.Tests;

[TestFixture]
public class FileSystemTests {

	[Test]
	public void AvailableFile_1() {
		var path = Path.GetTempPath();
		var file = Guid.NewGuid().ToStrictAlphaString();
		var ext = ".ext";
		var expectedPath = Path.Combine(path, file + ext);
		Assert.That(Tools.FileSystem.DetermineAvailableFileName(path, file + ext), Is.EqualTo(expectedPath));
	}

	[Test]
	public void AvailableFile_2() {
		var path = Path.GetTempPath();
		var file = Guid.NewGuid().ToStrictAlphaString();
		var ext = ".ext";
		var desiredPath = Path.Combine(path, file + ext);
		try {
			Tools.FileSystem.CreateBlankFile(desiredPath);
			Assert.That(Tools.FileSystem.DetermineAvailableFileName(path, file + ext), Is.EqualTo(Path.Combine(path, file + " 2" + ext)));
		} finally {
			File.Delete(Path.Combine(path, file + ext));
		}
	}

	[Test]
	public void AvailableFile_3() {
		var path = Path.GetTempPath();
		var file = Guid.NewGuid().ToStrictAlphaString();
		var ext = ".ext";
		try {
			Tools.FileSystem.CreateBlankFile(Path.Combine(path, file + ext));
			Tools.FileSystem.CreateBlankFile(Path.Combine(path, file + " 2" + ext));
			Assert.That(Tools.FileSystem.DetermineAvailableFileName(path, file + ext), Is.EqualTo(Path.Combine(path, file + " 3" + ext)));
		} finally {
			File.Delete(Path.Combine(path, file + ext));
			File.Delete(Path.Combine(path, file + " 2" + ext));
		}
	}

	[Test]
	public void MoveFile_MovesAFileAndReplacesAnExistingOneOnlyWhenAsked() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var source = Path.Combine(folder, "source.bin");
		var destination = Path.Combine(folder, "destination.bin");
		File.WriteAllText(source, "new");
		Tools.FileSystem.MoveFile(source, destination);
		Assert.That(File.Exists(source), Is.False);
		Assert.That(File.ReadAllText(destination), Is.EqualTo("new"));

		// A file already there is kept unless the caller asks for it to be replaced
		File.WriteAllText(source, "newer");
		Assert.That(() => Tools.FileSystem.MoveFile(source, destination), Throws.InstanceOf<IOException>());
		Assert.That(File.ReadAllText(destination), Is.EqualTo("new"));
		Assert.That(File.Exists(source), Is.True);
		Tools.FileSystem.MoveFile(source, destination, true);
		Assert.That(File.Exists(source), Is.False);
		Assert.That(File.ReadAllText(destination), Is.EqualTo("newer"));
	}

	[Test]
	public void MoveFile_CreatesTheDestinationFolderOnlyWhenAsked() {
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		var source = Path.Combine(folder, "source.bin");
		var destination = Path.Combine(folder, "missing", "destination.bin");
		File.WriteAllText(source, "content");
		Assert.That(() => Tools.FileSystem.MoveFile(source, destination), Throws.InstanceOf<DirectoryNotFoundException>());
		Tools.FileSystem.MoveFile(source, destination, createDirectories: true);
		Assert.That(File.ReadAllText(destination), Is.EqualTo("content"));
	}

}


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
using System.Text;

namespace Sphere10.Framework.Tests;

/// <summary>Temporary files, keys and values for the BSOB fixtures.</summary>
internal static class BSOBTestData {

	/// <summary>The path of the purge file beside a dictionary's file.</summary>
	public static string PurgeFilePath(Sphere10FrameworkFileDescriptor fileDescriptor) => fileDescriptor.Path + Sphere10FrameworkDefaults.BSOBPurgeFileExtension;

	/// <summary>The path of the header of the file transaction that overwrites a dictionary's file with its purge file's bytes.</summary>
	public static string PurgeTransactionFilePath(Sphere10FrameworkFileDescriptor fileDescriptor)
		=> PurgeFilePath(fileDescriptor) + Sphere10FrameworkDefaults.BSOBPurgeTransactionFileExtension;

	/// <summary>
	/// Names a file in an empty temporary folder, whose 64-byte file pages swap through 256 bytes of memory and wait in a subfolder until committed. The folder is
	/// deleted with the scope.
	/// </summary>
	public static IDisposable CreateTempFile(out Sphere10FrameworkFileDescriptor fileDescriptor) {
		// The purge file and its transaction's header are written beside the file, so the whole folder goes
		var directory = Tools.FileSystem.GetTempEmptyDirectory(true);
		fileDescriptor = FileDescriptorIn(directory);
		return Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(directory)));
	}

	/// <summary>Names the file that <see cref="CreateTempFile"/> names in <paramref name="directory"/>, creating its folder of uncommitted pages.</summary>
	public static Sphere10FrameworkFileDescriptor FileDescriptorIn(string directory) {
		// The uncommitted pages wait in a subfolder, which the descriptor names by its full path
		var pagesDirectory = Path.Combine(directory, "pages");
		Tools.FileSystem.CreateDirectory(pagesDirectory);
		return Sphere10FrameworkFileDescriptor.From(Path.Combine(directory, "store.bsob"), pagesDirectory, pageSize: 64, maxMemory: 256);
	}

	/// <summary>
	/// Leaves the uncommitted pages of <paramref name="bytes"/> appended to the file, as a crash would: the pages wait beside the file without a marker that a
	/// commit or rollback began.
	/// </summary>
	public static void LeaveUncommittedPages(Sphere10FrameworkFileDescriptor fileDescriptor, byte[] bytes) {
		// The pages are saved while they wait, since closing the file rolls them back
		var savedDirectory = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var savedFiles = Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(savedDirectory)));
		using (var file = new TransactionalStream(fileDescriptor)) {
			file.Seek(0, SeekOrigin.End);
			file.Write(bytes);
			file.Flush();
			Tools.FileSystem.CopyDirectory(fileDescriptor.PagesDirectoryPath, savedDirectory);
		}

		// The saved pages come back as the crash left them
		Tools.FileSystem.CopyDirectory(savedDirectory, fileDescriptor.PagesDirectoryPath);
	}

	/// <summary>A key whose bytes spell its number.</summary>
	public static byte[] Key(int number) => Encoding.UTF8.GetBytes($"key-{number}");

	/// <summary>A value of <paramref name="size"/> bytes that count up from <paramref name="seed"/>.</summary>
	public static byte[] Value(int seed, int size) => Enumerable.Range(seed, size).Select(i => (byte)i).ToArray();
}

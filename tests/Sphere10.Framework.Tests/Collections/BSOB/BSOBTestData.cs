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

	/// <summary>The path of the mark that a purge file is complete.</summary>
	public static string PurgeDoneFilePath(Sphere10FrameworkFileDescriptor fileDescriptor)
		=> PurgeFilePath(fileDescriptor) + Sphere10FrameworkDefaults.BSOBPurgeDoneFileExtension;

	/// <summary>
	/// Names a file in an empty temporary folder, whose 64-byte file pages swap through 256 bytes of memory and wait in a subfolder until committed. The folder is
	/// deleted with the scope.
	/// </summary>
	public static IDisposable CreateTempFile(out Sphere10FrameworkFileDescriptor fileDescriptor) {
		// The purge file and its mark are written beside the file, so the whole folder goes
		var directory = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDirectory = Path.Combine(directory, "pages");
		Tools.FileSystem.CreateDirectory(pagesDirectory);
		fileDescriptor = Sphere10FrameworkFileDescriptor.From(Path.Combine(directory, "store.bsob"), pagesDirectory, pageSize: 64, maxMemory: 256);
		return Tools.Scope.ExecuteOnDispose(() => Tools.Lambda.ActionIgnoringExceptions(() => Tools.FileSystem.DeleteDirectory(directory)));
	}

	/// <summary>A key whose bytes spell its number.</summary>
	public static byte[] Key(int number) => Encoding.UTF8.GetBytes($"key-{number}");

	/// <summary>A value of <paramref name="size"/> bytes that count up from <paramref name="seed"/>.</summary>
	public static byte[] Value(int seed, int size) => Enumerable.Range(seed, size).Select(i => (byte)i).ToArray();
}

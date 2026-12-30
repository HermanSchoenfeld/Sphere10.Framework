// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using System.IO;
namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class TransactionalFileMappedBufferTests {
	private const int RandomSeed = 123292;

	private static void AssertEmptyDir(string dir) {
		Assert.That(Directory.Exists(dir), Is.True);
		Assert.That(Directory.GetFiles(dir).Length, Is.EqualTo(0));
	}

	private static void AssertSingleFile(string dir, string filename) {
		Assert.That(Directory.Exists(dir), Is.True);
		var files = Directory.GetFiles(dir);
		Assert.That(files.Length, Is.EqualTo(1));
		Assert.That(Path.GetFileName(files[0]), Is.EqualTo(Path.GetFileName(filename)));
	}

	private static void AssertFileCount(string dir, int expectedCount) {
		Assert.That(Directory.Exists(dir), Is.True);
		var files = Directory.GetFiles(dir);
		Assert.That(files.Length, Is.EqualTo(expectedCount));
	}

	#region Single Page

	[Test]
	public void ExistingFile_EditSinglePage_InMemoryUpdateOnly([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// flip all the data in the page
				for (var i = 0; i < pageSize; i++)
					file[i] ^= file[i];
				file[0] ^= file[0]; // page 0 should be changed, but in memory only

				var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(baseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0);

				// Check pagefile for page 0 doesn't exist yet
				Assert.That(!File.Exists(pageFile), Is.True);
			}
		}
	}

	[Test]
	public void ExistingFile_EditSinglePage_UncommittedPageCreated([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// flip all the data in the page
				for (var i = 0; i < pageSize; i++)
					file[i] ^= file[i];
				file[0] ^= file[0]; // page 0 should be changed, but in memory only

				var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0);

				// Cause page 0 to be flushed
				file.Flush();

				// Check page file for page 0 does exist yet
				Assert.That(File.Exists(pageFile), Is.True);
			}
		}
	}

	[Test]
	public void ExistingFile_EditSinglePage_Rollback([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// flip all the data in the page
				for (var i = 0; i < pageSize; i++)
					file[i] ^= file[i];
				file[0] ^= file[0]; // page 0 should be changed, but in memory only

				var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(baseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0);

				// Check pagefile for page 0 doesn't exist yet
				Assert.That(!File.Exists(pageFile), Is.True);

				// Cause page 0 to be flushed
				file.Flush();

				// rollback transaction
				file.Rollback();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains original data, no changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData));
		}
	}

	[Test]
	public void ExistingFile_EditSinglePage_Commit([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// flip all the data in the page
				for (var i = 0; i < pageSize; i++)
					file[i] ^= file[i];
				file[0] ^= file[0]; // page 0 should be changed, but in memory only

				var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(baseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0);

				// Check pagefile for page 0 doesn't exist yet
				Assert.That(!File.Exists(pageFile), Is.True);

				// Cause page 0 to be flushed
				file.Flush();

				// Commit transaction
				file.Commit();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData.Select(b => b ^ b).ToArray()));
		}
	}

	[Test]
	public void ExistingFile_EditSinglePage_Resume_Commit([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			// Write a commit header and a deleted page
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(fileName);
			var commitFile = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.FileMarkerType.Committing);
			var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0);
			Tools.FileSystem.CreateBlankFile(commitFile, true);
			File.WriteAllBytes(pageFile, originalData.Select(b => (byte)(b ^ b)).ToArray());
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				file.Load(); // resumes commit
			}

			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData.Select(b => b ^ b).ToArray()));
		}
	}

	[Test]
	public void ExistingFile_EditSinglePage_Resume_Rollback([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			// Write a commit header and a deleted page
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(fileName);
			var rollbackFile = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.FileMarkerType.RollingBack);
			var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0);
			Tools.FileSystem.CreateBlankFile(rollbackFile, true);
			File.WriteAllBytes(pageFile, originalData.Select(b => (byte)(b ^ b)).ToArray());
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				file.Load();
			}

			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains original data, no changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData));
		}
	}

	/// <summary>Reads back the marker each file marker's name stands for, so a commit or rollback that a crash interrupted is found on loading.</summary>
	[Test]
	public void FileMarkerNamesParseBackToTheirMarker([Values] TransactionalFileMappedBuffer.FileMarkerType marker) {
		// A marker's name ends with the marker's postfix after the file's ID
		var pagesDir = Path.Combine(Path.GetTempPath(), Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileID = TransactionalFileMappedBuffer.ComputeFileID(Path.Combine(Path.GetTempPath(), "File.dat"));
		var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pagesDir, fileID, marker);

		// The name parses back to the same file and marker, with no page
		var parsed = TransactionalFileMappedBuffer.MarkerRepository.TryParseMarker(
			markerFile,
			out var parsedMarker,
			out var pageMarker,
			out var parsedFileID,
			out var pageNumber
		);
		Assert.That(parsed, Is.True);
		Assert.That(parsedMarker, Is.EqualTo(marker));
		Assert.That(parsedFileID, Is.EqualTo(fileID));
		Assert.That(pageMarker, Is.Null);
		Assert.That(pageNumber, Is.Null);
	}

	/// <summary>Finishes, on loading, a rollback that a crash interrupted, so the loaded file reads its committed bytes before it is closed.</summary>
	[Test]
	public void ExistingFile_EditSinglePage_Resume_Rollback_ReadsTheCommittedBytes([Values(1, 17, 7173)] int pageSize) {
		// The rollback marker and an uncommitted page of zeros wait beside the file
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");
		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(fileName);
			var rollbackFile = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.FileMarkerType.RollingBack);
			var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 0);
			Tools.FileSystem.CreateBlankFile(rollbackFile, true);
			File.WriteAllBytes(pageFile, new byte[pageSize]);

			// Loading finishes the rollback, so the original bytes read back and neither the marker nor the page is left
			using var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize));
			file.Load();
			Assert.That(file.ReadSpan(0, file.Count).ToArray(), Is.EqualTo(originalData));
			Assert.That(file.Dirty, Is.False);
			Assert.That(Directory.GetFiles(pagesDir), Is.Empty);
		}
	}

	/// <summary>
	/// Keeps a commit that failed part way through writing pages into the file when the file is closed, instead of rolling it back, which would leave some pages
	/// new and some old, so loading the file finishes the commit.
	/// </summary>
	[Test]
	public void FailedCommitIsFinishedOnLoad() {
		// The file holds four pages of ones, which the buffer replaces with twos through a page of memory, so the new pages wait in page files
		const int pageSize = 16;
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");
		File.WriteAllBytes(fileName, Tools.Array.Gen(4 * pageSize, (byte)1));
		var newData = Tools.Array.Gen(4 * pageSize, (byte)2);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();
				file.UpdateRange(0, newData);

				// Once the commit begins, the last page's file is held, so writing it into the file fails
				using var heldPage = HoldPageFileOnCommitting(file, pagesDir, 3);
				Assert.That(() => file.Commit(), Throws.InstanceOf<IOException>());
			}

			// Loading the file again finishes the commit, so the file holds every new page and nothing is left beside it
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();
			}
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(newData));
			AssertSingleFile(baseDir, fileName);
			Assert.That(Directory.Exists(pagesDir) ? Directory.GetFiles(pagesDir) : [], Is.Empty);
		}
	}

	/// <summary>
	/// Holds the uncommitted file of page <paramref name="pageNumber"/> from the moment <paramref name="file"/> begins a commit, after the buffer has written its
	/// pages to their files, so the commit fails when it reaches that page. Disposing the scope releases the page's file.
	/// </summary>
	internal static IDisposable HoldPageFileOnCommitting(TransactionalFileMappedBuffer file, string pagesDir, long pageNumber) {
		// The handler flushes first, so the page's file exists and the commit has nothing left to write to it
		FileStream heldPage = null;
		file.Committing += () => {
			file.Flush();
			var pageFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(
				pagesDir,
				file.FileID,
				TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage,
				pageNumber
			);
			heldPage ??= new FileStream(pageFile, FileMode.Open, FileAccess.Read, FileShare.None);
		};
		return Tools.Scope.ExecuteOnDispose(() => heldPage?.Dispose());
	}

	[Test]
	public void ExistingFile_DeleteSinglePage_MarkerCreated([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// delete data
				file.RemoveRange(0, file.Count);
				var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(file.PageMarkerRepo.BaseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, 0);
				Assert.That(File.Exists(markerFile), Is.True);
			}
		}
	}

	[Test]
	public void ExistingFile_DeleteSinglePage_MarkerNotCreated([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// Add a new page
				file.AddRange(RNG.NextBytes(Math.Max(pageSize, pageSize / 2)));

				// Delete last page (shouldn't leave marker since was only in memory)
				var lastPage = file.Pages.Last();
				file.RemoveRange(lastPage.StartIndex, lastPage.Count);

				var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(file.PageMarkerRepo.BaseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, lastPage.Number);
				Assert.That(File.Exists(markerFile), Is.False);
			}
		}
	}

	[Test]
	public void ExistingFile_DeleteSinglePage_Rollback([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// delete data
				file.RemoveRange(0, file.Count);
				var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(file.PageMarkerRepo.BaseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, 0);
				Assert.That(File.Exists(markerFile), Is.True);

				// rollback transaction
				file.Rollback();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains original data, no changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData));
		}
	}

	[Test]
	public void ExistingFile_DeleteSinglePage_Commit([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// delete data
				file.RemoveRange(0, file.Count);
				var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(file.PageMarkerRepo.BaseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, 0);
				Assert.That(File.Exists(markerFile), Is.True);
				// Commit transaction
				file.Commit();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(new byte[0]));
		}
	}

	[Test]
	public void ExistingFile_DeleteSinglePage_Resume_Commit([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			// Write a commit header and a deleted page
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(fileName);
			var commitFile = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.FileMarkerType.Committing);
			var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, 0);
			Tools.FileSystem.CreateBlankFile(commitFile, true);
			Tools.FileSystem.CreateBlankFile(markerFile, true);
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				file.Load(); // resumes commit
			}

			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(new byte[0]));
		}
	}

	[Test]
	public void ExistingFile_DeleteSinglePage_Resume_Rollback([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			// Write a commit header and a deleted page
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(fileName);
			var commitFile = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.FileMarkerType.RollingBack);
			var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, 0);
			Tools.FileSystem.CreateBlankFile(commitFile, true);
			Tools.FileSystem.CreateBlankFile(markerFile, true);
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				file.Load(); // resumes rollback
			}

			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains original data, no changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData));
		}
	}

	#endregion

	#region TwoPage

	[Test]
	public void ExistingFile_DeleteTwoPage_Commit([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize * 2);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// delete data
				file.RemoveRange(file.Pages[1].StartIndex, file.Pages[1].Count);
				var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, 1);
				Assert.That(File.Exists(markerFile), Is.True);
				// Commit transaction
				file.Commit();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData.Take(pageSize).ToArray()));
		}
	}

	[Test]
	public void ExistingFile_DeleteTwoPage_MarkerCreated([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize + pageSize * 2);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// Delete last page (shouldn't leave marker since was only in memory)
				var lastPages = file.Pages.Skip(file.Pages.Count() - 2).ToArray();
				file.RemoveRange(lastPages[0].StartIndex, lastPages[0].Count + lastPages[1].Count);

				var markerFile1 = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, lastPages[0].Number);
				var markerFile2 = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, lastPages[1].Number);
				Assert.That(File.Exists(markerFile1), Is.True);
				Assert.That(File.Exists(markerFile2), Is.True);
			}
		}
	}

	[Test]
	public void ExistingFile_DeleteTwoPage_MarkerNotCreated([Values(1, 17, 7173)] int pageSize) {
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// Add a new page
				file.AddRange(RNG.NextBytes(pageSize * 2));

				// Delete last page (shouldn't leave marker since was only in memory)
				var lastPages = file.Pages.Skip(file.Pages.Count() - 2).ToArray();
				file.RemoveRange(lastPages[0].StartIndex, lastPages[0].Count + lastPages[1].Count);

				var markerFile1 = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(baseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, lastPages[0].Number);
				var markerFile2 = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(baseDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, lastPages[1].Number);
				Assert.That(File.Exists(markerFile1), Is.False);
				Assert.That(File.Exists(markerFile2), Is.False);
			}
		}
	}

	#endregion

	#region Special tests

	[Test]
	public void Special_DeletePartialPage_Rollback() {
		const int pageSize = 100;
		const int lastPageRemainingData = 17;
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize * 2);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				file.RemoveRange(pageSize + lastPageRemainingData, pageSize - lastPageRemainingData);
				file.Flush();
				var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 1);
				Assert.That(File.Exists(markerFile), Is.True);
				Assert.That(Tools.FileSystem.GetFileSize(markerFile), Is.EqualTo(lastPageRemainingData));

				// Commit transaction
				file.Rollback();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData));
		}
	}

	[Test]
	public void Special_DeletePartialPage_Commit() {
		const int pageSize = 100;
		const int lastPageRemainingData = 11;
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize * 2);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				file.RemoveRange(pageSize + lastPageRemainingData, pageSize - lastPageRemainingData);
				file.Flush();
				var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, 1);
				Assert.That(File.Exists(markerFile), Is.True);
				Assert.That(Tools.FileSystem.GetFileSize(markerFile), Is.EqualTo(lastPageRemainingData));

				// Commit transaction
				file.Commit();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			var expected = originalData.Take(pageSize + lastPageRemainingData).ToArray();
			var actual = File.ReadAllBytes(fileName);
			Assert.That(actual, Is.EqualTo(expected));
		}
	}

	[Test]
	public void Special_HasDeletePageMarkers([Values(1, 10, 100)] int maxOpenPages) {
		const int pageSize = 10;
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize * 10);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, maxOpenPages * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				// Delete pages 3..10
				file.RemoveRange(file.Pages[2].StartIndex, file.Pages.Skip(2).Aggregate(0, (c, p) => c + (int)p.Count));
				file.Flush();

				// check deleted pages 3..10 exist
				for (var i = 2; i < 10; i++) {
					var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, i);
					Assert.That(File.Exists(markerFile), Is.True);
				}

				// Commit transaction
				file.Rollback();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			var expected = originalData;
			var actual = File.ReadAllBytes(fileName);
			Assert.That(actual, Is.EqualTo(expected));
		}
	}

	[Test]
	public void Special_NoDeletePageMarkers([Values(1, 10, 100)] int maxOpenPages) {
		const int pageSize = 10;
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize * 2); // create 2 pages of default data
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, maxOpenPages * pageSize), FileAccessMode.OpenOrCreate)) {
				Assert.That(file.RequiresLoad, Is.True);
				file.Load();

				// No pages should exist after load
				AssertSingleFile(baseDir, fileName);

				file.AddRange(RNG.NextBytes(pageSize * 10)); // add 10 pages
				file.Flush();

				// check deleted pages 3..10 exist
				for (var i = 2; i < 10; i++) {
					var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, file.FileID, TransactionalFileMappedBuffer.PageMarkerType.UncommittedPage, i);
					Assert.That(File.Exists(markerFile), Is.True);
				}

				// Delete pages 3..10
				file.RemoveRange(file.Pages[2].StartIndex, file.Pages.Skip(2).Aggregate(0, (c, p) => c + (int)p.Count));
				file.Flush();

				// No pages should exist
				AssertSingleFile(baseDir, fileName);

				// Commit transaction
				file.Rollback();
			}
			// Only original file should remain
			AssertSingleFile(baseDir, fileName);

			// Contains transformed data, with changes
			var expected = originalData;
			var actual = File.ReadAllBytes(fileName);
			Assert.That(actual, Is.EqualTo(expected));
		}
	}

	[Test]
	public void Special_NoDanglingUncommittedMarkersAfterUncommittedReload() {
		const int pageSize = 3;
		const int maxOpenPages = 2;
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize * 2); // create 2 pages of default data
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pageDir1 = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pageDir2 = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(baseDir, pageDir1, pageDir2))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageDir1, pageSize, maxOpenPages * pageSize))) {
				file.Load();
				AssertFileCount(pageDir1, 0);

				file.AddRange(RNG.NextBytes(pageSize * 10)); // add 10 pages
				file.Flush();

				Tools.FileSystem.CopyDirectory(pageDir1, pageDir2);
				AssertFileCount(pageDir1, 10); // duplicate markers 
			}

			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageDir2, pageSize, maxOpenPages * pageSize))) {
				file.Load();
				AssertFileCount(pageDir1, 0);
			}
		}
	}

	[Test]
	public void Special_NoDanglingDeleteMarkersAfterUncommittedReload() {
		const int pageSize = 3;
		const int maxOpenPages = 2;
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(pageSize * 10); // create 2 pages of default data
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pageDir1 = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pageDir2 = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");

		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(baseDir, pageDir1, pageDir2))) {
			var fileID = Guid.NewGuid();
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageDir1, pageSize, maxOpenPages * pageSize))) {
				file.Load();
				AssertFileCount(pageDir1, 0);

				file.RemoveRange(file.Count - pageSize * 2, pageSize * 2);
				file.Flush();
				AssertFileCount(pageDir1, 2);

				Tools.FileSystem.CopyDirectory(pageDir1, pageDir2);
				AssertFileCount(pageDir1, 2); // duplicate markers 
			}

			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageDir2, pageSize, maxOpenPages * pageSize))) {
				file.Load();
				AssertFileCount(pageDir1, 0);
			}
		}
	}


	[Test]
	public void DiposeBug() {
		var RNG = new Random(RandomSeed);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, 10, 100)) { FlushOnDispose = false };
			if (file.RequiresLoad)
				file.Load();
			file.Add(1);
			Assert.That(() => file.Dispose(), Throws.Nothing);
		}
	}

	#endregion

	#region Event Tests

	[Test]
	public void CommitEvents() {
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");
		var txnDir = Path.Combine(baseDir, ".txn");
		Tools.FileSystem.CreateDirectory(txnDir);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir)))
		using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, 100, 1 * 100))) {
			var committingCount = 0;
			var committedCount = 0;
			var rollingBackCount = 0;
			var rolledBackCount = 0;

			file.Committing += () => committingCount++;
			file.Committed += () => committedCount++;
			file.AddRange(new Random(31337).NextBytes(100));
			Assert.That(committingCount, Is.EqualTo(0));
			Assert.That(committedCount, Is.EqualTo(0));
			Assert.That(rollingBackCount, Is.EqualTo(0));
			Assert.That(rolledBackCount, Is.EqualTo(0));

			// Commit transaction
			file.Commit();
			Assert.That(committingCount, Is.EqualTo(1));
			Assert.That(committedCount, Is.EqualTo(1));
			Assert.That(rollingBackCount, Is.EqualTo(0));
			Assert.That(rolledBackCount, Is.EqualTo(0));

		}
		
	}

	[Test]
	public void RollbackEvents() {
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(baseDir, "File.dat");
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir)))
		using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, 100, 1 * 100))) {
			var committingCount = 0;
			var committedCount = 0;

			var rollingBackCount = 0;
			var rolledBackCount = 0;
			file.RollingBack += () => rollingBackCount++;
			file.RolledBack += () => rolledBackCount++;
			file.AddRange(new Random(31337).NextBytes(100));
			Assert.That(committingCount, Is.EqualTo(0));
			Assert.That(committedCount, Is.EqualTo(0));

			Assert.That(rollingBackCount, Is.EqualTo(0));
			Assert.That(rolledBackCount, Is.EqualTo(0));
			// Commit transaction
			file.Rollback();
			Assert.That(committingCount, Is.EqualTo(0));
			Assert.That(committedCount, Is.EqualTo(0));
			Assert.That(rollingBackCount, Is.EqualTo(1));
			Assert.That(rolledBackCount, Is.EqualTo(1));
		}
	}

	#endregion

	#region Integration Tests

	[Test]
	[Sequential]
	public void Integration_Commit(
		[Values(1, 10, 57, 173, 1111)] int maxCapacity,
		[Values(1, 1, 3, 31, 13)] int pageSize,
		[Values(1, 1, 7, 2, 10000)] int maxOpenPages) {
		var expected = new List<byte>();
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pageBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(fileBaseDir, "File.dat");
		var fileID = Guid.NewGuid();
		var startBytes = RNG.NextBytes(maxCapacity / 2);
		expected.AddRange(startBytes);
		File.WriteAllBytes(fileName, startBytes);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, pageBaseDir))) {
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageBaseDir, pageSize, maxOpenPages * pageSize))) {
				if (file.RequiresLoad)
					file.Load();

				for (var i = 0; i < 100; i++) {

					// add a random amount
					var remainingCapacity = maxCapacity - file.Count;
					var newItemsCount = RNG.Next(0, (int)remainingCapacity + 1);
					IEnumerable<byte> newItems = RNG.NextBytes(newItemsCount);
					file.AddRange(newItems);
					expected.AddRange(newItems);
					Assert.That(file, Is.EqualTo(expected));

					// update a random amount
					if (file.Count > 0) {
						var range = RNG.NextRange((int)file.Count);
						newItems = RNG.NextBytes(range.End - range.Start + 1);
						expected.UpdateRangeSequentially(range.Start, newItems);
						file.UpdateRange(range.Start, newItems);
						Assert.That(file, Is.EqualTo(expected));

						// shuffle a random amount
						range = RNG.NextRange((int)file.Count);
						newItems = file.ReadRange(range.Start, range.End - range.Start + 1);
						var expectedNewItems = expected.GetRange(range.Start, range.End - range.Start + 1);

						range = RNG.NextRange((int)file.Count, rangeLength: newItems.Count());
						expected.UpdateRangeSequentially(range.Start, expectedNewItems);
						file.UpdateRange(range.Start, newItems);

						Assert.That(file.Count, Is.EqualTo(expected.Count));
						Assert.That(file, Is.EqualTo(expected));

						// remove a random amount (FROM END OF LIST)
						range = new ValueRange<int>(RNG.Next(0, (int)file.Count), (int)file.Count - 1);
						file.RemoveRange(range.Start, range.End - range.Start + 1);
						expected.RemoveRange(range.Start, range.End - range.Start + 1);
						Assert.That(file, Is.EqualTo(expected));
					}
				}
				file.Commit();
			}
			var fileBytes = File.ReadAllBytes(fileName);
			Assert.That(fileBytes, Is.EqualTo(expected));
		}
	}


	[Test]
	[Sequential]
	public void Intergration_ResumeCommit(
		[Values(1, 10, 57, 173, 1111)] int maxCapacity,
		[Values(1, 1, 3, 31, 13)] int pageSize,
		[Values(1, 1, 7, 2, 10000)] int maxOpenPages) {
		var expected = new List<byte>();
		var RNG = new Random(1231);
		var fileBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pageBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var fileName = Path.Combine(fileBaseDir, "File.dat");
		var fileID = Guid.NewGuid();
		var startBytes = RNG.NextBytes(maxCapacity / 2);
		expected.AddRange(startBytes);
		File.WriteAllBytes(fileName, startBytes);

		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectories(fileBaseDir, pageBaseDir))) {
			// Do 10 transaction resumptions
			for (var j = 0; j < 10; j++) {
				string oldPageDir;
				// Do a bunch of operations on a transactional file and abort them, but copy the page files before abort
				using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageBaseDir, pageSize, maxOpenPages * pageSize))) {
					if (file.RequiresLoad)
						file.Load();

					// initial check
					Assert.That(file, Is.EqualTo(expected));
					for (var i = 0; i < 10; i++) {

						// add a random amount
						var remainingCapacity = maxCapacity - file.Count;
						var newItemsCount = RNG.Next(0, (int)remainingCapacity + 1);
						IEnumerable<byte> newItems = RNG.NextBytes(newItemsCount);
						file.AddRange(newItems);
						expected.AddRange(newItems);
						Assert.That(file, Is.EqualTo(expected));

						// update a random amount
						if (file.Count > 0) {
							var range = RNG.NextRange((int)file.Count);
							newItems = RNG.NextBytes(range.End - range.Start + 1);
							expected.UpdateRangeSequentially(range.Start, newItems);
							file.UpdateRange(range.Start, newItems);
							Assert.That(file, Is.EqualTo(expected));

							// shuffle a random amount
							range = RNG.NextRange((int)file.Count);
							newItems = file.ReadRange(range.Start, range.End - range.Start + 1);
							var expectedNewItems = expected.GetRange(range.Start, range.End - range.Start + 1);

							range = RNG.NextRange((int)file.Count, rangeLength: newItems.Count());
							expected.UpdateRangeSequentially(range.Start, expectedNewItems);
							file.UpdateRange(range.Start, newItems);

							Assert.That(file.Count, Is.EqualTo(expected.Count));
							Assert.That(file, Is.EqualTo(expected));

							// remove a random amount (FROM END OF LIST)
							range = new ValueRange<int>(RNG.Next(0, (int)file.Count), (int)file.Count - 1);
							file.RemoveRange(range.Start, range.End - range.Start + 1);
							expected.RemoveRange(range.Start, range.End - range.Start + 1);
							Assert.That(file, Is.EqualTo(expected));
						}
					}
					file.Flush(); // write all pages to disk

					// Write a commiting page marker (next iteration will commit transaction when loading file)
					var markerFile = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pageBaseDir, file.FileID, TransactionalFileMappedBuffer.FileMarkerType.Committing);
					Tools.FileSystem.CreateBlankFile(markerFile);

					// Simulate a power-outage (copy all page markers to a new directory and abort transaction, load next
					// iteration from new directory
					oldPageDir = pageBaseDir;
					pageBaseDir = Tools.FileSystem.GetTempEmptyDirectory(true); // next iteration will resume these pages
					Tools.FileSystem.CopyDirectory(oldPageDir, pageBaseDir);
					file.Rollback(); // delete page files
				}
				Tools.FileSystem.DeleteDirectory(oldPageDir);
			}

			// Do final commit
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageBaseDir, pageSize, maxOpenPages * pageSize))) {
				file.Load(); // should resume commit
			}
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(expected));
		}
	}

	#endregion

	#region Reload after removed pages

	/// <summary>
	/// A commit that removed the file's last pages, and that a process ended after it recorded the commit and before it resized the file, is finished by
	/// loading with every byte of the page that became the last one, which the transaction never changed.
	/// </summary>
	[Test]
	public void ExistingFile_RemoveLastPage_UnchangedPageBefore_Resume_Commit([Values(2, 17, 7173)] int pageSize) {
		// The file ends in a partial page, after two full ones
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(2 * pageSize + pageSize / 2);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var savedPagesDir = Path.Combine(baseDir, "saved");
		var fileName = Path.Combine(baseDir, "File.dat");
		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			// A transaction removes the partial page, which leaves the full page before it untouched, and saves
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				file.Load();
				file.RemoveRange(2 * pageSize, pageSize / 2);
				file.Flush();
				Assert.That(file.Count, Is.EqualTo(2 * pageSize));

				// The process ends here: what it saved beside the file is kept, because closing the file rolls the transaction back
				Tools.FileSystem.CopyDirectory(pagesDir, savedPagesDir);
			}
			Tools.FileSystem.CopyDirectory(savedPagesDir, pagesDir);
			Tools.FileSystem.DeleteDirectory(savedPagesDir);
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(fileName);
			Tools.FileSystem.CreateBlankFile(TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.FileMarkerType.Committing), true);

			// Loading finishes the commit
			using (var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize))) {
				file.Load();
				Assert.That(file.Count, Is.EqualTo(2 * pageSize));
			}
			AssertSingleFile(baseDir, fileName);
			Assert.That(File.ReadAllBytes(fileName), Is.EqualTo(originalData.Take(2 * pageSize).ToArray()));
		}
	}

	/// <summary>A file whose uncommitted transaction removed its last pages loads at the transaction's length, when the page that became the last one is unchanged.</summary>
	[Test]
	public void ExistingFile_RemoveLastPage_UnchangedPageBefore_Reload([Values(2, 17, 7173)] int pageSize) {
		// The marker of the removed partial page waits beside the file, as a process that ended before its commit leaves it
		var RNG = new Random(RandomSeed);
		var originalData = RNG.NextBytes(2 * pageSize + pageSize / 2);
		var baseDir = Tools.FileSystem.GetTempEmptyDirectory(true);
		var pagesDir = Path.Combine(baseDir, Sphere10FrameworkDefaults.TransactionalPageFolder);
		var fileName = Path.Combine(baseDir, "File.dat");
		Tools.FileSystem.AppendAllBytes(fileName, originalData);
		using (Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(baseDir))) {
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(fileName);
			Tools.FileSystem.CreateBlankFile(TransactionalFileMappedBuffer.MarkerRepository.GeneratePageMarkerFileName(pagesDir, fileID, TransactionalFileMappedBuffer.PageMarkerType.DeletedMarker, 2), true);

			// The two full pages read back whole
			using var file = new TransactionalFileMappedBuffer(TransactionalFileDescriptor.From(fileName, pageSize, 1 * pageSize));
			file.Load();
			Assert.That(file.Count, Is.EqualTo(2 * pageSize));
			Assert.That(file.ReadSpan(pageSize, pageSize).ToArray(), Is.EqualTo(originalData.Skip(pageSize).Take(pageSize).ToArray()));
		}
	}

	#endregion


}



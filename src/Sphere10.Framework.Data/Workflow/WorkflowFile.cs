// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>What the Object Space files of the orchestrator have in common, which are those of the instances and that of the schedule.</summary>
internal static class WorkflowFile {

	/// <summary>The page size of the files. A page is a buffer of this size, which stays below what the runtime treats as a large object.</summary>
	private const int PageSize = 65536;

	/// <summary>Gives the folder in which the file keeps the pages of an open transaction.</summary>
	public static string GetPagesFolder(string path)
		=> path + Sphere10FrameworkDefaults.TransactionalPageFolder;

	/// <summary>
	/// Prepares the Object Space of a file and drops what an interrupted process left uncommitted beside it. A file that is missing or empty gives an empty space.
	/// </summary>
	/// <param name="path">Where the file is.</param>
	/// <param name="clusterSize">The cluster size of the file, which suits the size of its objects and never changes for a stored file.</param>
	public static ObjectSpaceBuilder Prepare(string path, int clusterSize) {
		// The pages of an open transaction are kept in a folder of this file's own, because files that share one fail each other. A process
		// that ended in a unit of work can leave pages there that were never committed, and the file would take them up as changes in progress.
		// They are dropped while nobody else has the file open, unless the commit was already decided. The file then completes it.
		path = Path.GetFullPath(path);
		var pages = GetPagesFolder(path);
		if (Directory.Exists(pages)) {
			var fileID = TransactionalFileMappedBuffer.ComputeFileID(Tools.FileSystem.GetCaseCorrectFilePath(path));
			var marker = TransactionalFileMappedBuffer.MarkerRepository.GenerateFileMarkerFileName(pages, fileID, TransactionalFileMappedBuffer.FileMarkerType.Committing);
			using (File.Open(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
				if (!File.Exists(marker))
					Directory.Delete(pages, true);
		}
		return new ObjectSpaceBuilder()
			.UseFile(path)
			.KeepUncommittedPagesAt(Path.GetFileName(pages))
			.WithClusterSize(clusterSize)
			.WithPageSize(PageSize)
			.AutoLoad()
			.AutoSave();
	}
}

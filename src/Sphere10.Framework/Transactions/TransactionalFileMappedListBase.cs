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
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sphere10.Framework;

public abstract class TransactionalFileMappedListBase<TItem> : FilePagedListBase<TItem>, ITransactionalFile {
	public event EventHandlerEx Committing;
	public event EventHandlerEx Committed;
	public event EventHandlerEx RollingBack;
	public event EventHandlerEx RolledBack;

	internal readonly MarkerRepository PageMarkerRepo;

	protected TransactionalFileMappedListBase(TransactionalFileDescriptor fileDescriptor, FileAccessMode accessMode = FileAccessMode.Default)
		: base(fileDescriptor, accessMode.WithoutAutoLoad()) {
		Guard.ArgumentNotNullOrEmpty(FileDescriptor.PagesDirectoryPath, nameof(FileDescriptor.PagesDirectoryPath));

		var pagesPath = ResolvePagesDirectoryPath(FileDescriptor, out var ownsPagesPath);
		if (!ownsPagesPath && !Directory.Exists(pagesPath))
			throw new DirectoryNotFoundException($"Directory not found: {pagesPath}");
		FileID = ComputeFileID(FileDescriptor.CaseCorrectPath);
		PageMarkerRepo = new MarkerRepository(pagesPath, FileID, ownsPagesPath);
		// Empty files with uncommitted pages still require load (marked not by base constructor). 
		if (!RequiresLoad)
			RequiresLoad = File.Exists(FileDescriptor.Path);

		if (RequiresLoad && accessMode.HasFlag(FileAccessMode.AutoLoad)) {
			AccessMode |= FileAccessMode.AutoLoad;
			try {
				Load();
			} catch {
				// Loading resumes a commit or rollback that began, which can be refused again. Its markers stay for the next open, and the file is released
				Stream.Dispose();
				throw;
			}
		}
	}

	public Guid FileID { get; }

	/// <summary>
	/// Whether disposing rolls back what remains uncommitted, which it does unless a <see cref="FileTransaction"/> closes the file while committing it, so the
	/// transaction that resumes the commit finds the pages.
	/// </summary>
	internal bool RollbackOnDispose { get; set; } = true;

	public new TransactionalFileDescriptor FileDescriptor => (TransactionalFileDescriptor)base.FileDescriptor;

	public abstract TransactionalFileMappedBuffer AsBuffer { get; }

	// TODO: base.Dirty O(N) -> O(1)
	public override bool Dirty => base.Dirty || PageMarkerRepo.PageMarkers.Any() || PageMarkerRepo.FileMarkers.Any();

	/// <summary>Writes the uncommitted pages into the file and reloads it.</summary>
	/// <remarks>
	/// A save that is refused before the commit begins leaves the list as it was, so the commit can be called again. Once the commit has begun, the file may
	/// hold some of its pages, and a refusal (a page file that another program holds and cannot be read or deleted) leaves the list unloaded with its markers
	/// beside the file. Nothing is waited for or tried again. Calling <see cref="Commit"/> again, loading the list or opening the file again finishes the
	/// commit, and until then the list refuses other work and cannot be rolled back.
	/// </remarks>
	/// <exception cref="InvalidOperationException">A view of the list's bytes is open, or a rollback began and was refused. Nothing is committed.</exception>
	/// <exception cref="IOException">A page file was refused. See the remarks for the state that is left.</exception>
	/// <exception cref="AggregateException">Page or marker files could not be removed after the pages were written. The commit is finished as the remarks describe.</exception>
	public void Commit() {
		// A commit that was refused after it began is finished by loading, which resumes it from its marker
		if (RequiresLoad && PageMarkerRepo.Contains(FileMarkerType.Committing)) {
			CheckScopeInStatusIfExists(FileTransactionState.Committing);
			Load();
			return;
		}
		if (PageMarkerRepo.Contains(FileMarkerType.RollingBack))
			throw new InvalidOperationException("A rollback of this file began and was refused. Call Rollback again, or open the file again, to finish it.");
		CheckLoaded();
		CheckScopeInStatusIfExists(FileTransactionState.Committing);
		CheckNoOpenViews();
		NotifyCommitting();
		Flush(); // flushing after notification ensures any mutations by handlers are captured
		PageMarkerRepo.Add(FileMarkerType.Committing);
		try {
			// All page files are manually copied
			Stream.SetLength(Count);
			foreach (var pageMarkers in PageMarkerRepo.PageMarkers) {
				var pageNumber = pageMarkers.Key;
				foreach (var marker in pageMarkers) {
					if (marker == PageMarkerType.UncommittedPage) {
						var pageFile = PageMarkerRepo.GetMarkerFilename(pageNumber, PageMarkerType.UncommittedPage);
						using var pageFileStream = File.OpenRead(pageFile);
						if (pageFileStream.Length <= 0)
							continue;
						var page = InternalPages[pageMarkers.Key];
						Stream.Seek(page.StartIndex, SeekOrigin.Begin);
						Tools.Streams.RouteStream(pageFileStream, Stream, pageFileStream.Length, blockSizeInBytes: Sphere10FrameworkDefaults.TransactionalPageBufferOperationBlockSize);
					}
				}
			}
		} finally {
			// The pages are forgotten and not deleted, so nothing beside the file changes here. From this point only finishing the commit makes the file
			// whole, so the list stays unloaded until the markers are gone
			ForgetPages();
			RequiresLoad = true;
		}
		PageMarkerRepo.RemoveAllPageMarkers();
		PageMarkerRepo.RemoveAllFileMarkers();
		Load();
		NotifyCommitted();
	}

	public Task CommitAsync() => Task.Run(Commit);

	/// <summary>
	/// Saves every changed page, which leaves any move inside the list whole on disk, and removes the move's marker. A <see cref="FileTransaction"/> calls it
	/// before it records its commit, so a commit that a process ends partway finishes the list on resume instead of rolling it back.
	/// </summary>
	internal void SaveMoves() {
		CheckLoaded();
		Flush();
		PageMarkerRepo.Remove(FileMarkerType.Moving);
	}

	/// <summary>Discards the uncommitted pages and reloads the file.</summary>
	/// <remarks>
	/// The file itself is never written by a rollback. When a page file cannot be deleted because another program holds it, the rollback is refused: the
	/// list is left unloaded, and the marker of the rollback and the page files that remain stay beside the file. Nothing is waited for or tried again.
	/// Calling <see cref="Rollback"/> again, loading the list or opening the file again finishes the rollback, and until then the list refuses other work,
	/// so a page file that was left never becomes part of a later transaction.
	/// </remarks>
	/// <exception cref="InvalidOperationException">
	/// A view of the list's bytes is open, or a commit began and was refused, which may have written some of its pages and can only be finished. Nothing is
	/// rolled back.
	/// </exception>
	/// <exception cref="AggregateException">Page or marker files could not be removed. The rollback is finished as the remarks describe.</exception>
	public void Rollback() {
		if (PageMarkerRepo.Contains(FileMarkerType.Committing))
			throw new InvalidOperationException("A commit of this file began and may have written some of its pages, so it cannot be rolled back. Call Commit again, or open the file again, to finish it.");
		// A rollback that was refused after it began is finished by loading, which resumes it from its marker
		if (RequiresLoad && PageMarkerRepo.Contains(FileMarkerType.RollingBack)) {
			CheckScopeInStatusIfExists(FileTransactionState.RollingBack);
			Load();
			return;
		}
		CheckLoaded();
		CheckScopeInStatusIfExists(FileTransactionState.RollingBack);
		CheckNoOpenViews();
		// Flush(); // 2024-03-11: removed since not needed theoretically
		NotifyRollingBack();
		PageMarkerRepo.Add(FileMarkerType.RollingBack);
		// The pages are forgotten and not deleted, so nothing beside the file changes before the page files are removed, and the list stays unloaded
		// until they and the markers are gone
		ForgetPages();
		RequiresLoad = true;
		PageMarkerRepo.RemoveAllPageMarkers();
		PageMarkerRepo.RemoveAllFileMarkers();
		Load();
		NotifyRolledBack();
	}

	public Task RollbackAsync() => Task.Run(Rollback);

	/// <summary>
	/// Flushes when <see cref="MemoryPagedListBase{TItem}.FlushOnDispose"/> is set, rolls back what remains uncommitted, then releases the files. A commit that began
	/// but failed is kept beside the file instead, since it may have written some of its pages into the file, and loading the file again finishes it.
	/// </summary>
	/// <remarks>
	/// The files are released also when the flush or the rollback is refused, and the refusal is then thrown after they are released. A rollback that was
	/// refused keeps its marker beside the file, so opening the file again finishes it.
	/// </remarks>
	/// <exception cref="InvalidOperationException">A view of the list's bytes is open. Nothing is disposed.</exception>
	public override void Dispose() {
		CheckNoOpenViews();
		try {
			// Need to flush before disposing to ensure all data is written to disk and no page markers get left dangling
			if (FlushOnDispose)
				Flush();
		} finally {
			// A flush that was refused is not repeated by the base class, and the rollback below drops what it could not save
			FlushOnDispose = false;
			try {
				// Rolling back a commit that began would leave the file with some new pages and some old ones
				if (!Disposing && !Disposed && RollbackOnDispose && !PageMarkerRepo.Contains(FileMarkerType.Committing)) {
					if (PageMarkerRepo.FileMarkers.Any() || PageMarkerRepo.PageMarkers.Any())
						Rollback();
				}
			} finally {
				try {
					PageMarkerRepo.Dispose();
				} finally {
					base.Dispose();
				}
			}
		}
	}

	public static Guid ComputeFileID(string caseCorrectFilePath) {
		// FileID is a first 16 bytes of the case-correct path converted into a guid
		Guard.ArgumentNotNull(caseCorrectFilePath, nameof(caseCorrectFilePath));
		return new Guid(Hashers.Hash(CHF.Blake2b_128, Encoding.UTF8.GetBytes(caseCorrectFilePath)).Take(16).ToArray());
	}

	internal static bool HasPersistedState(TransactionalFileDescriptor descriptor) {
		Guard.ArgumentNotNull(descriptor, nameof(descriptor));
		return File.Exists(descriptor.Path) && new FileInfo(descriptor.Path).Length > 0 || HasPendingState(descriptor);
	}

	/// <summary>Whether uncommitted pages, or the marker of a commit or rollback that began, wait beside the file that <paramref name="descriptor"/> names.</summary>
	internal static bool HasPendingState(TransactionalFileDescriptor descriptor) {
		// The markers are looked for in the file's folder of uncommitted pages
		Guard.ArgumentNotNull(descriptor, nameof(descriptor));
		var pagesPath = ResolvePagesDirectoryPath(descriptor, out _);
		if (!Directory.Exists(pagesPath))
			return false;
		var fileID = ComputeFileID(descriptor.CaseCorrectPath);
		MarkerRepository.ScanPersistedFileMarkers(pagesPath, fileID, out var pageMarkers, out var fileMarkers);
		return pageMarkers.Any() || fileMarkers.Any()
			|| Tools.Enums.GetValues<FileMarkerType>().Any(marker => File.Exists(MarkerRepository.GenerateFileMarkerFileName(pagesPath, fileID, marker)));
	}

	internal static string GetPagesDirectoryPath(TransactionalFileDescriptor descriptor)
		=> Path.GetFullPath(ResolvePagesDirectoryPath(descriptor, out _));

	protected abstract long GetCommittedPageCount();

	protected override void OnLoaded() {
		base.OnLoaded();

		// Resume prior commit if applicable
		if (PageMarkerRepo.Contains(FileMarkerType.Committing))
			Commit();

		// Resume prior rollback if applicable, and roll back a move that a process ended partway, whose saved pages may be half moved
		if (PageMarkerRepo.Contains(FileMarkerType.RollingBack) || PageMarkerRepo.Contains(FileMarkerType.Moving))
			Rollback();
	}

	protected override void OnPageCreating(long pageNumber) {
		base.OnPageCreating(pageNumber);
		if (IsLoading || Disposing)
			return;

		// If creating a new page on a previously deleted page, 
		// remove deleted marker and add empty page marker.
		// This ensures the new page loads as empty (otherwise will fill from original)
		if (PageMarkerRepo.Contains(PageMarkerType.DeletedMarker, pageNumber)) {
			PageMarkerRepo.Add(PageMarkerType.UncommittedPage, pageNumber);
			PageMarkerRepo.Remove(PageMarkerType.DeletedMarker, pageNumber);
		}
	}

	protected override void OnPageSaving(IMemoryPage<TItem> page) {
		base.OnPageSaving(page);
		if (Disposing)
			return;

		// Clear any deleted marker
		if (PageMarkerRepo.Contains(PageMarkerType.DeletedMarker, page.Number))
			PageMarkerRepo.Remove(PageMarkerType.DeletedMarker, page.Number);

		if (!PageMarkerRepo.Contains(PageMarkerType.UncommittedPage, page.Number)) {
			// Add the page marker
			PageMarkerRepo.Add(PageMarkerType.UncommittedPage, page.Number);
		}
	}

	protected override void OnPageSaved(IMemoryPage<TItem> page) {
		base.OnPageSaved(page);
		if (Disposing)
			return;

		// Truncate last page, through the open that lets other programs read the file
		if (page.Number == InternalPages.Count - 1) {
			try {
				using var pageFile = TransactionalFilePageBase<TItem>.OpenUncommittedPageFile(PageMarkerRepo.GetMarkerFilename(page.Number, PageMarkerType.UncommittedPage), FileMode.OpenOrCreate);
				if (pageFile.Length != page.Size)
					pageFile.SetLength(page.Size);
			} catch {
				// The page file may still be longer than the page. The page stays dirty, so the next save truncates the file before a commit can copy it
				page.Dirty = true;
				throw;
			}
		}
	}

	protected override void OnPageDeleting(IPage<TItem> pageHeader) {
		base.OnPageDeleting(pageHeader);
		if (Disposing)
			return;

		// Create marker
		PageMarkerRepo.Remove(PageMarkerType.UncommittedPage, pageHeader.Number); // deletes uncommitted data
		var requiresDeletedMarker = pageHeader.Number < GetCommittedPageCount();
		if (requiresDeletedMarker)
			PageMarkerRepo.Add(PageMarkerType.DeletedMarker, pageHeader.Number);
	}

	/// <summary>Marks the move on disk before any moved page is saved, so that loading rolls back the pages of a move that a process ended partway.</summary>
	internal override void OnMovingItems() {
		// The marker stays until the next commit or rollback, because pages moved earlier may still be waiting in the cache
		base.OnMovingItems();
		PageMarkerRepo.Add(FileMarkerType.Moving);
	}

	protected virtual void OnCommitting() {
	}

	protected virtual void OnCommitted() {
	}

	protected virtual void OnRollingBack() {
	}

	protected virtual void OnRolledBack() {
	}

	private void NotifyCommitting() {
		OnCommitting();
		Committing?.Invoke();
	}

	private void NotifyCommitted() {
		OnCommitted();
		Committed?.Invoke();
	}

	private void NotifyRollingBack() {
		OnRollingBack();
		RollingBack?.Invoke();
	}

	private void NotifyRolledBack() {
		OnRolledBack();
		RolledBack?.Invoke();
	}

	private static string ResolvePagesDirectoryPath(TransactionalFileDescriptor descriptor, out bool ownsPagesPath) {
		ownsPagesPath = !string.IsNullOrWhiteSpace(descriptor.PagesDirectoryPath) && !Path.IsPathFullyQualified(descriptor.PagesDirectoryPath);
		return ownsPagesPath ? Path.Combine(Tools.FileSystem.GetParentDirectoryPath(descriptor.Path), descriptor.PagesDirectoryPath) : descriptor.PagesDirectoryPath;
	}

	private void CheckScopeInStatusIfExists(FileTransactionState status) {
		var txnScope = FileTransactionScope.GetCurrent();
		if (txnScope?.Transaction is null)
			return;

		// checks that if this is enlisted, that the scope triggered the commit
		if (FileTransaction.IsEnlisted(FileDescriptor.CaseCorrectPath) && txnScope.Transaction.Status != status) {
			throw new InvalidOperationException($"Commit or Rollback of a file enlisted in a {nameof(FileTransactionScope)} is prohibited. Call Commit/Rollback from the scope directly.");
		}
	}


	public enum PageMarkerType {
		UncommittedPage,
		DeletedMarker,
	}


	public enum FileMarkerType {
		Committing,
		RollingBack,

		/// <summary>
		/// Items have moved inside the file since the last commit or rollback, so the uncommitted pages that a process saved before it ended may
		/// hold a half-finished move. Loading rolls them back.
		/// </summary>
		Moving
	}


	/// <summary>
	/// Provides a persistable marker store based on files (can be resumed on abnormal termination)
	/// </summary>
	public class MarkerRepository : IDisposable {
		private readonly HashSet<FileMarkerType> _fileMarkers;
		private readonly ExtendedLookup<long, PageMarkerType> _pageMarkers;
		private readonly bool _maintainBaseDir;


		public MarkerRepository(string baseDir, Guid fileID, bool maintainBaseDir) {
			BaseDir = baseDir;
			FileID = fileID;
			_maintainBaseDir = maintainBaseDir;

			if (!Directory.Exists(baseDir)) 
				if (_maintainBaseDir)
					Directory.CreateDirectory(baseDir);
				else 
					throw new ArgumentException("Folder does not exist and is not being maintained by this marker repository", nameof(baseDir));

			ScanPersistedFileMarkers(baseDir, fileID, out _pageMarkers, out _fileMarkers);
		}

		public string BaseDir { get; }

		public Guid FileID { get; }

		public IEnumerable<FileMarkerType> FileMarkers => _fileMarkers;

		public ILookup<long, PageMarkerType> PageMarkers => _pageMarkers;

		public long? LowestDeletedPageNumber {
			get {
				var deletedMarkers = PageMarkers.Where(markers => markers.Contains(PageMarkerType.DeletedMarker)).Select(x => x.Key).ToArray();
				if (deletedMarkers.Length > 0)
					return deletedMarkers.Min();
				return null;
			}
		}

		public long? HighestChangedPageNumber {
			get {
				var pageMarkers = PageMarkers.Where(markers => markers.Contains(PageMarkerType.UncommittedPage)).Select(x => x.Key).ToArray();
				if (pageMarkers.Length > 0)
					return pageMarkers.Max();
				return null;
			}
		}

		public void Add(PageMarkerType marker, long pageNumber) {
			var addMarker = !_pageMarkers.Contains(pageNumber) || !_pageMarkers[pageNumber].Contains(marker);
			if (addMarker) {
				var file = GeneratePageMarkerFileName(BaseDir, FileID, marker, pageNumber);
				Tools.FileSystem.CreateBlankFile(file, _maintainBaseDir);
				_pageMarkers.Add(pageNumber, marker);
			}
		}

		public void Remove(PageMarkerType marker, long pageNumber) {
			var removeMarker = _pageMarkers.Contains(pageNumber) && _pageMarkers[pageNumber].Contains(marker);
			if (removeMarker) {
				var file = GeneratePageMarkerFileName(BaseDir, FileID, marker, pageNumber);
				File.Delete(file);
				_pageMarkers.Remove(pageNumber, marker);
			}
		}

		public void Remove(FileMarkerType marker) {
			var removeMarker = _fileMarkers.Contains(marker);
			if (removeMarker) {
				var file = GenerateFileMarkerFileName(BaseDir, FileID, marker);
				File.Delete(file);
				_fileMarkers.Remove(marker);
			}
		}

		public void Add(FileMarkerType marker) {
			var addMarker = !_fileMarkers.Contains(marker);
			if (addMarker) {
				var file = GenerateFileMarkerFileName(BaseDir, FileID, marker);
				Tools.FileSystem.CreateBlankFile(file, _maintainBaseDir);
				_fileMarkers.Add(marker);
			}
		}

		public void RemoveAllPageMarkersExcept(PageMarkerType except, long pageNumber) => RemoveAllPageMakers(pageNumber, except);

		public void RemoveAllPageMakers(long pageNumber, params PageMarkerType[] except) {
			except = except ?? new PageMarkerType[0];
			foreach (var marker in Tools.Enums.GetValues<PageMarkerType>().Except(except)) {
				Remove(marker, pageNumber);
			}
		}

		/// <summary>
		/// Deletes every page marker's file. A marker is forgotten only when its file is gone, so the markers whose files another program holds stay
		/// known here as they stay on disk.
		/// </summary>
		/// <exception cref="AggregateException">Some files could not be deleted. Their markers remain.</exception>
		public void RemoveAllPageMarkers() {
			var exceptions = new List<Exception>();
			foreach (var (pageNumber, marker) in _pageMarkers.SelectMany(pageMarkers => pageMarkers.Select(marker => (pageMarkers.Key, marker))).ToArray()) {
				var path = GetMarkerFilename(pageNumber, marker);
				Tools.Exceptions.ExecuteCapturingException(
					() => {
						File.Delete(path);
						_pageMarkers.Remove(pageNumber, marker);
					},
					exceptions
				);
			}
			if (exceptions.Any())
				throw new AggregateException(exceptions);
			_pageMarkers.Clear();
		}

		/// <summary>Deletes every file marker's file. A marker is forgotten only when its file is gone.</summary>
		/// <exception cref="AggregateException">Some files could not be deleted. Their markers remain.</exception>
		public void RemoveAllFileMarkers() {
			var exceptions = new List<Exception>();
			foreach (var marker in _fileMarkers.ToArray()) {
				var path = GetMarkerFilename(marker);
				Tools.Exceptions.ExecuteCapturingException(
					() => {
						File.Delete(path);
						_fileMarkers.Remove(marker);
					},
					exceptions
				);
			}
			if (exceptions.Any())
				throw new AggregateException(exceptions);
		}

		public bool Contains(FileMarkerType marker) => _fileMarkers.Contains(marker);

		public bool Contains(PageMarkerType marker, long pageNumber) => _pageMarkers.Contains(pageNumber) && _pageMarkers[pageNumber].Contains(marker);

		public string GetMarkerFilename(FileMarkerType marker) => GenerateFileMarkerFileName(BaseDir, FileID, marker);

		public string GetMarkerFilename(long pageNumber, PageMarkerType marker) => GeneratePageMarkerFileName(BaseDir, FileID, marker, pageNumber);

		public static void ScanPersistedFileMarkers(string baseDir, Guid fileID, out ExtendedLookup<long, PageMarkerType> pagerMarkers, out HashSet<FileMarkerType> fileMarkers) {
			pagerMarkers = new ExtendedLookup<long, PageMarkerType>(_ => new ExtendedList<PageMarkerType>(capacity: 2, capacityGrowthSize: 2, maxCapacity: long.MaxValue));
			fileMarkers = new HashSet<FileMarkerType>();
			var filenameWithoutExtension = fileID.ToStrictAlphaString().ToLowerInvariant();
			var files = Tools.FileSystem.GetFiles(baseDir, $"{filenameWithoutExtension}.*");
			foreach (var file in files) {
				if (TryParseMarker(file, out var fileMarker, out var pageMarker, out var parsedFileID, out var pageNumber)) {
					// Other file marker
					if (parsedFileID != fileID)
						continue;
					if (fileMarker != null)
						fileMarkers.Add(fileMarker.Value);
					else if (pageMarker != null)
						pagerMarkers.Add(pageNumber.Value, pageMarker.Value);

				}
			}
		}

		public static bool TryParseMarker(string path, out FileMarkerType? fileMarker, out PageMarkerType? pageMarker, out Guid? fileID, out long? pageNumber) {
			var tokens = path.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
			fileMarker = null;
			pageMarker = null;
			fileID = null;
			pageNumber = null;
			string nakedFilePath;
			if (tokens.Length < 2)
				return false;
			var lastTokenIndex = tokens.Length - 1;
			var lastToken = tokens[lastTokenIndex];
			if (lastToken.IsIn("committing", "rollback", "moving")) {
				// file marker, no page number
				nakedFilePath = tokens.Take(tokens.Length - 1).ToDelimittedString(".");
				switch (lastToken) {
					case "committing":
						fileMarker = FileMarkerType.Committing;
						break;
					case "rollback":
						fileMarker = FileMarkerType.RollingBack;
						break;
					case "moving":
						fileMarker = FileMarkerType.Moving;
						break;
					default:
						return false;
				}
			} else {
				// parse page number
				var pageNumTokenIndex = lastTokenIndex;
				switch (lastToken) {
					case "deleted":
						pageMarker = PageMarkerType.DeletedMarker;
						pageNumTokenIndex = lastTokenIndex - 1;
						break;
					default:
						pageMarker = PageMarkerType.UncommittedPage;
						break;
				}
				var numberToken = tokens[pageNumTokenIndex];
				if (!int.TryParse(numberToken, out var numberVal))
					return false;
				pageNumber = numberVal;
				nakedFilePath = tokens.Take(pageNumTokenIndex).ToDelimittedString(".");
			}
			var fileToken = System.IO.Path.GetFileName(nakedFilePath);
			if (!Guid.TryParse(fileToken, out var guidVal))
				return false;
			fileID = guidVal;
			return true;
		}

		public static string GeneratePageMarkerFileName(string baseDir, Guid fileID, PageMarkerType marker, long pageNumber) {
			string postfix;
			switch (marker) {
				case PageMarkerType.DeletedMarker:
					postfix = ".deleted";
					break;
				case PageMarkerType.UncommittedPage:
					postfix = string.Empty;
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(marker), marker, null);
			}
			return System.IO.Path.Combine(baseDir, $"{fileID.ToStrictAlphaString().ToLowerInvariant()}.{pageNumber}{postfix}");
		}

		public static string GenerateFileMarkerFileName(string baseDir, Guid fileID, FileMarkerType marker) {
			string postfix;
			switch (marker) {
				case FileMarkerType.Committing:
					postfix = ".committing";
					break;
				case FileMarkerType.RollingBack:
					postfix = ".rollback";
					break;
				case FileMarkerType.Moving:
					postfix = ".moving";
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(marker), marker, null);
			}
			return System.IO.Path.Combine(baseDir, $"{fileID.ToStrictAlphaString().ToLowerInvariant()}{postfix}");
		}

		public void Dispose() {
			if (_maintainBaseDir && Tools.FileSystem.CountDirectoryContents(BaseDir) == 0)
				Directory.Delete(BaseDir, true);
		}
	}

}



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
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// A submission store over a folder, for a small host. Each submission is one JSON file named after its identity. Listing reads
/// every file, so a host with many submissions keeps them in a database through its own store.
/// </summary>
public class FileFormSubmissionStore : SyncRepositoryBase<FormSubmission, Guid>, IFormSubmissionStore {
	private const string Extension = ".json";

	private readonly string _directory;

	/// <summary>Creates the store over a folder, which is created when it does not exist.</summary>
	/// <param name="directory">The folder that holds the submission files.</param>
	public FileFormSubmissionStore(string directory) {
		Guard.ArgumentNotNullOrWhitespace(directory, nameof(directory));
		_directory = directory;
		Directory.CreateDirectory(directory);
	}

	/// <inheritdoc />
	public override bool TryGet(Guid identity, out FormSubmission entity) {
		// A submission is read from the file named after it.
		var path = GetPath(identity);
		entity = File.Exists(path) ? Tools.Json.ReadFromString<FormSubmission>(File.ReadAllText(path)) : null;
		return entity != null;
	}

	/// <inheritdoc />
	public override void Create(FormSubmission entity) {
		// A new submission takes an identity no file has yet.
		Guard.ArgumentNotNull(entity, nameof(entity));
		var path = GetPath(entity.ID);
		Guard.Ensure(!File.Exists(path), $"A submission with the identity '{entity.ID}' already exists");
		NotifyAdding(entity);
		File.WriteAllText(path, Tools.Json.WriteToString(entity), Encoding.UTF8);
		NotifyAdded(entity);
	}

	/// <inheritdoc />
	public override void Update(FormSubmission entity) {
		// A changed submission replaces its file.
		Guard.ArgumentNotNull(entity, nameof(entity));
		var path = GetPath(entity.ID);
		Guard.Ensure(File.Exists(path), $"There is no submission with the identity '{entity.ID}'");
		NotifyUpdating(entity);
		File.WriteAllText(path, Tools.Json.WriteToString(entity), Encoding.UTF8);
		NotifyUpdated(entity);
	}

	/// <inheritdoc />
	public override void Delete(Guid identity) {
		// Deleting a submission deletes its file.
		var path = GetPath(identity);
		Guard.Ensure(File.Exists(path), $"There is no submission with the identity '{identity}'");
		NotifyDeleting(identity);
		File.Delete(path);
		NotifyDeleted(identity);
	}

	/// <inheritdoc />
	public override void Clear() {
		// Only submission files are deleted, so that anything else in the folder stays.
		NotifyClearing();
		foreach (var path in Directory.EnumerateFiles(_directory, "*" + Extension).ToArray())
			File.Delete(path);
		NotifyCleared();
	}

	/// <inheritdoc />
	public IDataSource<FormSubmission> GetSubmissions(string formName)
		=> new ListDataSource<FormSubmission>(
			Directory
				.EnumerateFiles(_directory, "*" + Extension)
				.Select(path => Tools.Json.ReadFromString<FormSubmission>(File.ReadAllText(path)))
				.Where(submission => submission.FormName == formName)
				.OrderBy(submission => submission.SubmittedUtc)
				.ToArray()
		);

	/// <summary>Releases nothing, because the store holds no file open between calls.</summary>
	protected override void DisposeInternal() {
	}

	// The file a submission is kept in.
	private string GetPath(Guid identity) => Path.Combine(_directory, identity.ToString("N") + Extension);
}

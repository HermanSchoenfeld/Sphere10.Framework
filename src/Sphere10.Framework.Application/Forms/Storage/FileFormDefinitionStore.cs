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

namespace Sphere10.Framework.Application;

/// <summary>
/// A definition store over a folder, for a small host. A definition is the file named after it, with the extension <c>.xml</c> or
/// <c>.json</c>, so an author edits the forms with any text editor. The file's name is the form's name, whatever name the text
/// inside gives. A new definition is written as XML, and a changed one keeps the syntax of its file.
/// </summary>
public class FileFormDefinitionStore : SyncRepositoryBase<FormDefinition, string>, IFormDefinitionStore {
	private static readonly string[] Extensions = [".xml", ".json"];

	private readonly string _directory;

	/// <summary>Creates the store over a folder, which is created when it does not exist.</summary>
	/// <param name="directory">The folder that holds the definition files.</param>
	public FileFormDefinitionStore(string directory) {
		Guard.ArgumentNotNullOrWhitespace(directory, nameof(directory));
		_directory = directory;
		Directory.CreateDirectory(directory);
	}

	/// <inheritdoc />
	public override bool TryGet(string identity, out FormDefinition entity) {
		// A definition is read from its file in whichever syntax the file holds.
		var path = FindPath(identity);
		entity = path == null ? null : ReadFile(path);
		return entity != null;
	}

	/// <inheritdoc />
	public override void Create(FormDefinition entity) {
		// A new definition takes a name no file has yet.
		Guard.ArgumentNotNull(entity, nameof(entity));
		Guard.Ensure(FindPath(entity.Name) == null, $"A form named '{entity.Name}' already exists");
		NotifyAdding(entity);
		File.WriteAllText(Path.Combine(_directory, entity.Name + Extensions[0]), Tools.Xml.WriteToString(entity, Encoding.UTF8), Encoding.UTF8);
		NotifyAdded(entity);
	}

	/// <inheritdoc />
	public override void Update(FormDefinition entity) {
		// A changed definition is written back in the syntax its file has.
		Guard.ArgumentNotNull(entity, nameof(entity));
		var path = FindPath(entity.Name) ?? throw new InvalidOperationException($"There is no form named '{entity.Name}'");
		NotifyUpdating(entity);
		var isXml = Path.GetExtension(path).Equals(Extensions[0], StringComparison.OrdinalIgnoreCase);
		File.WriteAllText(path, isXml ? Tools.Xml.WriteToString(entity, Encoding.UTF8) : entity.WriteJson(), Encoding.UTF8);
		NotifyUpdated(entity);
	}

	/// <inheritdoc />
	public override void Delete(string identity) {
		// Deleting a definition deletes its file.
		var path = FindPath(identity) ?? throw new InvalidOperationException($"There is no form named '{identity}'");
		NotifyDeleting(identity);
		File.Delete(path);
		NotifyDeleted(identity);
	}

	/// <inheritdoc />
	public override void Clear() {
		// Only definition files are deleted, so that anything else in the folder stays.
		NotifyClearing();
		foreach (var path in Directory.EnumerateFiles(_directory).Where(path => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)).ToArray())
			File.Delete(path);
		NotifyCleared();
	}

	/// <inheritdoc />
	public IDataSource<FormDefinition> GetDefinitions()
		=> new ListDataSource<FormDefinition>(
			Directory
				.EnumerateFiles(_directory)
				.Where(path => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
				.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
				.Select(ReadFile)
				.ToArray()
		);

	/// <summary>Releases nothing, because the store holds no file open between calls.</summary>
	protected override void DisposeInternal() {
	}

	// Reads the definition a file holds, under the name of the file.
	private static FormDefinition ReadFile(string path) {
		var definition = FormDefinition.Read(File.ReadAllText(path));
		definition.Name = Path.GetFileNameWithoutExtension(path);
		return definition;
	}

	// The file of a definition, or null when it has none. A name is a file name, so it cannot reach outside the folder.
	private string FindPath(string name) {
		Guard.ArgumentNotNullOrWhitespace(name, nameof(name));
		Guard.Argument(name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0, nameof(name), "A form's name must be usable as a file name");
		return Extensions.Select(extension => Path.Combine(_directory, name + extension)).FirstOrDefault(File.Exists);
	}
}

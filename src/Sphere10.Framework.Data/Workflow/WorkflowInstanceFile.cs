// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// Opens the Object Space file of one workflow instance, which holds the instance's record and its state object. An instance is opened for
/// one unit of work or one read and closed again, and whoever has it open has it alone.
/// </summary>
internal static class WorkflowInstanceFile {

	/// <summary>The cluster size of the file. An instance is a few kilobytes, and the size that suits a large store would triple its file.</summary>
	private const int ClusterSize = 1024;

	/// <summary>Opens the file, which the caller closes by disposing the space. A file that is missing or empty gives an empty space.</summary>
	/// <typeparam name="TState">The class of the instance's state, or <see cref="UnreadState"/> to work with the record alone.</typeparam>
	/// <param name="path">Where the file store keeps the instance.</param>
	/// <param name="maxMemory">The budget in bytes of the file's page cache, or null for the builder's own setting.</param>
	public static FileObjectSpace Open<TState>(string path, long? maxMemory)
		where TState : class {
		// Changes are found by comparison, because a state class belongs to the product and has no change flag
		var builder = WorkflowFile
			.Prepare(path, ClusterSize)
			.CompareAtFlush();
		if (maxMemory != null)
			builder.WithMaxMemory(maxMemory.Value);

		// The record comes first and has the same members whatever the state class is, so it can be read before that class is known
		builder
			.AddDimension<WorkflowInstance<TState>>(true)
			.WithChangeTrackingVia(record => record.Dirty)
			.Done();
		builder
			.AddDimension<TState>(true)
			.Done();
		return (FileObjectSpace)builder.Build();
	}
}

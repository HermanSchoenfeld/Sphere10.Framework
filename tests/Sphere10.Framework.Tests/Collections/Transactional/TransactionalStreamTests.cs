// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

/// <summary>Tests a <see cref="TransactionalStream"/> as a stream across its commits and rollbacks.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[Category("StorageIntegration")]
public class TransactionalStreamTests {

	/// <summary>A rollback that shortens the file moves the position back within it, so the position can be set to itself and written at.</summary>
	[Test]
	public void ARollbackKeepsThePositionWithinTheFile([Values(0, 10)] int committedLength) {
		// Bytes past the committed length are written, which leaves the position at their end
		var folder = Tools.FileSystem.GetTempEmptyDirectory(true);
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => Tools.FileSystem.DeleteDirectory(folder));
		using var stream = new TransactionalStream(Sphere10FrameworkFileDescriptor.From(Path.Combine(folder, "data.db"), folder));
		stream.Write(new byte[committedLength]);
		stream.Commit();
		stream.Write(new byte[1000]);
		stream.Rollback();

		// The position is at most the committed length, and the stream accepts it back and writes from it
		Assert.That(stream.Length, Is.EqualTo(committedLength));
		Assert.That(stream.Position, Is.LessThanOrEqualTo(committedLength));
		Assert.That(() => stream.Position = stream.Position, Throws.Nothing);
		Assert.That(() => stream.Write(new byte[5]), Throws.Nothing);
	}
}

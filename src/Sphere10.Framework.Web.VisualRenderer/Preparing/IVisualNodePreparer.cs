// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Turns a block that needs work before it can be drawn, such as a form that has to be bound and have its lists fetched, into the block the
/// renderer draws. Drawing stays synchronous; preparing is where the waiting happens.
/// </summary>
public interface IVisualNodePreparer {

	/// <summary>The kind of block this prepares, and every kind derived from it.</summary>
	Type NodeType { get; }

	/// <summary>Prepares one block.</summary>
	/// <param name="node">The block, of <see cref="NodeType"/>.</param>
	/// <param name="context">What the host knows about this drawing.</param>
	/// <param name="cancellationToken">Stops the work.</param>
	/// <returns>The block to draw in its place.</returns>
	Task<Block> PrepareAsync(Block node, VisualPrepareContext context, CancellationToken cancellationToken);
}
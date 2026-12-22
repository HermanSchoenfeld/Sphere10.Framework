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

/// <summary>The base of a preparer of one kind of block, which overrides <see cref="PrepareAsync(TNode, VisualPrepareContext, CancellationToken)"/>.</summary>
/// <typeparam name="TNode">The kind of block.</typeparam>
public abstract class VisualNodePreparerBase<TNode> : IVisualNodePreparer where TNode : Block {

	/// <inheritdoc />
	public Type NodeType => typeof(TNode);

	/// <summary>Prepares one block.</summary>
	/// <param name="node">The block.</param>
	/// <param name="context">What the host knows about this drawing.</param>
	/// <param name="cancellationToken">Stops the work.</param>
	/// <returns>The block to draw in its place.</returns>
	public abstract Task<Block> PrepareAsync(TNode node, VisualPrepareContext context, CancellationToken cancellationToken = default);

	Task<Block> IVisualNodePreparer.PrepareAsync(Block node, VisualPrepareContext context, CancellationToken cancellationToken)
		=> PrepareAsync((TNode)node, context, cancellationToken);
}
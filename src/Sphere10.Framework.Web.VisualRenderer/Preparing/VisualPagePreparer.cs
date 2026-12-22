// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// Prepares a page: it walks the page and replaces each block that has a preparer with the block the preparer returns, as a page that holds a
/// form has the form bound before it is drawn. The page passed in is never changed; a page with nothing to prepare comes back as it was.
/// </summary>
public class VisualPagePreparer {
	private static readonly SynchronizedDictionary<Type, NodeMember[]> MembersByType = new();
	private readonly IVisualNodePreparer[] _preparers;

	/// <summary>Creates a page preparer.</summary>
	/// <param name="preparers">The preparers of the kinds of block that need one. The one of the nearest kind is used.</param>
	public VisualPagePreparer(IEnumerable<IVisualNodePreparer> preparers) {
		ArgumentNullException.ThrowIfNull(preparers);
		_preparers = preparers.ToArray();
	}

	/// <summary>Prepares a page.</summary>
	/// <param name="page">The page.</param>
	/// <param name="context">What the host knows about this drawing, or null for nothing.</param>
	/// <param name="cancellationToken">Stops the work.</param>
	/// <returns>The page to draw.</returns>
	public async Task<TPage> PrepareAsync<TPage>(TPage page, VisualPrepareContext context = null, CancellationToken cancellationToken = default) where TPage : Node {
		ArgumentNullException.ThrowIfNull(page);
		return (TPage)await PrepareNodeAsync(page, context ?? VisualPrepareContext.Empty, cancellationToken);
	}

	/// <summary>Prepares blocks, as content written with no page around it.</summary>
	/// <param name="blocks">The blocks.</param>
	/// <param name="context">What the host knows about this drawing, or null for nothing.</param>
	/// <param name="cancellationToken">Stops the work.</param>
	/// <returns>The blocks to draw.</returns>
	public async Task<Block[]> PrepareAsync(IEnumerable<Block> blocks, VisualPrepareContext context = null, CancellationToken cancellationToken = default) {
		ArgumentNullException.ThrowIfNull(blocks);
		var page = await PrepareAsync(new Page { Children = blocks.ToArray() }, context, cancellationToken);
		return page.Children;
	}

	/// <summary>The preparer of a block's kind, or null when it needs none. The preparer of the nearest kind wins.</summary>
	/// <param name="node">The block.</param>
	protected virtual IVisualNodePreparer FindPreparer(Block node) {
		IVisualNodePreparer found = null;
		foreach (var preparer in _preparers)
			if (preparer.NodeType.IsInstanceOfType(node) && (found == null || found.NodeType.IsAssignableFrom(preparer.NodeType)))
				found = preparer;
		return found;
	}

	private async Task<Node> PrepareNodeAsync(Node node, VisualPrepareContext context, CancellationToken cancellationToken) {
		// A block with a preparer is replaced whole, and what it returns is drawn as it is.
		if (node is Block block && FindPreparer(block) is { } preparer)
			return await preparer.PrepareAsync(block, context, cancellationToken);

		// Any other node is copied only when a node inside it was replaced.
		Node copy = null;
		foreach (var member in GetMembers(node.GetType())) {
			var value = member.Property.GetValue(node);
			object replaced = value;
			if (value is Node single) {
				var prepared = await PrepareNodeAsync(single, context, cancellationToken);
				if (!ReferenceEquals(prepared, single))
					replaced = prepared;
			} else if (value is Array items) {
				Array preparedItems = null;
				for (var index = 0; index < items.Length; index++) {
					if (items.GetValue(index) is not Node item)
						continue;
					var prepared = await PrepareNodeAsync(item, context, cancellationToken);
					if (ReferenceEquals(prepared, item))
						continue;
					preparedItems ??= (Array)items.Clone();
					preparedItems.SetValue(prepared, index);
				}
				if (preparedItems != null)
					replaced = preparedItems;
			}
			if (ReferenceEquals(replaced, value))
				continue;
			copy ??= Clone(node);
			member.Property.SetValue(copy, replaced);
		}
		return copy ?? node;
	}

	// A record's copy is made by its compiler-written clone method, which is what a with expression calls.
	private static Node Clone(Node node) => (Node)node.GetType().GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.Instance)!.Invoke(node, null);

	// The members of a node that hold nodes: a node, or an array of a node type, that is read and written in public.
	private static NodeMember[] GetMembers(Type type) {
		using (MembersByType.EnterReadScope())
			if (MembersByType.TryGetValue(type, out var found))
				return found;
		var members = type
			.GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.Where(property => property.GetMethod is { IsPublic: true } && property.SetMethod is { IsPublic: true } && property.GetIndexParameters().Length == 0)
			.Where(property => typeof(Node).IsAssignableFrom(property.PropertyType)
				|| property.PropertyType.IsArray && typeof(Node).IsAssignableFrom(property.PropertyType.GetElementType()))
			.Select(property => new NodeMember(property))
			.ToArray();
		using (MembersByType.EnterWriteScope())
			MembersByType[type] = members;
		return members;
	}

	private sealed record NodeMember(PropertyInfo Property);
}
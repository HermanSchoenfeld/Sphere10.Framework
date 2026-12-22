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

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>Walks and rebuilds the blocks of a form. A block holds others when it is a <see cref="Container"/>.</summary>
public static class FormTree {

	/// <summary>The block followed by every block inside it, in the order a reader meets them. Empty entries are passed over.</summary>
	/// <param name="block">The block.</param>
	public static IEnumerable<Block> SelfAndDescendants(Block block) {
		// Walk depth first with a stack, pushing each container's blocks in reverse so that they are met in their written order.
		var pending = new Stack<Block>();
		pending.Push(block);
		while (pending.Count > 0) {
			var current = pending.Pop();
			if (current == null)
				continue;
			yield return current;
			if (current is Container container)
				foreach (var child in Enumerable.Reverse(container.Children ?? []))
					pending.Push(child);
		}
	}

	/// <summary>
	/// Rebuilds a block from the bottom up. Each block inside it is rebuilt first, then replaced by what <paramref name="replace"/>
	/// returns for it, which may be the block itself, other blocks or none. An empty entry stays an empty entry, so that a check can still name it.
	/// </summary>
	/// <param name="block">The block.</param>
	/// <param name="replace">What a rebuilt block becomes.</param>
	/// <param name="descend">Whether the blocks inside a container are rebuilt, or null for every container.</param>
	public static IEnumerable<Block> Rewrite(Block block, Func<Block, IEnumerable<Block>> replace, Func<Container, bool> descend = null) {
		ArgumentNullException.ThrowIfNull(replace);
		if (block == null)
			return [null];
		var rebuilt = block is Container container && (descend == null || descend(container))
			? container with { Children = (container.Children ?? []).SelectMany(child => Rewrite(child, replace, descend)).ToArray() }
			: block;
		return replace(rebuilt) ?? [];
	}

	/// <summary>Rebuilds a form's sections from the bottom up, as <see cref="Rewrite(Block, Func{Block, IEnumerable{Block}}, Func{Container, bool})"/> does.</summary>
	/// <param name="form">The form.</param>
	/// <param name="replace">What a rebuilt block becomes. A section of the form that becomes anything but sections is left out; an empty entry stays.</param>
	/// <param name="descend">Whether the blocks inside a container are rebuilt, or null for every container.</param>
	public static Form Rewrite(Form form, Func<Block, IEnumerable<Block>> replace, Func<Container, bool> descend = null) {
		ArgumentNullException.ThrowIfNull(form);
		return form with { Sections = (form.Sections ?? []).SelectMany(section => Rewrite(section, replace, descend)).Where(section => section is null or Section).Cast<Section>().ToArray() };
	}
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>The traversal state for one render invocation; contains only visual data.</summary>
public sealed class VisualRenderingContext {

	private readonly VisualTraversal _traversal = new();

	private readonly Stack<int> _indices = new();

	private readonly Dictionary<Node, string> _anchors = new(ReferenceEqualityComparer.Instance);

	private readonly HashSet<VisualValue> _values = new(ReferenceEqualityComparer.Instance);

	private int _nextAnchor;

	public VisualRenderingContext(PageBase page, RenderOptions options) {
		this.Page = page;
		this.Options = options;
	}

	public PageBase Page { get; }

	public RenderOptions Options { get; }

	public IReadOnlyList<Node> RenderingStack => _traversal.Ancestors;

	public Node CurrentRenderingNode => RenderingStack[^1];

	public int CurrentIndex => _indices.Peek();

	public Node GetParentRenderingNode()
		=> RenderingStack.Count > 1 ? RenderingStack[^2] : null;

	public string GetAnchor(Node node) {
		if (_anchors.TryGetValue(node, out var anchor))
			return anchor;
		anchor = node.Id ?? node.SourceId ?? "visual_" + ++_nextAnchor;
		_anchors.Add(node, anchor);
		return anchor;
	}

	internal void Enter(Node node, int index) {
		_traversal.Enter(node);
		_indices.Push(index);
	}

	internal void Leave(Node node) {
		_indices.Pop();
		_traversal.Leave(node);
	}

	internal void EnterValue(VisualValue value) {
		if (_values.Count >= 256 || !_values.Add(value))
			throw new InvalidOperationException("A visual property value contains a cycle or exceeds the maximum nesting depth.");
	}

	internal void LeaveValue(VisualValue value) => _values.Remove(value);
}

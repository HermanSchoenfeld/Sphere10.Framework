// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using NUnit.Framework;

namespace Sphere10.Framework.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class QueueAndStackPeekTests {

	[Test]
	public void PeekSeesTheOnlyItemOfAQueue() {
		IQueue<int> queue = new QueueAdapter<int>();
		queue.Enqueue(7);
		Assert.That(queue.Peek(), Is.EqualTo(7));
		Assert.That(queue.Count, Is.EqualTo(1));
	}

	[Test]
	public void PeekOfAnEmptyQueueThrows() {
		IQueue<int> queue = new QueueAdapter<int>();
		Assert.That(() => queue.Peek(), Throws.Exception);
	}

	[Test]
	public void AListAdapterQueueIsFirstInFirstOut() {
		var list = new List<int>();
		IQueue<int> queue = new QueueListAdapter<int>(list);
		queue.Enqueue(1);
		queue.Enqueue(2);
		queue.Enqueue(3);
		Assert.That(queue.TryPeek(out var peeked), Is.True);
		Assert.That(peeked, Is.EqualTo(1));
		Assert.That(queue.Count, Is.EqualTo(3), "Peek removed an item");
		Assert.That(queue.Dequeue(), Is.EqualTo(1));
		Assert.That(queue.Dequeue(), Is.EqualTo(2));
		Assert.That(list, Is.EqualTo(new[] { 3 }));
		Assert.That(queue.Peek(), Is.EqualTo(3));
		Assert.That(queue.Dequeue(), Is.EqualTo(3));
		Assert.That(queue.TryPeek(out _), Is.False);
		Assert.That(queue.TryDequeue(out _), Is.False);
	}

	[Test]
	public void PeekSeesTheOnlyItemOfAStack() {
		IStack<int> stack = new StackAdapter<int>(new ExtendedList<int>());
		stack.Push(7);
		Assert.That(stack.Peek(), Is.EqualTo(7));
		Assert.That(stack.Count, Is.EqualTo(1));
	}

	[Test]
	public void PeekOfAnEmptyStackThrows() {
		IStack<int> stack = new StackAdapter<int>(new ExtendedList<int>());
		Assert.That(() => stack.Peek(), Throws.Exception);
	}
}

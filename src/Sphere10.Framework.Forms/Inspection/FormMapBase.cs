// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// Pairs the objects of a definition with their places in the text they were read from, and collects what the text holds that was
/// not read. A subclass walks the text of one syntax, calling <see cref="EnterObject"/> for each object it pairs and
/// <see cref="AddUnread"/> for whatever no member of that object claims.
/// </summary>
internal abstract class FormMapBase {
	private readonly Dictionary<object, (int Line, int Column)> _places = new(ReferenceEqualityComparer.Instance);
	private readonly List<UnreadNode> _unread = new();
	private readonly Stack<object> _path = new();

	/// <summary>What the text holds that was not read.</summary>
	public IReadOnlyList<UnreadNode> Unread => _unread;

	/// <summary>The place an object was read from, counted from one, or zeros for an object that was not paired.</summary>
	/// <param name="value">An object of the definition, or null.</param>
	public (int Line, int Column) Locate(object value) => value != null && _places.TryGetValue(value, out var place) ? place : (0, 0);

	/// <summary>Pairs an object with its place. Until the returned scope ends, everything found stands inside that object.</summary>
	/// <param name="value">The object.</param>
	/// <param name="place">The place it was read from.</param>
	protected IDisposable EnterObject(object value, (int Line, int Column) place) {
		// The objects around the one being walked name an unread thing that has no control of its own
		_places[value] = place;
		_path.Push(value);
		return Tools.Scope.ExecuteOnDispose(() => _path.Pop());
	}

	/// <summary>Records something that was not read, with the objects it stands inside.</summary>
	/// <param name="message">What it is and why it is not read.</param>
	/// <param name="place">Its place.</param>
	protected void AddUnread(string message, (int Line, int Column) place) => _unread.Add(new UnreadNode(message, place.Line, place.Column, _path.ToArray()));

	/// <summary>The paired objects that what stands at a place of the text stands inside, the nearest first, or none when the map cannot tell.</summary>
	/// <param name="place">The place of an element's or attribute's name, or of text, counted from one.</param>
	public virtual object[] OwnersAt((int Line, int Column) place) => [];

	#region Inner Types

	/// <summary>Something in the text that was not read.</summary>
	/// <param name="Message">What it is and why it is not read, in words an author can act on.</param>
	/// <param name="Line">Its line, counted from one.</param>
	/// <param name="Column">Its column, counted from one.</param>
	/// <param name="Owners">The paired objects it stands inside, the nearest first.</param>
	public sealed record UnreadNode(string Message, int Line, int Column, object[] Owners);

	#endregion
}

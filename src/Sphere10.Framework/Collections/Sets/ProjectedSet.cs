// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework;

/// <summary>
/// A set that presents the items of another set through a projection, and changes it through the inverse projection, such as a set of strings over a set of
/// their serialized bytes.
/// </summary>
/// <remarks>The projection and its inverse must map equal items to equal items, so that membership in the source set decides membership in this one.</remarks>
/// <typeparam name="T">Type of item the source set holds</typeparam>
/// <typeparam name="TProjection">Type of item the projected set presents</typeparam>
public sealed class ProjectedSet<T, TProjection> : SetBase<TProjection> {
	private readonly ISet<T> _source;
	private readonly Func<T, TProjection> _projection;
	private readonly Func<TProjection, T> _inverseProjection;

	/// <summary>
	/// Presents the items of <paramref name="source"/> through <paramref name="projection"/> and changes it through <paramref name="inverseProjection"/>, comparing
	/// projected items with <paramref name="comparer"/>, or their default comparer when it is null.
	/// </summary>
	public ProjectedSet(ISet<T> source, Func<T, TProjection> projection, Func<TProjection, T> inverseProjection, IEqualityComparer<TProjection> comparer = null)
		: base(comparer ?? EqualityComparer<TProjection>.Default) {
		// The source holds the items, and the projections translate them both ways
		Guard.ArgumentNotNull(source, nameof(source));
		Guard.ArgumentNotNull(projection, nameof(projection));
		Guard.ArgumentNotNull(inverseProjection, nameof(inverseProjection));
		_source = source;
		_projection = projection;
		_inverseProjection = inverseProjection;
	}

	/// <summary>The number of items in the source set.</summary>
	public override int Count => _source.Count;

	/// <summary>Whether the source set refuses changes.</summary>
	public override bool IsReadOnly => _source.IsReadOnly;

	/// <summary>Adds the inverse projection of <paramref name="item"/> to the source set, and returns whether it was absent.</summary>
	public override bool Add(TProjection item) => _source.Add(_inverseProjection(item));

	/// <summary>Removes every item of the source set.</summary>
	public override void Clear() => _source.Clear();

	/// <summary>Whether the source set holds the inverse projection of <paramref name="item"/>.</summary>
	public override bool Contains(TProjection item) => _source.Contains(_inverseProjection(item));

	/// <summary>Removes the inverse projection of <paramref name="item"/> from the source set, and returns whether it was present.</summary>
	public override bool Remove(TProjection item) => _source.Remove(_inverseProjection(item));

	/// <summary>Copies the projection of every item of the source set to <paramref name="array"/>, from <paramref name="arrayIndex"/> on.</summary>
	public override void CopyTo(TProjection[] array, int arrayIndex) {
		// The array must have room for every item after the index
		Guard.ArgumentNotNull(array, nameof(array));
		Guard.ArgumentInRange(arrayIndex, 0, array.Length, nameof(arrayIndex));
		Guard.Argument(array.Length - arrayIndex >= Count, nameof(array), "The array has no room for every item after the index");
		foreach (var item in _source)
			array[arrayIndex++] = _projection(item);
	}

	/// <summary>Enumerates the projection of every item of the source set.</summary>
	public override IEnumerator<TProjection> GetEnumerator() {
		// Each item is projected as it is reached
		foreach (var item in _source)
			yield return _projection(item);
	}
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

/// <summary>
/// A future whose value is loaded on its first read and loaded again on the first read after it was invalidated.
/// A derived type says how the value is loaded, and <see cref="Reloadable{T}"/> takes a delegate instead.
/// </summary>
/// <remarks>
/// Loading and invalidation run inside the object's write scope, so one load serves every concurrent reader.
/// Invalidation releases the loaded value first. By default that disposes an <see cref="IDisposable"/> value or every
/// element of an <see cref="IDisposable"/> array, so derive only where the future owns what it loads.
/// </remarks>
public abstract class ReloadableBase<T> : SynchronizedObject, IFuture<T> {
	private bool _loaded;
	private T _value;

	/// <summary>The value, loaded first when it has not been loaded since construction or the last invalidation.</summary>
	public T Value {
		get {
			// A value that is held is returned without taking the write scope.
			if (Loaded)
				return _value;

			// The first reader to enter the write scope loads the value, and the readers that waited for it find it loaded.
			using (EnterWriteScope()) {
				if (Loaded)
					return _value;
				_value = Load();
				_loaded = true;
				return _value;
			}
		}
	}

	/// <summary>Whether a value is held now. False before the first read and after <see cref="Invalidate"/>.</summary>
	public bool Loaded {
		get {
			// The flag is read inside the read scope, so it is never seen in the middle of a load or an invalidation.
			using (EnterReadScope())
				return _loaded;
		}
	}

	/// <summary>Releases the loaded value, if any, so that the next read of <see cref="Value"/> loads again.</summary>
	public void Invalidate() {
		// The value is released inside the write scope, so no reader is handed a value while it is being released.
		using (EnterWriteScope()) {
			if (Loaded)
				Release(_value);
			_loaded = false;
		}
	}

	/// <summary>The loaded value as text, or a note that no value is held.</summary>
	public override string ToString() {
		// Describing the future never loads it.
		using (EnterReadScope())
			return _loaded ? Convert.ToString(_value) : "Future value has not currently been determined";
	}

	/// <summary>Loads the value. Called inside the write scope, once for each first read after construction or invalidation.</summary>
	protected abstract T Load();

	/// <summary>Releases a loaded value that is being invalidated. Disposes a disposable value, or each element of a disposable array.</summary>
	protected virtual void Release(T value) {
		// An array of disposables is released element by element.
		if (value is IDisposable[] disposables)
			foreach (var disposable in disposables)
				disposable.Dispose();

		// A single disposable value is disposed itself.
		if (value is IDisposable single)
			single.Dispose();
	}
}

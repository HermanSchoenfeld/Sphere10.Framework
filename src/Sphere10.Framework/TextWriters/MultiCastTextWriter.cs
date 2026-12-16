// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Text;
using System.IO;

namespace Sphere10.Framework;

/// <summary>
/// TextWriter which routes to a list of other TextWriters.
/// </summary>
public class MulticastTextWriter : TextWriter {

	private readonly SynchronizedList<TextWriter> _textWriters;

	/// <summary>
	/// Initializes a new instance of the <see cref="T:System.MarshalByRefObject"/> class.
	/// </summary>
	/// <remarks></remarks>
	public MulticastTextWriter()
		: this(new List<TextWriter>()) {
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="MulticastTextWriter"/> class.
	/// </summary>
	/// <param name="textWriters">The text writers.</param>
	/// <remarks></remarks>
	public MulticastTextWriter(params TextWriter[] textWriters)
		: this(new List<TextWriter>(textWriters)) {
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="MulticastTextWriter"/> class.
	/// </summary>
	/// <param name="textWriters">The text writers.</param>
	/// <remarks></remarks>
	public MulticastTextWriter(IEnumerable<TextWriter> textWriters)
		: this(new List<TextWriter>(textWriters)) {
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="MulticastTextWriter"/> class.
	/// </summary>
	/// <param name="textWriters">The text writers. A list is used as it is, and an array is copied, because a synchronized list cannot wrap one.</param>
	/// <remarks></remarks>
	public MulticastTextWriter(IList<TextWriter> textWriters) {
		_textWriters = new SynchronizedList<TextWriter>(textWriters is TextWriter[] array ? new List<TextWriter>(array) : textWriters);
	}

	/// <summary>
	/// Adds the specified text writer.
	/// </summary>
	/// <param name="textWriter">The text writer.</param>
	/// <remarks></remarks>
	public void Add(TextWriter textWriter)
		=> _textWriters.Add(textWriter);

	/// <summary>
	/// Removes the specified text writer.
	/// </summary>
	/// <param name="textWriter">The text writer.</param>
	/// <returns></returns>
	/// <remarks></remarks>
	public bool Remove(TextWriter textWriter)
		=> _textWriters.Remove(textWriter);

	/// <summary>
	/// Writes a subarray of characters to the text stream.
	/// </summary>
	/// <param name="buffer">The character array to write data from.</param>
	/// <param name="index">Starting index in the buffer.</param>
	/// <param name="count">The number of characters to write.</param>
	/// <exception cref="T:System.ArgumentException">The buffer length minus <paramref name="index"/> is less than <paramref name="count"/>. </exception>
	///   
	/// <exception cref="T:System.ArgumentNullException">The <paramref name="buffer"/> parameter is null. </exception>
	///   
	/// <exception cref="T:System.ArgumentOutOfRangeException">
	///   <paramref name="index"/> or <paramref name="count"/> is negative. </exception>
	///   
	/// <exception cref="T:System.ObjectDisposedException">The <see cref="T:System.IO.TextWriter"/> is closed. </exception>
	///   
	/// <exception cref="T:System.IO.IOException">An I/O error occurs. </exception>
	/// <remarks></remarks>
	public override void Write(char[] buffer, int index, int count) {
		// The writers are written under the list's write scope, so a writer that is not thread safe has one caller at a time
		using (_textWriters.EnterWriteScope())
			foreach (var textWriter in _textWriters)
				textWriter.Write(buffer, index, count);
	}

	/// <summary>
	/// When overridden in a derived class, returns the <see cref="T:System.Text.Encoding"/> in which the output is written.
	/// </summary>
	/// <returns>The Encoding in which the output is written.</returns>
	/// <remarks></remarks>
	public override Encoding Encoding => System.Text.Encoding.Default;
}


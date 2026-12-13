// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sphere10.Framework.Communications;

/// <summary>Reads JSON with a <see cref="JsonReader"/> in ways the reader does not offer itself.</summary>
public static class JsonReaderExtensions {

	/// <summary>
	/// Loads the value at the reader as a token in which every string is the text that was written. A reader left to its defaults
	/// reads a string that looks like a date as a date, and a string member that is filled from such a token gets the date back in
	/// another format. A converter that loads a value before it reads it calls this, so the text survives. A date member is still read
	/// from its string.
	/// </summary>
	/// <param name="reader">The reader, positioned at the start of the value.</param>
	/// <returns>The value as a token.</returns>
	public static JToken LoadTokenAsWritten(this JsonReader reader) {
		Guard.ArgumentNotNull(reader, nameof(reader));

		// The reader goes on as it was set once the value is loaded.
		var dateParseHandling = reader.DateParseHandling;
		reader.DateParseHandling = DateParseHandling.None;
		try {
			return JToken.Load(reader);
		} finally {
			reader.DateParseHandling = dateParseHandling;
		}
	}
}

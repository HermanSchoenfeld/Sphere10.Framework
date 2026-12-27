// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// The browser engine of a <see cref="VisualRendererView"/> could not start or could not do what was asked. Its message is written for
/// the person at the screen and says what is missing, so a host shows it as it is.
/// </summary>
public class VisualRendererEngineException : SoftwareException {

	/// <summary>Creates the exception.</summary>
	/// <param name="message">What is missing or went wrong, in words for the user.</param>
	public VisualRendererEngineException(string message)
		: base(message) {
	}

	/// <summary>Creates the exception over the failure that caused it.</summary>
	/// <param name="message">What is missing or went wrong, in words for the user.</param>
	/// <param name="innerException">The engine's own failure.</param>
	public VisualRendererEngineException(string message, Exception innerException)
		: base(message, innerException) {
	}
}

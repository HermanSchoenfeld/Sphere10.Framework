// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// What a native user interface implements to draw a bound form and to read back what the user entered. The contract is neutral
/// to the user interface, so a Blazor, WinForms or mobile renderer can be added without touching the form model. The web does not
/// use it, because the visual renderer draws a form one way from a visual model of its own.
/// </summary>
public interface IFormRenderer {

	/// <summary>Draws a bound form.</summary>
	/// <param name="form">The form <see cref="FormBinder"/> returned.</param>
	/// <param name="mode">What the form is for, which decides whether its fields can be changed.</param>
	void SetModel(Form form, FormMode mode);

	/// <summary>The values the user entered, by field identifier, each in the invariant format of its kind of field.</summary>
	FormValues GetUserInput();
}

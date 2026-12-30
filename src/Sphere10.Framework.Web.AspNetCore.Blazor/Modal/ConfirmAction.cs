// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.AspNetCore.Blazor.Modal;

/// <summary>
/// What the confirming button of a confirmation dialog does, which decides how the button is drawn.
/// </summary>
public enum ConfirmAction {
	/// <summary>
	/// An action that changes or adds something. The confirming button is drawn green, as it always was.
	/// </summary>
	Normal,

	/// <summary>
	/// An action that deletes, cancels, refunds or discards something. The confirming button is drawn red.
	/// </summary>
	Destructive
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// A form as <see cref="FormDesignerScreen"/> edits it and an <see cref="IFormDesignStore"/> keeps it: the name and description a product
/// lists it by, and its text.
/// </summary>
/// <param name="Name">The name the product lists the form by, which is not the name inside its text.</param>
/// <param name="Description">What the form is for, or an empty text.</param>
/// <param name="Markup">The form as markup or JSON, as the forms library reads it.</param>
public sealed record FormDesign(string Name, string Description, string Markup) {

	/// <summary>
	/// What the store knows the design by, such as the identifier of its row. Null while the design is not stored yet. The designer never
	/// reads it: it hands it back to the store with every save and fetch. Two designs are the same when their keys are equal, so a key is
	/// a value such as a number, a GUID or a text.
	/// </summary>
	public object Key { get; init; }

	/// <summary>Whether the store has the design, which is when it has a <see cref="Key"/>.</summary>
	public bool IsStored => Key != null;
}

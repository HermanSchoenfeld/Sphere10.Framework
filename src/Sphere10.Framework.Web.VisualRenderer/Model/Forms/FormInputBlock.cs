// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>A typed input of a form, whose <see cref="Kind"/> decides its control, in the way a <see cref="MediaBlock"/> carries a type.</summary>
public sealed record FormInputBlock : FormFieldBlock {
	/// <summary>The kind of input.</summary>
	public FormInputKind Kind { get; init; }

	/// <summary>The value written for reading, such as a date by the name of its month, which a form drawn as answers shows.</summary>
	public string DisplayValue { get; init; }
}

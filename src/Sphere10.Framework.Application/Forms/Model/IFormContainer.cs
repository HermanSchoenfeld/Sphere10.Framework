// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>A form control that holds other controls, such as a section, a row of columns, a column or a repeater.</summary>
public interface IFormContainer {

	/// <summary>The controls inside this one, in the order they are drawn.</summary>
	FormControl[] Fields { get; set; }
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;

namespace Sphere10.Framework.Application;

/// <summary>
/// A field that takes any number of its options, shown as a list of check boxes. Its value is the chosen option values, one per
/// line, as <see cref="FormValues.JoinList"/> writes them.
/// </summary>
public class FormCheckList : FormChoiceField {

	/// <inheritdoc />
	public override bool IsWellFormed(string value)
		=> Options.Length == 0 || FormValues.SplitList(value).All(chosen => Options.Any(option => option.Value == chosen));
}

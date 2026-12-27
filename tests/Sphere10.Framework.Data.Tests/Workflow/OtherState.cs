// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>A second state class with other members than <see cref="TestState"/>, for tests in which the layout of a store changes.</summary>
public class OtherState {

	/// <summary>A text the steps write.</summary>
	public string Text { get; set; }

	/// <summary>A number the steps count in.</summary>
	public int Number { get; set; }
}

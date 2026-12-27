// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Workflow.Tests;

/// <summary>
/// The state class of the stored fixture file. Its members are part of that file's layout, so they never change. A test of a new layout
/// gets a class of its own. Its full name is part of the layout too, as a product's state class is part of the files of its instances, so it
/// keeps the namespace of the test project that wrote the file before the library moved into Sphere10.Framework.Data.
/// </summary>
public class FixtureState {

	/// <summary>A text the build that wrote the file stored.</summary>
	public string Text { get; set; }

	/// <summary>A number the Poke trigger counts in.</summary>
	public int Number { get; set; }

	/// <summary>How long the sleeping instance sleeps.</summary>
	public System.TimeSpan Wait { get; set; }

	/// <summary>Whether the failing workflow's step throws.</summary>
	public bool Broken { get; set; }
}

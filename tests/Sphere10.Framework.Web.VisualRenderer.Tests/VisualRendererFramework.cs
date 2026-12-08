// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Starts the Framework with the renderer's module before the tests run and ends it after them, because renderers and catalogs read their themes
/// from the chain it starts.
/// </summary>
[SetUpFixture]
public sealed class VisualRendererFramework {

	private IDisposable _started;

	/// <summary>Starts the Framework with the built-in themes.</summary>
	[OneTimeSetUp]
	public void Start() => _started = Sphere10Framework.Instance.Build().AddModule<ModuleConfiguration>().Start();

	/// <summary>Ends the Framework after the tests.</summary>
	[OneTimeTearDown]
	public void End() => _started.Dispose();
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Application.Tests;

/// <summary>
/// A started Framework makes the object formatter its product registered current, and its end restores the default. The current
/// formatter is process-wide, so these tests do not run beside others.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ObjectTextFormatterModuleTests {
	/// <summary>The registered formatter writes every object while the Framework runs, and only then.</summary>
	[Test]
	public void TheRegisteredFormatterIsCurrentWhileTheFrameworkRuns() {
		// A product registers its formatter as a service, as SystemExpert does.
		var formatter = new ObjectTextFormatter();
		var framework = new Sphere10Framework()
			.Build()
			.AddServices(services => services.AddSingleton(formatter))
			.AddModule<ModuleConfiguration>();
		Assert.That(ObjectTextFormatter.Current, Is.SameAs(ObjectTextFormatter.Default));
		using (framework.Start())
			Assert.That(ObjectTextFormatter.Current, Is.SameAs(formatter));
		Assert.That(ObjectTextFormatter.Current, Is.SameAs(ObjectTextFormatter.Default));
	}
}

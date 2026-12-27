// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using File = System.IO.File;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>
/// What the forms fixtures share, which is the definition files under <c>Forms/Fixtures</c> and the services a host of the forms
/// module would build.
/// </summary>
internal static class FormFixtures {

	/// <summary>The forms written for these tests, each as an <c>.xml</c> and a <c>.json</c> file that say the same.</summary>
	public static readonly string[] PairedForms = ["ServicesEnquiry", "Membership", "Everything"];

	/// <summary>The folder the definition files are copied to beside the test assembly.</summary>
	public static string Folder => Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures");

	/// <summary>The SH2 definitions, converted to the module's vocabulary, as paths under <see cref="Folder"/>.</summary>
	public static string[] LegacyForms
		=> Directory.GetFiles(Path.Combine(Folder, "Legacy"), "*.xml").Select(path => "Legacy/" + Path.GetFileName(path)).Order().ToArray();

	/// <summary>The text of a fixture file.</summary>
	/// <param name="name">The file's path under <see cref="Folder"/>.</param>
	public static string ReadText(string name) => File.ReadAllText(Path.Combine(Folder, name));

	/// <summary>The definition a fixture file holds, in whichever syntax it is written.</summary>
	/// <param name="name">The file's path under <see cref="Folder"/>.</param>
	public static Form Read(string name) => FormMarkup.Read(ReadText(name));

	/// <summary>A form of one section that holds the given controls.</summary>
	/// <param name="fields">The controls of the section.</param>
	public static Form Form(params Block[] fields) => new() { Name = "test", Sections = [new Section { Children = fields }] };

	/// <summary>The field of a form with the given identifier.</summary>
	/// <param name="form">The form.</param>
	/// <param name="id">The identifier.</param>
	public static Field Field(this Form form, string id) => form.GetAllFields().Single(field => field.Id == id);

	/// <summary>The services of a host that uses the forms module. The host registers its own services first, as a product does.</summary>
	/// <param name="configure">Registers what the host itself supplies, or null for a host that supplies nothing.</param>
	public static ServiceProvider CreateServices(Action<IServiceCollection> configure = null) {
		// The module keeps whatever the host registered before it.
		var services = new ServiceCollection();
		configure?.Invoke(services);
		services.AddFormServices();
		return services.BuildServiceProvider();
	}
}

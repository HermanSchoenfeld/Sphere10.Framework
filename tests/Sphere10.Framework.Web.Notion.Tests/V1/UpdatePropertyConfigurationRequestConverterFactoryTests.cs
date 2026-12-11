// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// A property update held as <see cref="IUpdatePropertyConfigurationRequest"/> is still written by the converter of its own property
/// type, alone or as a value of a dictionary, so the name and the property's configuration land in one JSON object. The cases follow
/// the converter factory tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class UpdatePropertyConfigurationRequestConverterFactoryTests {

	/// <summary>A select update held by its interface is written with its name, description and options.</summary>
	[Test]
	public void SelectUpdateHeldByItsInterfaceIsWrittenWithItsOptions() {
		// A select update with one green option, seen only as the interface.
		IUpdatePropertyConfigurationRequest request = new UpdatePropertyConfigurationRequest<SelectDataSourcePropertyConfigRequest> {
			Name = "Status",
			PropertyRequest = new SelectDataSourcePropertyConfigRequest {
				Description = "Task status",
				Select = new SelectDataSourcePropertyConfigRequest.SelectOptions {
					Options = new List<SelectOptionRequest> { new SelectOptionRequest { Name = "Done", Color = "green" } }
				}
			}
		};
		var json = JsonConvert.SerializeObject(request);

		// The name stands beside the select configuration and its option.
		Assert.That(json, Does.Contain("\"name\":\"Status\""));
		Assert.That(json, Does.Contain("\"description\":\"Task status\""));
		Assert.That(json, Does.Contain("\"select\""));
		Assert.That(json, Does.Contain("\"options\""));
		Assert.That(json, Does.Contain("\"Done\""));
		Assert.That(json, Does.Contain("\"green\""));
	}

	/// <summary>A title update held by its interface is written with its name, description and title member.</summary>
	[Test]
	public void TitleUpdateHeldByItsInterfaceIsWrittenWithItsTitle() {
		// A title update, seen only as the interface.
		IUpdatePropertyConfigurationRequest request = new UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest> {
			Name = "Task Name",
			PropertyRequest = new TitleDataSourcePropertyConfigRequest { Description = "Name of the task" }
		};
		var json = JsonConvert.SerializeObject(request);

		// The name stands beside the title configuration.
		Assert.That(json, Does.Contain("\"name\":\"Task Name\""));
		Assert.That(json, Does.Contain("\"description\":\"Name of the task\""));
		Assert.That(json, Does.Contain("\"title\""));
	}

	/// <summary>Every update of a dictionary is written under its key by the converter of its own property type.</summary>
	[Test]
	public void UpdatesOfADictionaryAreEachWrittenByTheirOwnConverter() {
		// A select update and a title update by property name.
		var properties = new Dictionary<string, IUpdatePropertyConfigurationRequest> {
			{
				"Status",
				new UpdatePropertyConfigurationRequest<SelectDataSourcePropertyConfigRequest> {
					Name = "Status",
					PropertyRequest = new SelectDataSourcePropertyConfigRequest { Description = "Task status" }
				}
			},
			{
				"Title",
				new UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest> {
					Name = "Task Name",
					PropertyRequest = new TitleDataSourcePropertyConfigRequest { Description = "Name of the task" }
				}
			}
		};
		var json = JsonConvert.SerializeObject(properties);

		// Both keys, both descriptions and both property types are written.
		Assert.That(json, Does.Contain("\"Status\""));
		Assert.That(json, Does.Contain("\"Title\""));
		Assert.That(json, Does.Contain("\"Task status\""));
		Assert.That(json, Does.Contain("\"Name of the task\""));
		Assert.That(json, Does.Contain("\"select\""));
		Assert.That(json, Does.Contain("\"title\""));
	}
}

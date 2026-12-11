// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="UpdatePropertyConfigurationRequest{T}"/> is written as one flat JSON object, the new name beside the members of the
/// property's configuration, with whatever is missing left out, and its converter only writes. The cases follow the serialization
/// tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class UpdatePropertyConfigurationRequestSerializationTests {

	/// <summary>The members of the property's configuration are written beside the name, not under a member of their own.</summary>
	[Test]
	public void PropertyRequestIsFlattenedIntoTheRequest() {
		// A renamed title property with a description and a configuration.
		var request = new UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest> {
			Name = "Test Property Name",
			PropertyRequest = new TitleDataSourcePropertyConfigRequest {
				Type = "title",
				Description = "Test description",
				Title = new Dictionary<string, object> { { "some_title_config", "value" } }
			}
		};
		var json = JsonConvert.SerializeObject(request);

		// The name and the configuration's members are written, and no member holds the configuration as a whole.
		Assert.That(json, Does.Contain("\"name\":\"Test Property Name\""));
		Assert.That(json, Does.Contain("\"type\":\"title\""));
		Assert.That(json, Does.Contain("\"description\":\"Test description\""));
		Assert.That(json, Does.Contain("\"title\":{\"some_title_config\":\"value\"}"));
		Assert.That(json, Does.Not.Contain("\"PropertyRequest\""));
		Assert.That(json, Does.Not.Contain("\"propertyRequest\""));
	}

	/// <summary>A request without a configuration is written as its name alone.</summary>
	[Test]
	public void OnlyTheNameIsWrittenWithoutAPropertyRequest() {
		// A rename and nothing else.
		var request = new UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest> { Name = "Test Property Name", PropertyRequest = null };
		var json = JsonConvert.SerializeObject(request);

		// Only the name is written.
		Assert.That(json, Does.Contain("\"name\":\"Test Property Name\""));
		Assert.That(json, Does.Not.Contain("\"type\""));
		Assert.That(json, Does.Not.Contain("\"description\""));
		Assert.That(json, Does.Not.Contain("\"title\""));
		Assert.That(json, Does.Not.Contain("\"PropertyRequest\""));
		Assert.That(json, Does.Not.Contain("\"propertyRequest\""));
	}

	/// <summary>A request without a name is written as its configuration's members alone.</summary>
	[Test]
	public void OnlyThePropertyRequestIsWrittenWithoutAName() {
		// A configuration and no rename.
		var request = new UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest> {
			Name = null,
			PropertyRequest = new TitleDataSourcePropertyConfigRequest {
				Type = "title",
				Description = "Test description",
				Title = new Dictionary<string, object> { { "some_title_config", "value" } }
			}
		};
		var json = JsonConvert.SerializeObject(request);

		// The configuration's members are written and no name.
		Assert.That(json, Does.Not.Contain("\"name\""));
		Assert.That(json, Does.Contain("\"type\":\"title\""));
		Assert.That(json, Does.Contain("\"description\":\"Test description\""));
		Assert.That(json, Does.Contain("\"title\":{\"some_title_config\":\"value\"}"));
		Assert.That(json, Does.Not.Contain("\"PropertyRequest\""));
		Assert.That(json, Does.Not.Contain("\"propertyRequest\""));
	}

	/// <summary>A request with neither a name nor a configuration is written as an empty object.</summary>
	[Test]
	public void AnEmptyObjectIsWrittenWithoutNameAndPropertyRequest() {
		// A request that changes nothing.
		var request = new UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest> { Name = null, PropertyRequest = null };
		var json = JsonConvert.SerializeObject(request);

		// The object is empty.
		Assert.That(json, Is.EqualTo("{}"));
	}

	/// <summary>A configuration of another property type is flattened the same way.</summary>
	[Test]
	public void ACheckboxPropertyRequestIsFlattened() {
		// A renamed checkbox property with a description and a configuration.
		var request = new UpdatePropertyConfigurationRequest<CheckboxDataSourcePropertyConfigRequest> {
			Name = "Checkbox Property",
			PropertyRequest = new CheckboxDataSourcePropertyConfigRequest {
				Type = "checkbox",
				Description = "Checkbox description",
				Checkbox = new Dictionary<string, object> { { "checkbox_config", true } }
			}
		};
		var json = JsonConvert.SerializeObject(request);

		// The name and the checkbox configuration's members are written side by side.
		Assert.That(json, Does.Contain("\"name\":\"Checkbox Property\""));
		Assert.That(json, Does.Contain("\"type\":\"checkbox\""));
		Assert.That(json, Does.Contain("\"description\":\"Checkbox description\""));
		Assert.That(json, Does.Contain("\"checkbox\":{\"checkbox_config\":true}"));
		Assert.That(json, Does.Not.Contain("\"PropertyRequest\""));
	}

	/// <summary>The additional data of a configuration is written as members of the request itself.</summary>
	[Test]
	public void AdditionalDataOfThePropertyRequestIsWrittenAsMembers() {
		// A title configuration that carries two members the model does not know.
		var request = new UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest> {
			Name = "Test Property",
			PropertyRequest = new TitleDataSourcePropertyConfigRequest {
				Type = "title",
				Description = "Test description",
				Title = new Dictionary<string, object> { { "some_title_config", "value" } },
				AdditionalData = new Dictionary<string, object> { { "custom_field", "custom_value" }, { "another_field", 42 } }
			}
		};
		var json = JsonConvert.SerializeObject(request);

		// The two extra members are written beside the known ones, and the dictionary that held them is not.
		Assert.That(json, Does.Contain("\"name\":\"Test Property\""));
		Assert.That(json, Does.Contain("\"type\":\"title\""));
		Assert.That(json, Does.Contain("\"description\":\"Test description\""));
		Assert.That(json, Does.Contain("\"title\":{\"some_title_config\":\"value\"}"));
		Assert.That(json, Does.Contain("\"custom_field\":\"custom_value\""));
		Assert.That(json, Does.Contain("\"another_field\":42"));
		Assert.That(json, Does.Not.Contain("\"PropertyRequest\""));
		Assert.That(json, Does.Not.Contain("\"AdditionalData\""));
	}

	/// <summary>A configuration with a nested object is written with that object and its additional data.</summary>
	[Test]
	public void ANestedConfigurationIsWrittenWithItsAdditionalData() {
		// A unique ID property whose configuration has a prefix and a member the model does not know.
		var request = new UpdatePropertyConfigurationRequest<UniqueIdDataSourcePropertyConfigRequest> {
			Name = "Unique ID Property",
			PropertyRequest = new UniqueIdDataSourcePropertyConfigRequest {
				Type = "unique_id",
				Description = "Unique ID description",
				UniqueId = new UniqueIdDataSourcePropertyConfigRequest.UniqueIdConfiguration {
					Prefix = "TEST-",
					AdditionalData = new Dictionary<string, object> { { "nested_field", "nested_value" } }
				}
			}
		};
		var json = JsonConvert.SerializeObject(request);

		// The nested object is written with its prefix and its extra member.
		Assert.That(json, Does.Contain("\"name\":\"Unique ID Property\""));
		Assert.That(json, Does.Contain("\"type\":\"unique_id\""));
		Assert.That(json, Does.Contain("\"description\":\"Unique ID description\""));
		Assert.That(json, Does.Contain("\"unique_id\":"));
		Assert.That(json, Does.Contain("\"prefix\":\"TEST-\""));
		Assert.That(json, Does.Contain("\"nested_field\":\"nested_value\""));
		Assert.That(json, Does.Not.Contain("\"PropertyRequest\""));
	}

	/// <summary>The converter declares that it does not read.</summary>
	[Test]
	public void TheConverterDoesNotSupportReading() {
		// The converter of a title update.
		var converter = new UpdatePropertyConfigurationRequestConverter<TitleDataSourcePropertyConfigRequest>();

		// Reading is declared as unsupported.
		Assert.That(converter.CanRead, Is.False);
	}

	/// <summary>Reading through the converter fails as not implemented.</summary>
	[Test]
	public void ReadingThroughTheConverterIsNotImplemented() {
		// The converter of a title update.
		var converter = new UpdatePropertyConfigurationRequestConverter<TitleDataSourcePropertyConfigRequest>();

		// A read is refused whatever it is given.
		Assert.That(
			() => converter.ReadJson(null, typeof(UpdatePropertyConfigurationRequest<TitleDataSourcePropertyConfigRequest>), null, false, new JsonSerializer()),
			Throws.TypeOf<NotImplementedException>()
		);
	}
}

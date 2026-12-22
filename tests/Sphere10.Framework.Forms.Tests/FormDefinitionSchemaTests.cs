// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using NUnit.Framework;
using Sphere10.Framework.Communications;
using Sphere10.Framework.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;
using File = System.IO.File;
using Section = Sphere10.Framework.Web.VisualRenderer.Forms.Section;

namespace Sphere10.Framework.Forms.Tests;

/// <summary>
/// The JSON Schema file published with the forms module states the same vocabulary as the model. A member added to one side only
/// fails here, so an editor that validates against the schema never refuses what the module reads.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormDefinitionSchemaTests {

	/// <summary>The controls and rules the model declares, each with the name of its schema definition and its discriminator.</summary>
	public static IEnumerable<TestCaseData> TypedDefinitions
		=> typeof(Block).GetCustomAttributes<JsonSubTypeAttribute>(false)
			.Select(subType => new TestCaseData((string)subType.DiscriminatorValue, (string)subType.DiscriminatorValue, subType.SubType))
			.Concat(typeof(Rule).GetCustomAttributes<JsonSubTypeAttribute>(false)
				.Select(subType => new TestCaseData(subType.DiscriminatorValue + "Rule", (string)subType.DiscriminatorValue, subType.SubType)));

	/// <summary>A control or rule has a definition of its own, closed to other members, that lists its type and its members.</summary>
	[TestCaseSource(nameof(TypedDefinitions))]
	public void AControlOrRuleIsDefinedWithItsMembers(string definitionName, string discriminator, Type type) {
		// Find the definition of the type.
		var definition = (JObject)ReadSchema()["$defs"][definitionName];
		var properties = (JObject)definition["properties"];

		// It names the discriminator, lists exactly the members the model writes and takes no others.
		Assert.That((string)properties["type"]["const"], Is.EqualTo(discriminator));
		Assert.That(properties.Properties().Select(property => property.Name).Where(name => name != "type"), Is.EquivalentTo(ListMembers(type)));
		Assert.That((bool)definition["additionalProperties"], Is.False);
		Assert.That(definition["required"].Values<string>(), Does.Contain("type"));
	}

	/// <summary>The parts of a definition that have no type of their own list their members too.</summary>
	[TestCase("option", typeof(Option))]
	[TestCase("dataSource", typeof(DataSource))]
	[TestCase("validationRules", typeof(ValidationRules))]
	[TestCase("submit", typeof(Submit))]
	public void APartIsDefinedWithItsMembers(string definitionName, Type type) {
		// Find the definition of the part.
		var definition = (JObject)ReadSchema()["$defs"][definitionName];

		// It lists exactly the members the model writes and takes no others.
		Assert.That(((JObject)definition["properties"]).Properties().Select(property => property.Name), Is.EquivalentTo(ListMembers(type)));
		Assert.That((bool)definition["additionalProperties"], Is.False);
	}

	/// <summary>The root lists the members of a definition, and a top section may leave its type out.</summary>
	[Test]
	public void TheRootIsDefinedWithItsMembers() {
		// The root and the section it holds.
		var schema = ReadSchema();
		var section = (JObject)schema["properties"]["sections"]["items"];

		// The root's members are the definition's, and a section there has a section's members.
		Assert.That(((JObject)schema["properties"]).Properties().Select(property => property.Name), Is.EquivalentTo(ListMembers(typeof(Form))));
		Assert.That((bool)schema["additionalProperties"], Is.False);
		Assert.That(((JObject)section["properties"]).Properties().Select(property => property.Name).Where(name => name != "type"),
			Is.EquivalentTo(ListMembers(typeof(Section))));
		Assert.That(section["required"], Is.Null);
	}

	/// <summary>A control is one of every kind of control, and a rule one of every kind of rule.</summary>
	[TestCase("control", typeof(Block), "")]
	[TestCase("rule", typeof(Rule), "Rule")]
	public void EveryKindIsOneOfTheChoices(string definitionName, Type baseType, string suffix) {
		// The choices the schema offers and the kinds the model declares.
		var offered = ReadSchema()["$defs"][definitionName]["oneOf"].Select(choice => (string)choice["$ref"]);
		var declared = baseType.GetCustomAttributes<JsonSubTypeAttribute>(false).Select(subType => $"#/$defs/{subType.DiscriminatorValue}{suffix}");

		// They are the same.
		Assert.That(offered, Is.EquivalentTo(declared));
	}

	/// <summary>The values the schema allows for an enumeration are the names the model writes.</summary>
	[TestCase("textBox", "display", typeof(FormDisplayPolicy))]
	[TestCase("checkBox", "convention", typeof(FormCheckBoxDisplayConvention))]
	[TestCase("dataSource", "resolve", typeof(FormDataSourceResolve))]
	public void AnEnumerationListsTheNamesTheModelWrites(string definitionName, string member, Type enumeration) {
		// The values the schema allows for the member.
		var allowed = ReadSchema()["$defs"][definitionName]["properties"][member]["enum"].Values<string>();

		// They are the enumeration's names in camel case.
		Assert.That(allowed, Is.EquivalentTo(Enum.GetNames(enumeration).Select(name => name.ToCamelCase())));
	}

	/// <summary>Every definition a reference names exists.</summary>
	[Test]
	public void EveryReferenceResolves() {
		// Collect the references and the definitions.
		var schema = ReadSchema();
		var references = schema.Descendants().OfType<JProperty>().Where(property => property.Name == "$ref").Select(property => (string)property.Value)
			.Distinct().ToArray();
		var definitions = ((JObject)schema["$defs"]).Properties().Select(property => "#/$defs/" + property.Name).ToArray();

		// No reference points at nothing.
		Assert.That(references, Is.Not.Empty);
		Assert.That(references, Is.SubsetOf(definitions));
	}

	// The schema file, which the test project copies from the module's folder.
	private static JObject ReadSchema() => JObject.Parse(FormFixtures.ReadText("form-definition.schema.json"));

	// The JSON names of the members the serializer writes for a type.
	private static string[] ListMembers(Type type)
		=> ((JsonObjectContract)JsonSerializer.CreateDefault().ContractResolver.ResolveContract(type)).Properties.Where(property => !property.Ignored)
			.Select(property => property.PropertyName).ToArray();
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// Each database property class states the type name Notion uses for it, by which a reply's properties are read as their classes.
/// The cases follow the property tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class PropertyTests {

	/// <summary>A new property of a class has the type name of that class.</summary>
	[TestCase(typeof(CheckboxProperty), PropertyType.CheckboxValue)]
	[TestCase(typeof(CreatedByProperty), PropertyType.CreatedByValue)]
	[TestCase(typeof(CreatedTimeProperty), PropertyType.CreatedTimeValue)]
	[TestCase(typeof(DateProperty), PropertyType.DateValue)]
	[TestCase(typeof(EmailProperty), PropertyType.EmailValue)]
	[TestCase(typeof(FilesProperty), PropertyType.FilesValue)]
	[TestCase(typeof(FormulaProperty), PropertyType.FormulaValue)]
	[TestCase(typeof(LastEditedByProperty), PropertyType.LastEditedByValue)]
	[TestCase(typeof(LastEditedTimeProperty), PropertyType.LastEditedTimeValue)]
	[TestCase(typeof(NumberProperty), PropertyType.NumberValue)]
	[TestCase(typeof(PeopleProperty), PropertyType.PeopleValue)]
	[TestCase(typeof(PhoneNumberProperty), PropertyType.PhoneNumberValue)]
	[TestCase(typeof(RelationProperty), PropertyType.RelationValue)]
	[TestCase(typeof(RichTextProperty), PropertyType.RichTextValue)]
	[TestCase(typeof(RollupProperty), PropertyType.RollupValue)]
	[TestCase(typeof(SelectProperty), PropertyType.SelectValue)]
	[TestCase(typeof(TitleProperty), PropertyType.TitleValue)]
	[TestCase(typeof(UrlProperty), PropertyType.UrlValue)]
	[TestCase(typeof(UniqueIdProperty), PropertyType.UniqueIdValue)]
	[TestCase(typeof(ButtonProperty), PropertyType.ButtonValue)]
	public void PropertyClassStatesItsTypeName(Type propertyClass, string expectedTypeName) {
		// Create a property of the class without setting anything.
		var property = (Property)Activator.CreateInstance(propertyClass);

		// Its type is the name Notion uses.
		Assert.That(property.Type.ToString(), Is.EqualTo(expectedTypeName));
	}
}

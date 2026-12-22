// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ContainerColorRenderingTests {
	[TestCaseSource(nameof(ColoredParents))]
	public void TableAndListsInheritTheirNearestColoredAncestor(Container parent) {
		parent = parent with { Children = [new Group { Children = Containers() }] };
		var parsed = Render(parent is ListItem item ? (Block)new BulletedList { Items = [item] } : parent);
		foreach (var container in parsed.QuerySelectorAll("table, #bullets, #numbered"))
			Assert.That(container.ClassList, Does.Contain("ln-color-blue-background"));
		Assert.That(parsed.QuerySelectorAll("table, #bullets, #numbered").Length, Is.EqualTo(3));
	}

	[TestCase(Color.Default, "default")]
	[TestCase(Color.GreenBackground, "green-background")]
	public void NearestParentColorOverridesTheOuterCallout(Color color, string expectedColor) {
		var parent = new Callout {
			Color = Color.BlueBackground,
			Children = [new Paragraph { Color = color, Children = Containers() }]
		};
		var parsed = Render(parent);
		foreach (var container in parsed.QuerySelectorAll("table, #bullets, #numbered"))
			Assert.That(container.ClassList, Does.Contain("ln-color-" + expectedColor));
		Assert.That(parsed.QuerySelectorAll("table, #bullets, #numbered").Length, Is.EqualTo(3));
	}

	[Test]
	public void StandaloneContainersHaveDefaultColorInsteadOfAnUnresolvedToken() {
		var parsed = Render(Containers());
		foreach (var container in parsed.QuerySelectorAll("table, #bullets, #numbered")) {
			Assert.That(container.ClassList, Does.Contain("ln-color-default"));
			Assert.That(container.ClassName, Does.Not.Contain("{color}"));
		}
		Assert.That(parsed.QuerySelectorAll("table, #bullets, #numbered").Length, Is.EqualTo(3));
	}

	[Test]
	public void ExplicitListColorOverridesItsAncestor([Values(ListType.Bulleted, ListType.Numbered)] ListType type) {
		var parsed = Render(new Callout {
			Color = Color.BlueBackground,
			Children = [CreateList(type, "colored-list", Color.RedBackground, [new ListItem { Content = ["Item"] }])]
		});
		Assert.That(parsed.QuerySelector("#colored-list").ClassList, Does.Contain("ln-color-red-background"));
	}

	[TestCase("default")]
	[TestCase("green-background")]
	[TestCase("custom-theme-color")]
	public void AmbientColorOverridesTheVisualAncestor(string ambientColor) {
		var document = new Page {
			Frame = false,
			Tokens = [new Token { Name = "color", Value = ambientColor }],
			Children = [new Callout { Color = Color.BlueBackground, Children = Containers() }]
		};
		var html = new HtmlRenderer().Render(document, RendererTestData.CreateOptions()).Html;
		var parsed = new HtmlParser().ParseDocument(html);
		var containers = parsed.QuerySelectorAll("table, #bullets, #numbered");
		Assert.That(containers.Length, Is.EqualTo(3));
		foreach (var container in containers)
			Assert.That(container.ClassList, Does.Contain("ln-color-" + ambientColor));
	}

	[Test]
	public void ExplicitListColorOverridesTheAmbientColor([Values(ListType.Bulleted, ListType.Numbered)] ListType type) {
		var document = new Page {
			Frame = false,
			Tokens = [new Token { Name = "color", Value = "default" }],
			Children = [new Callout {
				Color = Color.BlueBackground,
				Children = [CreateList(type, "explicit-color", Color.RedBackground, [new ListItem { Content = ["Item"] }])]
			}]
		};
		var html = new HtmlRenderer().Render(document, RendererTestData.CreateOptions()).Html;
		var parsed = new HtmlParser().ParseDocument(html);
		Assert.That(parsed.QuerySelector("#explicit-color").ClassList, Does.Contain("ln-color-red-background"));
	}

	[Test]
	public void ColorDoesNotLeakFromACompletedSiblingCallout() {
		var parsed = Render(
			new Callout { Color = Color.BlueBackground, Children = [new Table()] },
			new Table()
		);
		var tables = parsed.QuerySelectorAll("table");
		Assert.That(tables.Length, Is.EqualTo(2));
		Assert.That(tables[0].ClassList, Does.Contain("ln-color-blue-background"));
		Assert.That(tables[1].ClassList, Does.Contain("ln-color-default"));
	}

	public static IEnumerable<TestCaseData> ColoredParents() {
		yield return new TestCaseData(new Callout { Color = Color.BlueBackground }).SetName("ContainersInheritCalloutColor");
		yield return new TestCaseData(new Quote { Color = Color.BlueBackground }).SetName("ContainersInheritQuoteColor");
		yield return new TestCaseData(new Paragraph { Color = Color.BlueBackground }).SetName("ContainersInheritParagraphColor");
		yield return new TestCaseData(new Heading { Color = Color.BlueBackground, Toggleable = true }).SetName("ContainersInheritHeadingColor");
		yield return new TestCaseData(new ToDo { Color = Color.BlueBackground }).SetName("ContainersInheritToDoColor");
		yield return new TestCaseData(new Toggle { Color = Color.BlueBackground }).SetName("ContainersInheritToggleColor");
		yield return new TestCaseData(new ListItem { Color = Color.BlueBackground }).SetName("ContainersInheritListItemColor");
	}

	private static Block[] Containers() => [
		new Table {
			ColumnCount = 1,
			Rows = [new TableRow { Cells = [new TableCell { Content = ["Cell"] }] }]
		},
		new BulletedList {
			Id = "bullets",
			Items = [new ListItem { Content = ["Bullet"] }]
		},
		new NumberedList {
			Id = "numbered",
			Items = [new ListItem { Content = ["Number"] }]
		}
	];

	// A list of either kind, as the old model's list type chose.
	private static Block CreateList(ListType type, string id, Color color, ListItem[] items) => type switch {
		ListType.Numbered => new NumberedList { Id = id, Color = color, Items = items },
		_ => new BulletedList { Id = id, Color = color, Items = items }
	};

	private static IDocument Render(params Block[] nodes) {
		var document = new Page { Frame = false, Children = nodes };
		var html = new HtmlRenderer().Render(document, RendererTestData.CreateOptions()).Html;
		return new HtmlParser().ParseDocument(html);
	}

	#region Inner Types

	/// <summary>The kind of a list a test draws.</summary>
	public enum ListType {
		Bulleted,
		Numbered
	}

	#endregion
}

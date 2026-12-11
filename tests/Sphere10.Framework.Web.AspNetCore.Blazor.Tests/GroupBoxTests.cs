// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Controls;

namespace Sphere10.Framework.Web.AspNetCore.Blazor.Tests;

/// <summary>
/// Verifies <see cref="GroupBox"/>: a fieldset whose legend shows the caption, which alone names the group, with optional commands at
/// the legend's right, the content inside and the caller's attributes and classes on the fieldset.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class GroupBoxTests {

	[Test]
	public async Task TheCaptionIsTheLegendAndNamesTheGroup() {
		var html = await RenderGroupBoxAsync("Workspace Capacity", content: Text("<p>inside</p>"));
		var match = Regex.Match(html, "^<fieldset\\b(?<fieldset>[^>]*)>\\s*<legend\\b[^>]*class=\"sphere10-group-box-legend\"[^>]*>\\s*"
			+ "<span\\b(?<caption>[^>]*)>Workspace Capacity</span>\\s*</legend>\\s*<p>inside</p>\\s*</fieldset>$");
		Assert.That(match.Success, Is.True, html);
		Assert.That(match.Groups["fieldset"].Value, Does.Contain("class=\"sphere10-group-box\""));
		var captionId = Regex.Match(match.Groups["caption"].Value, "id=\"(?<id>[^\"]+)\"").Groups["id"].Value;
		Assert.That(captionId, Is.Not.Empty);
		Assert.That(match.Groups["caption"].Value, Does.Contain("class=\"sphere10-group-box-caption\""));
		Assert.That(match.Groups["fieldset"].Value, Does.Contain($"aria-labelledby=\"{captionId}\""), "The caption alone names the group.");
		Assert.That(html, Does.Not.Contain("sphere10-group-box-commands"), "No commands area without commands.");
	}

	[Test]
	public async Task CommandsFollowTheCaptionInTheLegendButNotInTheGroupsName() {
		var html = await RenderGroupBoxAsync("License Template", commands: Text("<button type=\"button\" aria-label=\"Change\">C</button>"));
		var legend = Regex.Match(html, "<legend\\b[^>]*>(?<legend>.*)</legend>", RegexOptions.Singleline).Groups["legend"].Value;
		Assert.That(Regex.IsMatch(legend, "^\\s*<span\\b[^>]*class=\"sphere10-group-box-caption\"[^>]*>License Template</span>\\s*"
			+ "<span\\b[^>]*class=\"sphere10-group-box-commands\"[^>]*>\\s*<button type=\"button\" aria-label=\"Change\">C</button>\\s*</span>\\s*$"), Is.True, legend);
		var captionId = Regex.Match(legend, "id=\"(?<id>[^\"]+)\"").Groups["id"].Value;
		Assert.That(html, Does.Contain($"aria-labelledby=\"{captionId}\""));
	}

	[Test]
	public async Task AdditionalAttributesAndClassesGoOnTheFieldset() {
		var html = await RenderGroupBoxAsync("Review Workspace", attributes: new Dictionary<string, object> {
			["class"] = "workspace-review",
			["id"] = "review",
			["data-testid"] = "review-box",
			["disabled"] = true
		});
		var fieldset = Regex.Match(html, "^<fieldset\\b[^>]*>").Value;
		Assert.That(fieldset, Does.Contain("class=\"sphere10-group-box workspace-review\"").And.Contain("id=\"review\"")
			.And.Contain("data-testid=\"review-box\"").And.Contain("disabled"));
		Assert.That(Regex.Matches(fieldset, "\\bclass=").Count, Is.EqualTo(1), "The caller's class merges with the group box's own.");
	}

	[Test]
	public async Task EachGroupBoxHasItsOwnCaptionId() {
		var html = await RenderAsync(builder => {
			builder.AddContent(0, GroupBoxFragment("First", null, null, null));
			builder.AddContent(1, GroupBoxFragment("Second", null, null, null));
		});
		var ids = Regex.Matches(html, "aria-labelledby=\"(?<id>[^\"]+)\"");
		Assert.That(ids, Has.Count.EqualTo(2));
		Assert.That(ids[0].Groups["id"].Value, Is.Not.EqualTo(ids[1].Groups["id"].Value));
	}

	[Test]
	public void AGroupBoxRequiresACaption() =>
		Assert.That(async () => await RenderGroupBoxAsync(" "), Throws.InstanceOf<ArgumentException>());

	// Renders one GroupBox.
	private static Task<string> RenderGroupBoxAsync(string caption, RenderFragment content = null, RenderFragment commands = null,
		IReadOnlyDictionary<string, object> attributes = null) =>
		RenderAsync(GroupBoxFragment(caption, content, commands, attributes));

	// A GroupBox with the given parameters.
	private static RenderFragment GroupBoxFragment(string caption, RenderFragment content, RenderFragment commands,
		IReadOnlyDictionary<string, object> attributes) => builder => {
		builder.OpenComponent<GroupBox>(0);
		builder.AddAttribute(1, nameof(GroupBox.Caption), caption);
		if (content != null)
			builder.AddAttribute(2, nameof(GroupBox.ChildContent), content);
		if (commands != null)
			builder.AddAttribute(3, nameof(GroupBox.Commands), commands);
		if (attributes != null)
			builder.AddMultipleAttributes(4, attributes);
		builder.CloseComponent();
	};

	// A fragment of fixed markup.
	private static RenderFragment Text(string markup) => builder => builder.AddMarkupContent(0, markup);

	// Renders a fragment and returns its markup.
	private static async Task<string> RenderAsync(RenderFragment fragment) {
		await using var provider = new ServiceCollection().AddLogging().BuildServiceProvider();
		await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
		return await renderer.Dispatcher.InvokeAsync(async () => {
			var rendered = await renderer.RenderComponentAsync<FragmentHost>(ParameterView.FromDictionary(new Dictionary<string, object> {
				[nameof(FragmentHost.Content)] = fragment
			}));
			await rendered.QuiescenceTask;
			return rendered.ToHtmlString().Trim();
		});
	}

	#region Inner Types

	/// <summary>Renders a supplied fragment as its whole content.</summary>
	private sealed class FragmentHost : ComponentBase {
		[Parameter] public RenderFragment Content { get; set; }

		protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Content);
	}

	#endregion
}

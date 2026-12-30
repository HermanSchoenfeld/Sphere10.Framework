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
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using NUnit.Framework;
using Sphere10.Framework.Web.AspNetCore.Blazor.Modal;
using Sphere10.Framework.Web.AspNetCore.Blazor.UI.Dialogs;
using HostHarness = Sphere10.Framework.Web.AspNetCore.Blazor.Tests.ModalBackdropDismissalTests.HostHarness;

namespace Sphere10.Framework.Web.AspNetCore.Blazor.Tests;

/// <summary>Verifies the buttons of the confirmation dialog that <see cref="ViewService"/> shows and what each one answers.</summary>
/// <remarks>
/// A confirmation of an action that itself cancels something reads badly with a second button called Cancel, so a caller can name
/// that button (owner, 28 December 2026). The other overloads keep calling it Cancel.
/// </remarks>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class ConfirmDialogTests {

	[TestCase(false)]
	[TestCase(true)]
	public Task TheSecondButtonIsCancelUnlessTheCallerNamesIt(bool withToken) => RunAsync(async (views, components, html) => {
		var answer = withToken
			? views.ConfirmDialogAsync("Delete", "Delete this record?", "Delete", CancellationToken.None)
			: views.ConfirmDialogAsync("Delete", "Delete this record?", "Delete");
		var dialog = await ShownAsync(components);
		Assert.That(Buttons(html()), Is.EqualTo(new[] { "Cancel", "Delete" }));
		dialog.Cancel();
		Assert.That(await answer.WaitAsync(TimeSpan.FromSeconds(5)), Is.False);
	});

	[TestCase(false, false)]
	[TestCase(false, true)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public Task ANamedSecondButtonDeclinesAndTheFirstStillConfirms(bool withToken, bool confirm) => RunAsync(async (views, components, html) => {
		var answer = withToken
			? views.ConfirmDialogAsync("Cancel Subscription", "Cancel the subscription at the end of the period?", "Cancel Subscription", "Keep Subscription", CancellationToken.None)
			: views.ConfirmDialogAsync("Cancel Subscription", "Cancel the subscription at the end of the period?", "Cancel Subscription", "Keep Subscription");
		var dialog = await ShownAsync(components);
		Assert.That(Buttons(html()), Is.EqualTo(new[] { "Keep Subscription", "Cancel Subscription" }), "The declining button keeps its place before the confirming one.");
		if (confirm)
			await dialog.Ok();
		else
			dialog.Cancel();
		Assert.That(await answer.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(confirm));
	});

	[TestCase(null)]
	[TestCase("")]
	[TestCase(" ")]
	public Task ANamedSecondButtonNeedsAName(string cancelText) => RunAsync(async (views, components, _) => {
		await Assert.ThatAsync(async () => await views.ConfirmDialogAsync("Delete", "Delete this record?", "Delete", cancelText), Throws.InstanceOf<ArgumentException>());
		Assert.That(components.All<Confirm>(), Is.Empty, "No dialog is shown for a button without a name.");
	});

	/// <summary>
	/// The confirming button was green whatever it did, also for an action that cancels or deletes (owner, 28 December 2026). A caller
	/// marks such an action, and its button is red. Every other call keeps the green button.
	/// </summary>
	[TestCase(false, false)]
	[TestCase(true, false)]
	[TestCase(true, true)]
	public Task ADestructiveActionDrawsTheConfirmingButtonRedAndAnyOtherGreen(bool destructive, bool withToken) => RunAsync(async (views, components, html) => {
		var answer = !destructive
			? views.ConfirmDialogAsync("Refund Payment", "Refund the payment to the customer?", "Refund Payment", "Keep Payment")
			: withToken
				? views.ConfirmDialogAsync("Refund Payment", "Refund the payment to the customer?", "Refund Payment", "Keep Payment", ConfirmAction.Destructive, CancellationToken.None)
				: views.ConfirmDialogAsync("Refund Payment", "Refund the payment to the customer?", "Refund Payment", "Keep Payment", ConfirmAction.Destructive);
		var dialog = await ShownAsync(components);
		var footer = Regex.Match(html(), "class=\"modal-footer\".*", RegexOptions.Singleline).Value;
		var classes = Regex.Match(footer, "<button\\b[^>]*class=\"(?<classes>[^\"]*)\"[^>]*>\\s*Refund Payment\\s*</button>").Groups["classes"].Value.Split(' ');
		Assert.That(classes, destructive ? Does.Contain("btn-danger").And.Not.Contain("btn-success") : Does.Contain("btn-success").And.Not.Contain("btn-danger"));
		Assert.That(Buttons(html()), Is.EqualTo(new[] { "Keep Payment", "Refund Payment" }), "The mark changes the colour alone.");
		await dialog.Ok();
		Assert.That(await answer.WaitAsync(TimeSpan.FromSeconds(5)), Is.True);
	});

	/// <summary>
	/// A confirmation was a small modal, which broke an ordinary sentence into four lines and let a long word such as an email address
	/// run out of the box (owner, 30 December 2026). It is a medium modal whose title and message break inside a long word.
	/// </summary>
	[Test]
	public Task AConfirmationIsAMediumModalThatBreaksLongWords() => RunAsync(async (views, components, html) => {
		var answer = views.ConfirmDialogAsync("Remove Member", "Remove a.very.long.address.without.any.space@example.com from the team?", "Remove Member", "Keep Member");
		var dialog = await ShownAsync(components);
		Assert.That(html(), Does.Contain("modal-md").And.Not.Contain("modal-sm"));
		Assert.That(Regex.Matches(html(), "overflow-wrap:\\s*anywhere"), Has.Count.EqualTo(2), "The title and the message both break inside a long word.");
		dialog.Cancel();
		Assert.That(await answer.WaitAsync(TimeSpan.FromSeconds(5)), Is.False);
	});

	[Test]
	public Task AnUnknownActionIsRefused() => RunAsync(async (views, components, _) => {
		await Assert.ThatAsync(async () => await views.ConfirmDialogAsync("Delete", "Delete this record?", "Delete", "Keep", (ConfirmAction)7), Throws.InstanceOf<ArgumentException>());
		Assert.That(components.All<Confirm>(), Is.Empty);
	});

	// The static renderer never reports a completed render, so the case reports it for the dialog as a browser would.
	private static async Task<Confirm> ShownAsync(CapturingActivator components) {
		var dialog = components.All<Confirm>().Single();
		await ((IHandleAfterRender)dialog).OnAfterRenderAsync();
		return dialog;
	}

	// The captions of the dialog's footer buttons, in the order they are drawn.
	private static string[] Buttons(string html) =>
		Regex.Matches(Regex.Match(html, "class=\"modal-footer\".*", RegexOptions.Singleline).Value, "<button\\b[^>]*>(?<caption>[^<]*)</button>")
			.Select(match => match.Groups["caption"].Value.Trim()).ToArray();

	// Renders the library's modal host with its real services and runs the case on the renderer's dispatcher.
	private static async Task RunAsync(Func<ViewService, CapturingActivator, Func<string>, Task> test) {
		var services = new ServiceCollection().AddLogging().AddSphere10Blazor();
		services.AddSingleton<IJSRuntime, GalleryRenderingTests.TestJsRuntime>();
		services.AddSingleton<CapturingActivator>();
		services.AddSingleton<IComponentActivator>(provider => provider.GetRequiredService<CapturingActivator>());
		await using var provider = services.BuildServiceProvider();
		await using var scope = provider.CreateAsyncScope();
		await using var renderer = new HtmlRenderer(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
		await renderer.Dispatcher.InvokeAsync(async () => {
			var rendered = await renderer.RenderComponentAsync<HostHarness>();
			await test(scope.ServiceProvider.GetRequiredService<ViewService>(), scope.ServiceProvider.GetRequiredService<CapturingActivator>(), rendered.ToHtmlString);
		});
	}

	#region Inner Types

	/// <summary>Creates the components and keeps them, so a case can answer the dialog it asked for.</summary>
	private sealed class CapturingActivator(IServiceProvider provider) : IComponentActivator {
		private readonly List<IComponent> _components = new();

		public IComponent CreateInstance(Type componentType) {
			var component = (IComponent)ActivatorUtilities.CreateInstance(provider, componentType);
			_components.Add(component);
			return component;
		}

		public T[] All<T>()
			where T : IComponent => _components.OfType<T>().ToArray();
	}

	#endregion
}

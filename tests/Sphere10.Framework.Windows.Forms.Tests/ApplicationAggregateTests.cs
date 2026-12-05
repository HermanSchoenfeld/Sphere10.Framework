// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Tools;
using Array = System.Array;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using Sphere10.Framework.Windows;
using FormsUI = global::Sphere10.Framework.Windows.Forms;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms.Tests;

[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class ApplicationAggregateTests {
	private bool _startedFramework;

	[OneTimeSetUp]
	public void StartFramework() {
		_startedFramework = !Sphere10Framework.Instance.IsStarted;
		if (_startedFramework)
			Sphere10Framework.Instance
				.Build()
				.StartFramework();
	}

	[OneTimeTearDown]
	public void StopFramework() {
		if (_startedFramework)
			Sphere10Framework.Instance.EndFramework();
	}

	[TestCase(DpiAwarenessContext.Unaware)]
	[TestCase(DpiAwarenessContext.SystemAware)]
	public void MainFormDpiChoiceAppliesAtConstructionAndRestoresTheCallingThread(DpiAwarenessContext awareness) {
		using (Tools.Scope.EnterThreadDpiAwarenessScope(DpiAwarenessContext.PerMonitorAwareV2)) {
			var original = WinAPI.USER32.GetThreadDpiAwarenessContext();
			var services = new ServiceCollection();
			var configured = false;
			services.AddMainForm<LiteMainForm>(awareness, form => {
				configured = true;
				Assert.That(WinAPI.USER32.AreDpiAwarenessContextsEqual(WinAPI.USER32.GetThreadDpiAwarenessContext(), new IntPtr((int)awareness)), Is.True);
			});
			using var provider = services.BuildServiceProvider();
			var form = (LiteMainForm)provider.GetRequiredService<FormsUI.IMainForm>();
			Assert.That(configured, Is.True);
			Assert.That(provider.GetRequiredService<IUserInterfaceServices>(), Is.SameAs(form));
			Assert.That(WinAPI.USER32.AreDpiAwarenessContextsEqual(WinAPI.USER32.GetThreadDpiAwarenessContext(), original), Is.True);
			// Handle creation happens later, after the registration has restored the caller's per-monitor context.
			Assert.That(WinAPI.USER32.AreDpiAwarenessContextsEqual(WinAPI.USER32.GetWindowDpiAwarenessContext(form.Handle), new IntPtr((int)awareness)), Is.True);
		}
	}

	[Test]
	public void DefaultMainFormRegistrationKeepsTheCallingThreadsAwareness() {
		using (Tools.Scope.EnterThreadDpiAwarenessScope(DpiAwarenessContext.PerMonitorAwareV2)) {
			var services = new ServiceCollection();
			services.AddMainForm<LiteMainForm>();
			using var provider = services.BuildServiceProvider();
			var form = (LiteMainForm)provider.GetRequiredService<FormsUI.IMainForm>();
			Assert.That(WinAPI.USER32.AreDpiAwarenessContextsEqual(WinAPI.USER32.GetWindowDpiAwarenessContext(form.Handle), new IntPtr((int)DpiAwarenessContext.PerMonitorAwareV2)), Is.True);
		}
	}

	[Test]
	public void PhysicalDisplayBoundsDoNotDependOnTheCallingWindowsDpiContext() {
		foreach (var screen in Screen.AllScreens) {
			using (Tools.Scope.EnterThreadDpiAwarenessScope(DpiAwarenessContext.PerMonitorAwareV2)) {
				var physical = Tools.Windows.Display.GetBounds(screen.DeviceName);
				Assert.That(physical.Width, Is.GreaterThan(0));
				Assert.That(physical.Height, Is.GreaterThan(0));
				foreach (var awareness in new[] { DpiAwarenessContext.Unaware, DpiAwarenessContext.SystemAware }) {
					using (Tools.Scope.EnterThreadDpiAwarenessScope(awareness)) {
						Assert.That(Tools.Windows.Display.GetBounds(screen.DeviceName), Is.EqualTo(physical));
					}
				}
			}
		}
	}

	[Test]
	public async Task NativeStartupRegistrationUsesOneLiveSharedAggregateAndInitializesBlocksOnce() {
		var services = new ServiceCollection();
		services.AddMainForm<ProbeMainForm>();
		using var later = new ApplicationBlock { Name = "Later", Position = 2 };
		later.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(DirtyScreen)));
		using var first = new ApplicationBlock { Name = "First", Position = 1 };
		first.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(CleanScreen)));
		first.DefaultScreenDefinition = first.ScreenDefinitions.Single();
		services.AddApplicationBlock(later);
		services.AddApplicationBlock(first);
		await using var provider = services.BuildServiceProvider();
		var application = provider.GetRequiredService<FormsUI.IApplication>();
		var shared = provider.GetRequiredService<SharedUI.IApplication>();
		Assert.That(shared, Is.SameAs(application));
		Assert.That(application.BlockManager, Is.SameAs(provider.GetRequiredService<IBlockManager>()));
		Assert.That(application.LoadedPlugins, Is.Empty);
		Assert.That(shared.Blocks, Is.Empty);
		await application.InitializeAsync();
		await application.InitializeAsync();
		Assert.That(shared.ScreenHost.Blocks, Is.EqualTo(new[] { first, later }));
		Assert.That(application.Blocks, Is.EqualTo(shared.ScreenHost.Blocks));
		Assert.That(shared.Blocks, Is.EqualTo(application.Blocks));
		shared.ScreenHost.Blocks[0] = null;
		shared.Blocks[0] = null;
		Assert.That(application.ScreenHost.Blocks.First(), Is.SameAs(first));
		var notifications = 0;
		shared.Changed += () => notifications++;
		var screen = application.ScreenHost.ActivateScreen(later, typeof(DirtyScreen));
		Assert.That(shared.ScreenHost.SelectedBlock, Is.SameAs(later));
		Assert.That(shared.ScreenHost.ActiveScreen, Is.SameAs(screen));
		Assert.That(notifications, Is.GreaterThan(0));
		await application.DisposeAsync();
		var countAfterDisposal = notifications;
		application.ScreenHost.ActivateScreen(first, typeof(CleanScreen));
		Assert.That(notifications, Is.EqualTo(countAfterDisposal));
		Assert.That(((ProbeMainForm)provider.GetRequiredService<IMainForm>()).IsDisposed, Is.False);
	}

	[TestCase(true)]
	[TestCase(false)]
	public async Task NativeStartupDecidesBlockAvailabilityOnceWithTheApplicationsProvider(bool available) {
		var services = new ServiceCollection();
		services.AddMainForm<ProbeMainForm>();
		services.AddSingleton(new EditionRights { IncludesRestrictedBlock = available });
		var evaluations = 0;
		using var restricted = new ActionApplicationBlock(applicationServices => {
			evaluations++;
			return applicationServices.GetRequiredService<EditionRights>().IncludesRestrictedBlock;
		}) { Name = "Restricted", Position = 1 };
		restricted.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(CleanScreen), activationMode: ScreenActivationMode.PermanentSingleton));
		restricted.DefaultScreenDefinition = restricted.ScreenDefinitions.Single();
		using var general = new ApplicationBlock { Name = "General", Position = 2 };
		general.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(DirtyScreen)));
		general.DefaultScreenDefinition = general.ScreenDefinitions.Single();
		services.AddApplicationBlock(restricted);
		services.AddApplicationBlock(general);
		await using var provider = services.BuildServiceProvider();
		var application = provider.GetRequiredService<FormsUI.IApplication>();
		Assert.That(evaluations, Is.Zero, "Composition and application construction must not decide availability.");

		await application.InitializeAsync();
		await application.InitializeAsync();

		var expected = available ? new[] { restricted, general } : new[] { general };
		Assert.That(application.Blocks, Is.EqualTo(expected));
		Assert.That(application.ScreenHost.AvailableBlocks, Is.EqualTo(expected));
		Assert.That(application.ScreenHost.Screens.Any(screen => ReferenceEquals(screen.Block, restricted)), Is.EqualTo(available),
			"A declined block's permanent screens are never created.");
		Assert.That(application.ScreenHost.ActiveScreen.Block, Is.SameAs(expected[0]), "Startup uses the first available block with a default.");
		if (!available) {
			application.BlockManager.RegisterBlock(restricted);
			Assert.That(application.BlockManager.IsBlockRegistered(restricted), Is.False, "The block manager skips a block that declined.");
			Assert.That(() => application.ScreenHost.RegisterBlockAsync(restricted), Throws.ArgumentException);
			Assert.That(() => application.ScreenHost.RegisterScreenTypes(restricted), Throws.ArgumentException);
			Assert.That(application.ScreenHost.AvailableBlocks, Is.EqualTo(expected));
		}
		Assert.That(evaluations, Is.EqualTo(1));
	}

	[Test]
	public async Task HiddenRetainedScreensStillContributeUnsavedChanges() {
		using var form = new ProbeMainForm();
		using var block = new ApplicationBlock { Name = "Workspace" };
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(DirtyScreen)));
		block.AddScreenDefinition(new SharedUI.ApplicationScreenDefinition(typeof(CleanScreen)));
		await using var application = new FormsUI.Application(form, new[] { block });
		await application.InitializeAsync();
		application.ScreenHost.ScreenMode = ScreenMode.SingleView;
		var dirty = (DirtyScreen)application.ScreenHost.ActivateScreen(block, typeof(DirtyScreen));
		dirty.HasUnsavedChanges = true;
		application.ScreenHost.ActivateScreen(block, typeof(CleanScreen));
		Assert.That(application.ScreenHost.OpenScreens, Does.Not.Contain(dirty));
		Assert.That(application.ScreenHost.Screens, Does.Contain(dirty));
		Assert.That(application.HasUnsavedChanges, Is.True);
		dirty.HasUnsavedChanges = false;
		Assert.That(application.HasUnsavedChanges, Is.False);
	}

	[Test]
	public void StandaloneBlockParentsFollowExistingAndLaterHostMembership() {
		using var form = new ProbeMainForm();
		using var existing = new ApplicationBlock { Name = "Existing" };
		using var later = new ApplicationBlock { Name = "Later" };
		form.RegisterBlock(existing);
		using var application = new FormsUI.Application(form, Array.Empty<FormsUI.IApplicationBlock>());
		application.Changed += () => Assert.That(application.Blocks.All(block => ReferenceEquals(block.Parent, application)), Is.True,
			"Application notifications expose updated block parents.");
		Assert.That(existing.Parent, Is.SameAs(application));
		Assert.That(existing.Source, Is.Null);
		form.RegisterBlock(later);
		Assert.That(later.Parent, Is.SameAs(application));
		Assert.That(later.Source, Is.Null);
		form.UnregisterBlock(existing);
		Assert.That(existing.Parent, Is.Null);
		form.RegisterBlock(existing);
		Assert.That(existing.Parent, Is.SameAs(application));
		application.Dispose();
		Assert.That(existing.Parent, Is.Null);
		Assert.That(later.Parent, Is.Null);
		form.UnregisterBlock(later);
		form.RegisterBlock(later);
		Assert.That(later.Parent, Is.Null, "A disposed application no longer observes its form's host.");
	}

	[Test]
	public async Task ApplicationCommandsRenderAndExecuteThroughNativeChromeWithoutTakingDefinitionOwnership() {
		using var form = new ProbeMainForm();
		using var block = new ApplicationBlock { Name = "Workspace" };
		await using var application = new FormsUI.Application(form, new[] { block });
		var executions = 0;
		using var menu = new ApplicationMenu("Application commands");
		var item = new TrackingAction("Run", () => executions++);
		menu.AddItem(item);
		application.SetMenus(new[] { menu });
		application.SetToolBarItems(new[] { item });
		await application.InitializeAsync();
		form.Show();
		var header = form.MenuEntries.OfType<ToolStripMenuItem>().Single(entry => entry.Text == "Application commands");
		header.DropDownItems[0].PerformClick();
		form.ToolEntries.OfType<ToolStripButton>().Single(entry => entry.ToolTipText == "Run").PerformClick();
		Assert.That(executions, Is.EqualTo(2));
		Assert.That(item.Parent, Is.SameAs(menu), "Global commands retain their declaring menu.");
		Assert.That(menu.Parent, Is.Null);
		Assert.That(() => application.SetMenus(Array.Empty<SharedUI.IApplicationMenu>()), Throws.InvalidOperationException);
		Assert.That(() => application.SetToolBarItems(Array.Empty<SharedUI.IApplicationMenuItem>()), Throws.InvalidOperationException);
		Assert.That(form.MenuEntries.Any(entry => entry.Text == "Application commands"), Is.True);
		Assert.That(form.ToolEntries.Any(entry => entry.ToolTipText == "Run"), Is.True);
		Assert.That(item.DisposeCount, Is.Zero);
		Assert.That(form.RegisteredBlocks, Is.EqualTo(new[] { block }));
	}

	[Test]
	public void NativeCommandMembershipIsCopiedAndInvalidUpdatesLeaveCommandsAndChromeIntact() {
		using var form = new ProbeMainForm();
		using var application = new FormsUI.Application(form, Array.Empty<FormsUI.IApplicationBlock>());
		var formMenus = ((IMainForm)form).Menus;
		var formToolbar = ((IMainForm)form).ToolBarItems;
		using var menu = new ApplicationMenu("Application commands");
		var item = new TrackingAction("Run", () => { });
		menu.AddItem(item);
		var menus = new SharedUI.IApplicationMenu[] { menu };
		var items = new SharedUI.IApplicationMenuItem[] { item };
		var notifications = 0;
		application.Changed += () => notifications++;
		application.SetMenus(menus);
		application.SetToolBarItems(items);
		menus[0] = null;
		items[0] = null;
		Assert.That(() => application.SetMenus(menus), Throws.ArgumentException);
		Assert.That(() => application.SetToolBarItems(items), Throws.ArgumentException);
		Assert.That(() => application.SetMenus(null), Throws.ArgumentNullException);
		Assert.That(() => application.SetToolBarItems(null), Throws.ArgumentNullException);
		Assert.That(notifications, Is.EqualTo(2));
		application.Menus[0] = null;
		application.ToolBarItems[0] = null;
		Assert.That(application.Menus, Is.EqualTo(formMenus.Append(menu)));
		Assert.That(application.ToolBarItems, Is.EqualTo(formToolbar.Append(item)));
		Assert.That(() => application.SetMenus(new[] { menu }), Throws.InvalidOperationException);
		Assert.That(() => application.SetToolBarItems(new[] { item }), Throws.InvalidOperationException);
		Assert.That(application.Menus, Is.EqualTo(formMenus.Append(menu)));
		Assert.That(application.ToolBarItems, Is.EqualTo(formToolbar.Append(item)));
		form.Show();
		Assert.That(form.MenuEntries.OfType<ToolStripMenuItem>().Single(entry => entry.Text == "Application commands").DropDownItems[0].Text, Is.EqualTo("Run"));
		Assert.That(form.ToolEntries.Count(entry => entry.ToolTipText == "Run"), Is.EqualTo(1));
		Assert.That(item.Parent, Is.SameAs(menu));
		Assert.That(item.DisposeCount, Is.Zero);
	}

	[TestCase(false)]
	[TestCase(true)]
	public async Task DisposedNativeApplicationsRejectCommandMembershipChangesWithoutDisposingBorrowedDefinitions(bool asynchronous) {
		using var form = new ProbeMainForm();
		using var application = new FormsUI.Application(form, Array.Empty<FormsUI.IApplicationBlock>());
		var formMenus = ((IMainForm)form).Menus;
		var formToolbar = ((IMainForm)form).ToolBarItems;
		using var menu = new ApplicationMenu("Application commands");
		var item = new TrackingAction("Run", () => { });
		menu.AddItem(item);
		application.SetMenus(new[] { menu });
		application.SetToolBarItems(new[] { item });
		if (asynchronous)
			await application.DisposeAsync();
		else
			application.Dispose();
		Assert.That(() => application.SetMenus(Array.Empty<SharedUI.IApplicationMenu>()), Throws.TypeOf<ObjectDisposedException>());
		Assert.That(() => application.SetToolBarItems(Array.Empty<SharedUI.IApplicationMenuItem>()), Throws.TypeOf<ObjectDisposedException>());
		Assert.That(application.Menus, Is.EqualTo(formMenus.Append(menu)));
		Assert.That(application.ToolBarItems, Is.EqualTo(formToolbar.Append(item)));
		Assert.That(item.DisposeCount, Is.Zero);
		Assert.That(item.Parent, Is.SameAs(menu));
		Assert.That(form.IsDisposed, Is.False);
	}

	[Test]
	public void InvalidNativeCommandsLeaveCurrentMetadataAndChromeUnchanged() {
		using var form = new ProbeMainForm();
		using var application = new FormsUI.Application(form, Array.Empty<FormsUI.IApplicationBlock>());
		var formToolbar = ((IMainForm)form).ToolBarItems;
		using var item = new WinFormsActionMenuItem("Run", () => { });
		application.SetToolBarItems(new[] { item });
		using var unsupported = new UnsupportedMenuItem();
		Assert.That(() => application.SetToolBarItems(new[] { unsupported }), Throws.ArgumentException);
		Assert.That(application.ToolBarItems, Is.EqualTo(formToolbar.Append(item)));
		form.Show();
		Assert.That(form.ToolEntries.Count(entry => entry.ToolTipText == "Run"), Is.EqualTo(1));
	}

	private sealed class UnsupportedMenuItem : FormsUI.ApplicationMenuItemBase { }

	public sealed class ProbeMainForm : BlockMainForm {
		public ToolStripItem[] MenuEntries => MenuStrip.Items.Cast<ToolStripItem>().ToArray();
		public ToolStripItem[] ToolEntries => ToolStrip.Items.Cast<ToolStripItem>().ToArray();
	}

	public sealed class DirtyScreen : ApplicationScreen, SharedUI.IApplicationScreen {
		public DirtyScreen() => ActivationMode = ScreenActivationMode.SingleInstance;

		[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool HasUnsavedChanges { get; set; }
	}

	public sealed class CleanScreen : ApplicationScreen { }

	// Stands in for application state, such as a licensed edition, that decides a block's availability.
	private sealed class EditionRights {
		public bool IncludesRestrictedBlock { get; set; }
	}

	private sealed class TrackingAction : WinFormsActionMenuItem {
		public TrackingAction(string text, Action action) : base(text, action) { }
		public int DisposeCount { get; private set; }
		public override void Dispose() {
			DisposeCount++;
			base.Dispose();
		}
	}
}

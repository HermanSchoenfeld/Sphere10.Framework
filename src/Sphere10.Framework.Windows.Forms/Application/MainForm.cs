// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>Native application frame that composes owner-supplied commands around its active screen.</summary>
public partial class MainForm : LiteMainForm, IMainForm {
	#region Fields

	private readonly ToolStripStableHeightBehavior _toolStripHeight;
	private IApplicationMenu[] _menus;
	private IApplicationMenuItem[] _toolBarItems;
	private ApplicationScreen _menuSelectedScreen;
	private bool _rebuildingCommands;
	private IUserInterfaceServices _commandUserInterfaceServices;

	#endregion

	#region Construction

	public MainForm() {
		InitializeComponent();
		// The designer's status text is a placeholder for the design surface. A running window shows no status until its application sets one.
		if (!Tools.Runtime.IsDesignMode)
			_statusLabel.Text = string.Empty;
		// A screen's File commands merge above Exit, which always ends the menu.
		ToolStripVisualInheritanceFixer.KeepLastWhenMerging(exitToolStripMenuItem);
		_toolStripHeight = new ToolStripStableHeightBehavior(ToolStrip, ToolStripStableHeightBehavior.StandardLogicalHeight);
		Disposed += (_, _) => _toolStripHeight.Dispose();
		ScreenHost = new ApplicationScreenHost { Dock = DockStyle.Fill };
		Controls.Add(ScreenHost);
		ScreenHost.BringToFront();
		ScreenHost.ActiveScreenChanging += OnActiveScreenChanging;
		ScreenHost.ActiveScreenChanged += OnActiveScreenChanged;
		ScreenHost.ActiveScreenChanged += screen => _menuSelectedScreen = screen;
		ScreenHost.Changed += ScreensChanged;
		LoadingIndicator.Changed += LoadingIndicatorChanged;
	}

	#endregion

	#region Properties

	/// <summary>Activates and caches this form's own menu definitions; contextual owners retain their own commands.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual IApplicationMenu[] Menus => Tools.Array.Clone(_menus ??= GetMenus());

	/// <summary>Activates and caches this form's own toolbar definitions without copying their native state or callbacks.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual IApplicationMenuItem[] ToolBarItems => Tools.Array.Clone(_toolBarItems ??= GetToolBarItems());

	[DefaultValue(ScreenMode.SingleView), Category("Behavior"), Description("Display one screen or multiple screens in detachable tabs")]
	public ScreenMode ScreenMode {
		get => ScreenHost.ScreenMode;
		set => ScreenHost.ScreenMode = value;
	}

	[DefaultValue(true), Category("Appearance"), Description("Show each screen's icon on its tab")]
	public bool ShowTabIcons {
		get => ScreenHost.ShowTabIcons;
		set => ScreenHost.ShowTabIcons = value;
	}

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ApplicationScreenHost ScreenHost { get; }

	/// <summary>The UI invoking the current native command; asynchronous handlers capture it before their first await.</summary>
	/// <remarks>A detached command supplies its local screen host without changing this form's active screen.</remarks>
	[Browsable(false)]
	protected IUserInterfaceServices CommandUserInterfaceServices => _commandUserInterfaceServices ?? this;

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ApplicationScreen ActiveScreen {
		get => ScreenHost.ActiveScreen;
		set {
			if (value != null)
				ScreenHost.ShowScreen(value);
			else if (ActiveScreen != null)
				ScreenHost.CloseScreen(ActiveScreen);
		}
	}

	[DefaultValue(ToolStripStableHeightBehavior.StandardLogicalHeight), Category("Layout"), Description("Common application toolbar row height in logical pixels; screen command changes do not resize the row")]
	public int ToolBarRowHeight {
		get => _toolStripHeight.LogicalHeight;
		set {
			Guard.ArgumentGT(value, 0, nameof(value));
			_toolStripHeight.LogicalHeight = value;
		}
	}

	public override string Status {
		get => _statusLabel.Text;
		set => ExecuteInUIFriendlyContext(() => _statusLabel.Text = value);
	}
	[Browsable(false)]
	protected ToolStripMenuItem HelpToolStripMenuItem => _helpToolStripMenuItem;

	/// <summary>The actual inherited Options header; derived designers append their native option controls here.</summary>
	[Browsable(false)]
	protected ToolStripMenuItem OptionsToolStripMenuItem => _optionsMenuItem;

	[Browsable(false)]
	protected ToolStripMenuItem ScreensToolStripMenuItem => _screensMenuItem;

	[Browsable(false)]
	protected ToolStrip ToolStrip => _toolStrip;

	[Browsable(false)]
	protected MenuStrip MenuStrip => _menuStrip;

	[Browsable(false)]
	protected StatusStrip StatusStrip => _statusStrip;

	#endregion

	#region Form lifetime

	// Designer controls supply the commands; service-dependent availability is applied after runtime attachment.
	protected override void OnLoad(EventArgs e) {
		if (!DesignMode && !Tools.Runtime.IsDesignMode) {
			_screenOptionsMenuItem.Available = Application != null || ApplicationServices != null;
			// Help commands exist only in an application that registered help (UseHelpServices or its own IHelpServices). The registration is
			// checked without creating the service, whose dependencies a command creates when it is used.
			var services = Sphere10Framework.Instance.ServiceProvider;
			var hasHelp = services?.GetService<IServiceProviderIsService>()?.IsService(typeof(IHelpServices)) ?? services?.GetService<IHelpServices>() != null;
			_userguideToolStripMenuItem.Available = hasHelp;
			_contextHelpToolStripMenuItem.Available = hasHelp;
			toolStripSeparator1.Available = hasHelp;
			_applicationHelpSeparator.Available = hasHelp;
			_contextHelpToolStripButton.Available = hasHelp;
			_optionsMenuItem.Available = _optionsMenuItem.DropDownItems.Cast<ToolStripItem>().Any(item => item.Available);
			RebuildApplicationCommands();
		}
		base.OnLoad(e);
	}

	// Application shutdown retains the existing root-host screen guards.
	protected override void OnApplicationExiting(CancelEventArgs args) {
		base.OnApplicationExiting(args);
		if (!args.Cancel && !ScreenExitPermissionsChecked)
			args.Cancel = !ScreenHost.CanCloseScreens(ScreenHost.Screens);
	}

	// A window without an application asks its screens' close questions once the exit was confirmed and nothing vetoed it.
	private protected override Task<bool> ConfirmContentCloseAsync(CancellationToken cancellationToken)
		=> ScreenHost.ConfirmCloseAsync(ScreenHost.Screens, cancellationToken);

	#endregion

	#region Commands

	// Existing application construction activates both owner caches before any contextual merge.
	internal void CaptureApplicationCommands() {
		_ = Menus;
		_ = ToolBarItems;
	}

	// Preserve designer callbacks while supplying the invoking window to context-aware owner handlers.
	internal void ExecuteNativeCommand(Action command, IUserInterfaceServices userInterface) {
		var previous = _commandUserInterfaceServices;
		_commandUserInterfaceServices = userInterface;
		try {
			command();
		} finally {
			_commandUserInterfaceServices = previous;
		}
	}

	// Screen navigation alone rebuilds its membership on opening; other owner commands remain fixed after activation.
	internal bool IsScreenNavigationMenu(ToolStripItem item) => ReferenceEquals(item, _screensMenuItem);

	/// <summary>Rebuilds the current window's presentation from its command owners and their fixed definitions.</summary>
	protected virtual void RebuildApplicationCommands() {
		if (_rebuildingCommands || IsDisposed || Disposing)
			return;
		_rebuildingCommands = true;
		using var rebuild = Tools.Scope.ExecuteOnDispose(() => _rebuildingCommands = false);
		// Hold the window's paint requests rather than its redraw, so only the strips whose items changed are painted again.
		using var rendering = this.EnterRenderingScope(RenderingSuppression.Layout | RenderingSuppression.Paint);

		// Activate the form's own definitions before contextual items enter its visible strips.
		CaptureApplicationCommands();
		UnmergeApplicationCommands();
		WinFormsCommandControls.MergeSources(this, MenuStrip, ToolStrip,
			Menus.Where(menu => menu is not NativeToolStripMenu), ToolBarItems.Where(item => item is not NativeToolStripCommand), this, this);
		if (Application is Application application)
			WinFormsCommandControls.MergeSources(this, MenuStrip, ToolStrip,
				application.AdditionalMenus, application.AdditionalToolBarItems, application, this);

		// Shared plugin/block definitions create window-owned views; the screen retains its actual native source controls.
		WinFormsCommandControls.MergeSources(this, MenuStrip, ToolStrip, GetContextCommandProviders(), this);
		ActiveScreen?.MergeCommandsInto(MenuStrip, ToolStrip);
		ArrangeMenus();
	}

	// Return sources in reverse composition order before changing owner, docking, or disposing the window.
	protected void UnmergeApplicationCommands() {
		ScreenHost?.ActiveScreen?.UnmergeCommands();
		WinFormsCommandControls.ClearSources(this);
	}

	/// <summary>Supplies only the visible active screen's plugin and block, independently of sidebar selection.</summary>
	protected virtual IEnumerable<IApplicationCommandProvider> GetContextCommandProviders() {
		var block = ActiveScreen?.Block;
		if (block?.Source != null)
			yield return block.Source;
		if (block != null)
			yield return block;
	}

	/// <summary>Creates this form's own menu definitions after its derived designer has initialized.</summary>
	protected virtual IApplicationMenu[] GetMenus() {
		MergeInheritedDesignerStrips();
		return MenuStrip.Items.OfType<ToolStripMenuItem>()
			.Select(item => (IApplicationMenu)new NativeToolStripMenu(item, child => child.Tag is not ApplicationScreen)).ToArray();
	}

	/// <summary>Creates this form's own toolbar definitions after its derived designer has initialized.</summary>
	protected virtual IApplicationMenuItem[] GetToolBarItems() {
		MergeInheritedDesignerStrips();
		return ToolStrip.Items.Cast<ToolStripItem>().Select(item => (IApplicationMenuItem)NativeToolStripCommand.Create(item)).ToArray();
	}

	// Visual-inheritance sources belong to the form; hosted screens and generated contextual views have separate owners.
	private void MergeInheritedDesignerStrips() {
		foreach (var control in EnumerateApplicationControls(this)) {
			if (control is MergeableMenuStrip menu && ReferenceEquals(menu.InheritedToolStrip, MenuStrip) && menu.Items.Count > 0)
				menu.PerformLayout();
			else if (control is MergeableToolStrip toolbar && ReferenceEquals(toolbar.InheritedToolStrip, ToolStrip) && toolbar.Items.Count > 0)
				toolbar.PerformLayout();
		}
	}

	// Inspect the inherited form surface without entering independent hosted screens or generated sources.
	private IEnumerable<Control> EnumerateApplicationControls(Control parent) {
		foreach (Control child in parent.Controls) {
			if (ReferenceEquals(child, ScreenHost) || WinFormsCommandControls.IsCommandSource(child))
				continue;
			yield return child;
			foreach (var descendant in EnumerateApplicationControls(child))
				yield return descendant;
		}
	}

	/// <summary>
	/// Keeps the menu bar in one order whatever the active screen merges into it: File, then View, then Options, then the screen's and
	/// application's own menus, then Screens and Help last (owner, 21 November 2026). View is the merged menu captioned View; without one,
	/// Options follows File. Only this form's own Options, Screens and Help headers move; merged menus keep their places.
	/// </summary>
	protected virtual void ArrangeMenus() {
		var items = MenuStrip.Items;
		var current = items.Cast<ToolStripItem>().ToArray();
		bool Present(ToolStripItem item) => item != null && !item.IsDisposed && current.Contains(item);
		var ordered = current.Where(item => !ReferenceEquals(item, _optionsMenuItem) && !ReferenceEquals(item, _screensMenuItem) && !ReferenceEquals(item, _helpToolStripMenuItem)).ToList();
		if (Present(_optionsMenuItem)) {
			var view = ordered.OfType<ToolStripMenuItem>().FirstOrDefault(item => string.Equals(item.Text?.Replace("&", string.Empty), "View", StringComparison.OrdinalIgnoreCase));
			var after = view ?? (Present(fileToolStripMenuItem) ? fileToolStripMenuItem : null);
			ordered.Insert(after == null ? 0 : ordered.IndexOf(after) + 1, _optionsMenuItem);
		}
		if (Present(_screensMenuItem))
			ordered.Add(_screensMenuItem);
		if (Present(_helpToolStripMenuItem))
			ordered.Add(_helpToolStripMenuItem);
		if (ordered.SequenceEqual(current))
			return;
		for (var index = 0; index < ordered.Count; index++) {
			if (ReferenceEquals(items[index], ordered[index]))
				continue;
			items.Remove(ordered[index]);
			items.Insert(index, ordered[index]);
		}
	}

	#endregion

	#region Screen presentation

	/// <summary>Shows the supplied screen through this form's existing host and activation policy.</summary>
	public bool ShowScreen(ApplicationScreen screen) => ScreenHost.ShowScreen(screen);

	// The outgoing owner restores its source controls before the root host changes active selection.
	protected virtual void OnActiveScreenChanging(ApplicationScreen screen) {
		if (screen != null) {
			screen.NativeCommandsChanged -= ActiveScreenCommandsChanged;
			screen.ScreenDestroyed -= ActiveCommandScreenDestroyed;
			screen.UnmergeCommands();
		}
		WinFormsCommandControls.ClearSources(this);
	}

	// A window composes only its own active screen's context, independently of other detached windows.
	protected virtual void OnActiveScreenChanged(ApplicationScreen screen) {
		if (screen != null) {
			screen.NativeCommandsChanged += ActiveScreenCommandsChanged;
			screen.ScreenDestroyed += ActiveCommandScreenDestroyed;
		}
		RebuildApplicationCommands();
	}

	// Explicit pre-activation screen configuration changes reuse the same owner-driven composition path.
	private void ActiveScreenCommandsChanged() => RebuildApplicationCommands();

	// Return the active owner's native sources before its normal screen teardown.
	private void ActiveCommandScreenDestroyed(object sender, EventArgs args) {
		if (ReferenceEquals(sender, ActiveScreen))
			OnActiveScreenChanging(ActiveScreen);
	}

	// Read presented instances from their host instead of retaining a second list of generated menu items.
	private void RebuildScreensMenu(ApplicationScreen selectedScreen = null) {
		foreach (var item in _screensMenuItem.DropDownItems.OfType<ToolStripMenuItem>().Where(item => item.Tag is ApplicationScreen).ToArray())
			item.Dispose();
		var screens = ScreenHost.OpenScreens;
		var selected = selectedScreen ?? GetScreensMenuSelection();
		var titleCounts = new Dictionary<string, int>(StringComparer.Ordinal);
		var insertionIndex = 0;
		foreach (var screen in screens) {
			var title = string.IsNullOrWhiteSpace(screen.Title) ? screen.GetType().Name : screen.Title;
			if (!string.IsNullOrWhiteSpace(screen.Block?.Name))
				title = $"{screen.Block.Name} — {title}";
			titleCounts.TryGetValue(title, out var occurrence);
			titleCounts[title] = ++occurrence;
			var caption = occurrence > 1 ? $"{title} ({occurrence})" : title;
			if (ScreenHost.IsScreenUndocked(screen))
				caption += " (Undocked)";
			var item = new ToolStripMenuItem(caption) { Tag = screen, Checked = ReferenceEquals(screen, selected), Image = screen.Block?.Image32x32 };
			item.Click += OpenScreenMenuClicked;
			_screensMenuItem.DropDownItems.Insert(insertionIndex++, item);
		}
		_noOpenScreensMenuItem.Visible = screens.Length == 0;
		_closeAllScreensMenuItem.Enabled = screens.Any(screen => screen.ActivationMode != ScreenActivationMode.PermanentSingleton);
		_closeOtherScreensMenuItem.Enabled = selected != null && screens.Any(screen => !ReferenceEquals(screen, selected)
			&& screen.ActivationMode != ScreenActivationMode.PermanentSingleton);
	}

	// An inspected detached instance remains the menu's explicit target without changing the docked selection.
	private ApplicationScreen GetScreensMenuSelection() {
		return _menuSelectedScreen != null && ScreenHost.OpenScreens.Contains(_menuSelectedScreen, ReferenceEqualityComparer.Instance)
			&& ScreenHost.IsScreenUndocked(_menuSelectedScreen) ? _menuSelectedScreen : ActiveScreen;
	}

	#endregion

	#region IUserInterfaceServices

	event EventHandlerEx IUserInterfaceServices.Changed {
		add {
			ScreenHost.Changed += value;
		}
		remove {
			ScreenHost.Changed -= value;
		}
	}

	SharedUI.IApplicationScreenHost IUserInterfaceServices.ScreenHost => ScreenHost;

	public virtual Task<bool> ExecuteMenuItemAsync(SharedUI.IApplicationMenuItem item, CancellationToken cancellationToken = default)
		=> WinFormsCommandControls.ExecuteMenuItemAsync(this, item, cancellationToken);

	#endregion

	#region Event handlers

	private void ScreensMenuOpening(object sender, EventArgs args) {
		var userInterface = CommandUserInterfaceServices;
		RebuildScreensMenu(ReferenceEquals(userInterface, this) ? null : userInterface.ScreenHost?.ActiveScreen as ApplicationScreen);
	}

	private void ScreensChanged() {
		if (!IsDisposed && !Disposing && !_screensMenuItem.DropDown.Visible)
			RebuildScreensMenu();
	}

	// A worker's change is posted, never waited for; it presents the indicator's state when the UI thread reaches it.
	private void LoadingIndicatorChanged() {
		if (InvokeRequired)
			ExecuteInUIFriendlyContext(PresentLoadingIndicator, executeAsync: true);
		else
			PresentLoadingIndicator();
	}

	// The status bar paints the indicator at once, so work that then holds the UI thread (a screen opening or closing) is seen to be under way.
	// The circle is a square the height of the status text, which it scales its drawing to: at its own preferred size it is taller than the
	// text, so showing it would grow the status bar and relayout and repaint the whole window, and hiding it would do so again.
	private void PresentLoadingIndicator() {
		if (IsDisposed || Disposing)
			return;
		var active = LoadingIndicator.IsActive;
		var side = _statusLabel.Height;
		if (active && _loadingCircle.Size != new Size(side, side))
			_loadingCircle.Size = new Size(side, side);
		_loadingLabel.Text = LoadingIndicator.Message ?? string.Empty;
		_loadingCircle.Visible = _loadingLabel.Visible = active;
		_loadingCircle.LoadingCircleControl.Active = active;
		if (active && _statusStrip.IsHandleCreated)
			_statusStrip.Update();
	}

	// Await the real modal dialog and report a failed optional load without blocking the UI thread.
	private async void ScreenOptionsClick(object sender, EventArgs e) {
		var userInterface = CommandUserInterfaceServices;
		try {
			await ShowScreenOptionsFromAsync(userInterface);
		} catch (Exception error) {
			await ReportErrorAsync(error);
		}
	}

	private async void OpenScreenMenuClicked(object sender, EventArgs args) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			if (sender is ToolStripMenuItem { Tag: ApplicationScreen screen } && ScreenHost.OpenScreens.Contains(screen, ReferenceEqualityComparer.Instance)
				&& await ScreenHost.ShowScreenAsync(screen)) {
				_menuSelectedScreen = screen;
				RebuildScreensMenu();
			}
		});
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	private async void CloseAllScreensClicked(object sender, EventArgs args) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await ScreenHost.CloseAllScreensAsync();
		});
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	private async void CloseOtherScreensClicked(object sender, EventArgs args) {
		var userInterface = CommandUserInterfaceServices;
		var screen = ReferenceEquals(userInterface, this) ? GetScreensMenuSelection()
			: userInterface.ScreenHost?.ActiveScreen as ApplicationScreen;
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			if (screen != null)
				await ScreenHost.CloseAllOtherScreensAsync(screen);
		});
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	#region Event Handlers

	protected virtual async void RequestAFeature_Click(object sender, EventArgs e) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await ShowRequestFeatureDialog();
		});
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	protected virtual async void SendComment_Click(object sender, EventArgs e) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await ShowSendCommentDialog();
		});
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	protected virtual async void ReportABug_Click(object sender, EventArgs e) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await ShowSubmitBugReportDialog();
		});
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	protected virtual async void About_Click(object sender, EventArgs e) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await ShowAboutBox();
		});
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	protected virtual async void ContextHelp_Click(object sender, EventArgs e) {
		var screen = CommandUserInterfaceServices.ScreenHost?.ActiveScreen;
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			var helpServices = Sphere10Framework.Instance.ServiceProvider.GetService<IHelpServices>();
			if (helpServices == null)
				return;

			// The active screen's own help, or the product's when no screen is open.
			if (screen != null)
				await helpServices.ShowContextHelpAsync(screen);
			else
				await helpServices.ShowHelpAsync();
		});
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	protected virtual async void UserGuide_Click(object sender, EventArgs e) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			var helpServices = Sphere10Framework.Instance.ServiceProvider.GetService<IHelpServices>();
			if (helpServices != null)
				await helpServices.ShowHelpAsync();
		});
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	protected virtual async void Exit_Click(object sender, EventArgs e) {
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			Exit(false);
		}, out var error);
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	protected virtual async void MainForm_HelpRequested(object sender, HelpEventArgs hlpevent) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			// F1 reaches the form even when the application has no help.
			var helpServices = Sphere10Framework.Instance.ServiceProvider.GetService<IHelpServices>();
			if (helpServices != null)
				await helpServices.ShowHelpAsync();
		});
		if (error != null) {
			await ReportErrorAsync(error);
		}
	}

	#endregion

	#endregion
}

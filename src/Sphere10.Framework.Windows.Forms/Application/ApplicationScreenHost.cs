// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

public class ApplicationScreenHost : ApplicationScreenHostBase {
	private const int LogicalDockProximity = 8;
	private readonly Dictionary<ApplicationScreen, ScreenBinding> _screens = new(ReferenceEqualityComparer.Instance);
	private readonly NativeScreenHostEngine _engine;
	private readonly ApplicationScreenTabControl _tabs;
	private readonly ImageList _tabImages;
	private readonly Panel _singleView;
	private readonly AsyncSynchronizedGate _startupSettingsGate = new();
	private readonly HashSet<Task> _startupSettingsWrites = new();
	private bool _updating;
	private int _updateDepth;
	private bool _activeSelectionChanged;
	private bool _disposing;
	private bool _startupSettingsFinalizing;
	private ISettingsProvider _startupSettingsProvider;
	private StartupScreenIdentity _startupScreenIdentity;
	private Task _startupSettingsLoad;

	public ApplicationScreenHost() {
		_engine = new NativeScreenHostEngine(this);
		_tabImages = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
		_tabs = new ApplicationScreenTabControl { Dock = DockStyle.Fill, Visible = false, ImageList = _tabImages };
		_singleView = new Panel { Dock = DockStyle.Fill };
		Controls.Add(_tabs);
		Controls.Add(_singleView);
		_tabs.Selecting += TabSelecting;
		_tabs.ScreenCloseRequested += CloseRequested;
		_tabs.ScreenUndockRequested += Screen => UndockScreen(Screen);
		_tabs.ScreenCloseAllRequested += CloseAllRequested;
		_tabs.ScreenCloseOthersRequested += CloseOthersRequested;
		_tabs.TabOrderChanged += SynchronizeTabOrder;
		_tabs.DragEnter += TabDragEnter;
		_tabs.DragOver += TabDragEnter;
		_tabs.DragLeave += (_, _) => ClearDockPreview();
		_tabs.DragDrop += TabDragDrop;
		AllowDrop = true;
		DragEnter += TabDragEnter;
		DragOver += TabDragEnter;
		DragLeave += (_, _) => ClearDockPreview();
		DragDrop += TabDragDrop;
	}

	public override ScreenMode ScreenMode {
		get => _engine.ScreenMode;
		set => Guard.Ensure(TrySetScreenMode(value), "A screen cancelled the screen mode change");
	}

	/// <summary>Shows or hides the icons on the screens' tabs; hidden icons leave the tabs as narrow as their titles.</summary>
	public override bool ShowTabIcons {
		get => _engine.ShowTabIcons;
		set {
			// The tabs keep their image keys, so the icons return with the image list.
			_engine.ShowTabIcons = value;
			_tabs.ImageList = value ? _tabImages : null;
			_tabs.RefreshTabCaptions();
		}
	}

	public override ApplicationScreen ActiveScreen => _engine.ActiveScreen;

	public override ApplicationScreen[] Screens => _engine.Screens;

	public override ApplicationScreen[] OpenScreens => _engine.OpenScreens;

	public override IApplicationBlock[] AvailableBlocks => _engine.AvailableBlocks;

	public override IApplicationBlock[] Blocks => _engine.Blocks;

	public override IApplicationBlock ActiveBlock => _engine.ActiveBlock;

	/// <summary>The independently selected sidebar block.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public override IApplicationBlock SelectedBlock => _engine.SelectedBlock;

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public override IUserInterfaceServices UserInterfaceServices => FindForm() as IUserInterfaceServices;

	protected override ApplicationScreenHostBase<IApplicationBlock, ApplicationScreen> ApplicationHost => _engine;

	internal IApplicationBlock[] StartupBlocks => _engine.RegistrationBlocks;

	// The running application's provider reaches a hosted control through its form; a standalone host has none.
	private IServiceProvider ApplicationServices
		=> FindForm() is LiteMainForm form ? form.ApplicationServices ?? (form.Application as Application)?.ApplicationServices : null;

	public override void SelectBlock(IApplicationBlock block) {
		ObjectDisposedException.ThrowIf(_disposing, this);
		Guard.Argument(block == null || _engine.RegistrationBlocks.Contains(block, ReferenceEqualityComparer.Instance), nameof(block), "Block is not registered.");
		_engine.SelectBlock(block);
	}

	/// <summary>Loads the optional startup choice off the UI thread before initial screen registration. Normal application startup calls this automatically.</summary>
	public Task LoadStartupScreenSettingsAsync(CancellationToken cancellationToken = default) {
		cancellationToken.ThrowIfCancellationRequested();
		if (Tools.Runtime.IsDesignMode || _disposing)
			return Task.CompletedTask;
		return (_startupSettingsLoad ??= LoadStartupScreenSettingsCoreAsync()).WaitAsync(cancellationToken);
	}

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ApplicationScreenTabControl TabControl => _tabs;

	/// <summary>The tab header docking band in desktop coordinates, including a DPI-scaled proximity margin.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Rectangle DockTargetBounds {
		get {
			if (ScreenMode != ScreenMode.MultiView || !Visible || IsDisposed || Disposing)
				return Rectangle.Empty;
			var Bounds = _tabs.TabStripBounds;
			if (Bounds.IsEmpty)
				return Rectangle.Empty;
			Bounds.Inflate(0, _tabs.LogicalToDeviceUnits(LogicalDockProximity));
			return _tabs.RectangleToScreen(Bounds);
		}
	}

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Exception LastStartupScreenSettingsError { get; private set; }

	/// <summary>Session-only targets and screens without a registered normal definition cannot be reopened automatically.</summary>
	public bool CanMakeStartupScreen(ApplicationScreen screen) {
		return !_disposing && !_startupSettingsFinalizing && screen != null && !screen.IsDisposed && screen.CanRestoreAtStartup
			&& OwnsScreenAttachment(screen) && screen.Block != null && _engine.RegistrationBlocks.Contains(screen.Block, ReferenceEqualityComparer.Instance)
			&& TryGetBinding(screen, out var binding) && binding.Definition?.ScreenKind == ScreenKind.Normal
			&& (binding.Definition.StableKey != null || screen.Block.ScreenDefinitions.Count(definition => definition.ScreenType == binding.Definition.ScreenType) == 1);
	}

	public bool IsStartupScreen(ApplicationScreen screen) {
		return CanMakeStartupScreen(screen) && _startupScreenIdentity != null
			&& _startupScreenIdentity.MatchesRegistration(screen.Block, GetBinding(screen).Definition);
	}

	/// <summary>Persists an explicit user choice using the current app's settings provider. No control, caption, assembly version or target handle is stored.</summary>
	public async Task MakeStartupScreenAsync(ApplicationScreen screen, CancellationToken cancellationToken = default) {
		Guard.Ensure(CanMakeStartupScreen(screen), "This screen requires a registered, restorable identity. Supply WithStableKey for multiple registrations of the same screen type.");
		var identity = StartupScreenIdentity.FromScreen(screen, GetBinding(screen).Definition);
		var saving = SaveStartupScreenSettingsAsync(identity, cancellationToken);
		_startupSettingsWrites.Add(saving);
		try {
			await saving;
		} finally {
			_startupSettingsWrites.Remove(saving);
		}
	}

	public override void RegisterScreenTypes(IApplicationBlock Block) {
		Guard.ArgumentNotNull(Block, nameof(Block));
		ObjectDisposedException.ThrowIf(_disposing, this);
		using var update = EnterUpdateScope();
		var blocks = _engine.RegistrationBlocks.Contains(Block, ReferenceEqualityComparer.Instance) ? _engine.RegistrationBlocks : _engine.RegistrationBlocks.Append(Block).ToArray();
		var definitions = ApplicationHelper.GetScreenDefinitions(blocks);
		foreach (var definition in definitions)
			ApplicationHelper.ValidateScreenType(definition.ScreenType, typeof(ApplicationScreen));
		_engine.RegisterDefinitions(definitions);
		_engine.RegisterBlock(Block);
	}

	public override bool InitializeScreens(IEnumerable<IApplicationBlock> blocks) => InitializeScreens(blocks, null);

	public override bool UnregisterScreenTypes(IApplicationBlock block) {
		Guard.ArgumentNotNull(block, nameof(block));
		if (!UnregisterScreensCore(block))
			return false;
		return true;
	}

	public override ApplicationScreen ActivateScreen(IApplicationBlock block, Type screenType, string title = null)
		=> ActivateScreenCore(block, screenType, title);

	public override ApplicationScreen ActivateScreen(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition) {
		Guard.ArgumentNotNull(block, nameof(block));
		Guard.ArgumentNotNull(definition, nameof(definition));
		Guard.Argument(block.ScreenDefinitions.Contains(definition, ReferenceEqualityComparer.Instance), nameof(definition), "The screen definition is not owned by this block.");
		return ActivateScreenCore(block, definition.ScreenType, definition.Title, definition);
	}

	public override bool ShowScreen(ApplicationScreen Screen) => ShowScreenCore(Screen, true);

	/// <summary>Attaches a supplied contextual control to one exact registration without creating another definition.</summary>
	public override Task<bool> ShowScreenAsync(ApplicationScreen screen, ApplicationScreenRegistration registration, CancellationToken cancellationToken = default) {
		cancellationToken.ThrowIfCancellationRequested();
		Guard.ArgumentNotNull(screen, nameof(screen));
		Guard.ArgumentNotNull(screen.Block, nameof(screen));
		var definition = ApplicationHelper.ResolveScreenRegistration(screen.Block.ScreenDefinitions, registration);
		Guard.Argument(definition.ScreenType.IsInstanceOfType(screen), nameof(screen), "The supplied screen must match its registration.");
		Guard.Argument(!TryGetBinding(screen, out var binding) || ReferenceEquals(binding.Definition, definition), nameof(registration), "A retained screen cannot change registrations.");
		return Task.FromResult(ShowScreenCore(screen, true, definition));
	}

	public override bool ShowScreenUndocked(ApplicationScreen screen) => ShowScreenCore(screen, false, undocked: true);

	public override bool CloseScreen(ApplicationScreen Screen) => CloseScreens(new[] { Screen });

	public override bool CloseScreens(IEnumerable<ApplicationScreen> screens) {
		var operation = _engine.CloseScreensAsync(screens, CancellationToken.None);
		WaitOnUIThread(operation);
		return operation.GetAwaiter().GetResult();
	}

	public override bool CanCloseScreens(IEnumerable<ApplicationScreen> Screens) {
		Guard.ArgumentNotNull(Screens, nameof(Screens));
		var Closing = Screens.Distinct<ApplicationScreen>(ReferenceEqualityComparer.Instance).ToArray();
		foreach (var Screen in Closing) {
			Guard.ArgumentNotNull(Screen, nameof(Screens));
			Guard.Argument(ContainsScreen(Screen), nameof(Screens), "Screen does not belong to this host");
		}
		// Validate the entire operation before removing any screen.
		return Closing.All(CanHide);
	}

	public override bool UndockScreen(ApplicationScreen Screen) {
		Guard.ArgumentNotNull(Screen, nameof(Screen));
		Guard.Argument(ContainsScreen(Screen), nameof(Screen), "Screen does not belong to this host");
		if (ScreenMode != ScreenMode.MultiView || !IsPresented(Screen, GetBinding(Screen)) || Screen.ScreenKind == ScreenKind.Empty || Screen.ActivationMode == ScreenActivationMode.PermanentSingleton)
			return false;
		if (IsScreenUndocked(Screen))
			return true;
		if (!CanHide(Screen))
			return false;
		using var Update = EnterUpdateScope();
		if (ReferenceEquals(ActiveScreen, Screen))
			ChangeActiveScreen(null);
		var Binding = GetBinding(Screen);
		RemovePresentation(Screen, Binding);
		Binding.Window = CreateScreenForm(Screen);
		Binding.Window.Disposed += ScreenFormDisposed;
		_engine.SetOpen(Screen, true);
		SelectRemainingScreen();
		var Owner = FindForm();
		if (Owner != null)
			Binding.Window.Show(Owner);
		else
			Binding.Window.Show();
		Screen.NotifyShow();
		return true;
	}

	public override bool DockScreen(ApplicationScreen Screen) {
		Guard.ArgumentNotNull(Screen, nameof(Screen));
		Guard.Argument(ContainsScreen(Screen), nameof(Screen), "Screen does not belong to this host");
		var Binding = GetBinding(Screen);
		if (Binding.Window == null)
			return ShowScreen(Screen);
		if (!CanHide(Screen) || !CanHide(ActiveScreen))
			return false;
		using var Update = EnterUpdateScope();
		ChangeActiveScreen(null);
		RemovePresentation(Screen, Binding);
		AddPresentation(Screen, Binding);
		_tabs.SelectedTab = Binding.Tab;
		ChangeActiveScreen(Screen);
		Screen.NotifyShow();
		FindForm()?.Activate();
		return true;
	}

	public override bool IsScreenUndocked(ApplicationScreen Screen) => TryGetBinding(Screen, out var Binding) && Binding.Window != null;

	/// <summary>Previews a drop near the tab headers. Window drags use the caption's vertical center, rather than the cursor's height.</summary>
	public bool UpdateDockPreview(ApplicationScreen Screen, Point ScreenLocation, Rectangle? DraggedCaptionBounds = null) {
		var DockLocation = ScreenLocation;
		if (DraggedCaptionBounds is { } Caption) {
			if (Caption.Width <= 0 || Caption.Height <= 0 || ScreenLocation.X < Caption.Left || ScreenLocation.X >= Caption.Right) {
				ClearDockPreview();
				return false;
			}
			DockLocation.Y = Caption.Top + Caption.Height / 2;
		}
		if (!IsScreenUndocked(Screen) || !DockTargetBounds.Contains(DockLocation)) {
			ClearDockPreview();
			return false;
		}
		_tabs.ShowDockPreview(Screen.Title, _tabs.PointToClient(DockLocation));
		return true;
	}

	public void ClearDockPreview() => _tabs.HideDockPreview();

	public bool CompleteScreenDock(ApplicationScreen Screen, Point ScreenLocation, Rectangle? DraggedCaptionBounds = null) {
		if (!UpdateDockPreview(Screen, ScreenLocation, DraggedCaptionBounds))
			return false;
		var Index = _tabs.DockPreviewIndex;
		using var update = EnterUpdateScope();
		ClearDockPreview();
		if (!DockScreen(Screen))
			return false;
		_tabs.MoveTab(GetBinding(Screen).Tab!, Math.Min(Index, _tabs.TabCount - 1));
		return true;
	}

	public override bool TrySetScreenMode(ScreenMode Mode) {
		Guard.Argument(Mode == ScreenMode.SingleView || Mode == ScreenMode.MultiView, nameof(Mode), "Unknown screen mode");
		if (Mode == ScreenMode)
			return true;
		ClearDockPreview();
		var selected = ActiveScreen;
		var others = OpenScreens.Where(screen => !ReferenceEquals(screen, selected)).ToArray();
		if (Mode == ScreenMode.SingleView && !CanCloseScreens(others))
			return false;
		// The screens single view destroys answer their close question first.
		if (Mode == ScreenMode.SingleView && (!ConfirmClose(others.Where(screen => screen.ActivationMode != ScreenActivationMode.PermanentSingleton).ToArray())
			|| !ReferenceEquals(selected, ActiveScreen)))
			return false;
		if (Mode == ScreenMode.SingleView)
			WaitOnUIThread(SaveScreenSettingsAsync(others.Where(screen => screen.ActivationMode != ScreenActivationMode.PermanentSingleton), CancellationToken.None));
		using var update = EnterUpdateScope();
		if (Mode == ScreenMode.SingleView) {
			foreach (var screen in others) {
				if (screen.ActivationMode == ScreenActivationMode.PermanentSingleton)
					RemovePresentation(screen, GetBinding(screen));
				else
					DestroyScreen(screen);
			}
		}
		var active = ActiveScreen;
		if (active != null)
			RemovePresentation(active, GetBinding(active));
		_engine.SetMode(Mode);
		if (Mode == ScreenMode.MultiView) {
			foreach (var screen in Screens.Where(screen => screen.ActivationMode == ScreenActivationMode.PermanentSingleton && !ReferenceEquals(screen, active)))
				AddPresentation(screen, GetBinding(screen));
		}
		if (active != null) {
			AddPresentation(active, GetBinding(active));
			if (GetBinding(active).Tab != null)
				_tabs.SelectedTab = GetBinding(active).Tab;
		}
		return true;
	}

	internal IScope EnterPresentationScope() => EnterUpdateScope();

	// Decides once, against the running application's provider, whether this host offers the block.
	internal bool CheckBlockAvailability(IApplicationBlock block) => _engine.CheckAvailability(block);

	internal Task CompleteStartupScreenWritesAsync() {
		_startupSettingsFinalizing = true;
		return Task.WhenAll(_startupSettingsWrites.ToArray());
	}

	internal bool InitializeScreens(IEnumerable<IApplicationBlock> blocks, Action registerBlocks) {
		Guard.ArgumentNotNull(blocks, nameof(blocks));
		// A block this application does not offer is left out before its definitions, permanent screens or default can take part.
		var ordered = blocks.Distinct<IApplicationBlock>(ReferenceEqualityComparer.Instance).Where(CheckBlockAvailability).ToArray();
		var allBlocks = ordered.Concat(_engine.RegistrationBlocks.Where(block => !ordered.Contains(block, ReferenceEqualityComparer.Instance))).ToArray();
		var definitions = ApplicationHelper.GetScreenDefinitions(allBlocks);
		var replaceEmpty = ActiveScreen?.ScreenKind == ScreenKind.Empty && definitions.Any(definition =>
			IsPermanentDefinition(definition) && allBlocks.Any(block => block.ScreenDefinitions.Contains(definition, ReferenceEqualityComparer.Instance)
				&& !Screens.Any(screen => ReferenceEquals(screen.Block, block) && ReferenceEquals(GetBinding(screen).Definition, definition))));
		if (replaceEmpty && !CanHide(ActiveScreen))
			return false;
		using var update = EnterUpdateScope();
		// Block chrome and definitions are installed only after the current placeholder accepts the transition.
		registerBlocks?.Invoke();
		foreach (var block in ordered)
			RegisterScreenTypes(block);
		_engine.ReorderBlocks(allBlocks);
		_engine.InitializeState();
		var previous = ActiveScreen;
		EnsurePermanentScreens(definitions);
		IApplicationBlock startupOwner = null;
		var rememberedStartup = previous == null || replaceEmpty ? ResolveStartupScreen(allBlocks, out startupOwner) : null;
		var startup = previous == null ? ApplicationHelper.GetDefaultScreen(allBlocks) ?? (allBlocks.FirstOrDefault() is { } first ? _engine.GetBlockDefault(first) : null) : null;
		var restoredStartup = rememberedStartup != null && TryActivateStartupScreen(startupOwner, rememberedStartup);
		if (!restoredStartup) {
			if (replaceEmpty)
				ShowScreenCore(Screens.First(screen => screen.ActivationMode == ScreenActivationMode.PermanentSingleton), false);
			else if (startup != null)
				ActivateScreenCore(_engine.GetDefinitionOwner(startup), startup.ScreenType, startup.Title, requestedDefinition: startup);
			else if (previous != null && !ReferenceEquals(previous, ActiveScreen) && ContainsScreen(previous))
				ShowScreen(previous);
		}
		SelectRemainingScreen();
		return true;
	}

	// Finalization uses the same UI capture path after application exit guards have accepted the operation.
	internal async Task SaveScreenSettingsAsync(IEnumerable<ApplicationScreen> screens, CancellationToken token) {
		foreach (var screen in screens) {
			token.ThrowIfCancellationRequested();
			await screen.SaveSettingsAsync(token);
		}
	}

	private async Task SaveStartupScreenSettingsAsync(StartupScreenIdentity identity, CancellationToken cancellationToken) {
		await LoadStartupScreenSettingsAsync(cancellationToken);
		using var admission = await _startupSettingsGate.EnterScopeAsync(cancellationToken);
		try {
			var provider = _startupSettingsProvider ?? UserSettings.Provider;
			await Task.Run(() => {
				var settings = provider.Get<ApplicationStartupScreenSettings>();
				var previous = StartupScreenIdentity.FromSettings(settings);
				identity.CopyTo(settings);
				try { settings.Save(); }
				catch { previous.CopyTo(settings); throw; }
			}, cancellationToken);
			_startupScreenIdentity = identity;
			LastStartupScreenSettingsError = null;
		} catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
			throw;
		} catch (Exception error) {
			RecordStartupScreenSettingsError(error);
			throw;
		}
	}

	private bool IsPermanentDefinition(SharedUI.ApplicationScreenDefinition definition) => definition.ActivationMode == ScreenActivationMode.PermanentSingleton;

	private void EnsurePermanentScreens(SharedUI.ApplicationScreenDefinition[] definitions) {
		foreach (var registration in _engine.RegistrationBlocks.SelectMany(block => block.ScreenDefinitions
			.Where(definition => IsPermanentDefinition(definition) && definitions.Contains(definition, ReferenceEqualityComparer.Instance))
			.Select(definition => (Block: block, Definition: definition)))) {
			var block = registration.Block;
			var definition = registration.Definition;
			if (Screens.Any(screen => ReferenceEquals(screen.Block, block) && ReferenceEquals(GetBinding(screen).Definition, definition)))
				continue;
			var screen = CreateRegisteredScreen(block, definition);
			using var cleanup = Tools.Scope.ExecuteOnDispose(() => {
				if (!ContainsScreen(screen))
					screen.Dispose();
			});
			screen.Block = block;
			screen.ConfigureActivationMode(ScreenActivationMode.PermanentSingleton);
			screen.ScreenKind = definition.ScreenKind;
			screen.Title = definition.Title;
			var binding = RetainScreen(screen, definition);
			if (ScreenMode == ScreenMode.MultiView) {
				using var update = EnterUpdateScope();
				AddPresentation(screen, binding);
			}
		}
	}

	private bool UnregisterScreensCore(SharedUI.IApplicationBlock block) {
		if (!TryPrepareUnregisterScreens(block, out var closing))
			return false;
		UnregisterPreparedScreens(block, closing);
		return true;
	}

	// The half of unregistering a block that waits while other messages are handled: its screens answer their hide guards and their
	// close questions, and their settings are saved. A question is a dialog, so this runs before any update scope holds the window's
	// drawing; the window, which unregisters inside a presentation scope of its own, calls it first.
	internal bool TryPrepareUnregisterScreens(SharedUI.IApplicationBlock block, out ApplicationScreen[] closing) {
		closing = Screens.Where(screen => ReferenceEquals(screen.Block, block)).ToArray();
		if (!CanCloseScreens(closing) || !ConfirmClose(closing))
			return false;
		WaitOnUIThread(SaveScreenSettingsAsync(closing, CancellationToken.None));
		return true;
	}

	// The half that removes the block and the screens TryPrepareUnregisterScreens accepted, and asks nothing.
	internal void UnregisterPreparedScreens(SharedUI.IApplicationBlock block, ApplicationScreen[] closing) {
		// Remove the definitions first so fallback cannot recreate a screen owned by the departing block.
		using var update = EnterUpdateScope();
		_engine.UnregisterBlock((IApplicationBlock)block);
		CloseScreensCore(closing, false);
		EnsurePermanentScreens(_engine.Definitions);
		SelectRemainingScreen();
	}

	private ApplicationScreen ActivateScreenCore(IApplicationBlock Block, Type ScreenType, string Title,
		SharedUI.ApplicationScreenDefinition requestedDefinition = null, bool registerBlock = true, bool startupRestoration = false,
		CancellationToken cancellationToken = default) {
		Guard.ArgumentNotNull(Block, nameof(Block));
		Guard.ArgumentNotNull(ScreenType, nameof(ScreenType));
		ApplicationHelper.ValidateScreenType(ScreenType, typeof(ApplicationScreen));
		var definition = requestedDefinition ?? ApplicationHelper.ResolveScreenRegistration(Block.ScreenDefinitions, ApplicationScreenRegistration.ForType(ScreenType));
		// A request that is cancelled asks nobody
		cancellationToken.ThrowIfCancellationRequested();
		// The screen this activation takes off screen is asked first: its close question is a dialog, answered while the window handles
		// other messages, so it comes before the update scope holds the window's drawing and before the screen that follows is built.
		var asked = ActivationLeavesActiveScreen(Block, definition, startupRestoration) ? ActiveScreen : null;
		if (asked != null && !PermitLeavingActiveScreen())
			return null;
		// A request that was cancelled while the question was open does not act on its answer
		cancellationToken.ThrowIfCancellationRequested();
		// Shown before the transition suspends the window's drawing, so the status bar paints it ahead of the screen's construction.
		using var loading = ShowLoadingIndicator($"Opening {(!string.IsNullOrWhiteSpace(Title) ? Title : definition?.Title ?? ScreenType.Name)}…");
		using var update = EnterUpdateScope();
		if (registerBlock)
			RegisterScreenTypes(Block);
		if (definition?.ScreenKind == ScreenKind.Empty && OpenScreens.Length > 0)
			return null;
		var Existing = FindSingletonScreen(Block, definition);
		if (Existing != null)
			return (!startupRestoration || Existing.CanRestoreAtStartup) && (AnswerHolds(asked) ? ShowScreenCore(Existing, false) : ShowScreen(Existing)) ? Existing : null;

		var Created = CreateRegisteredScreen(Block, definition);
		using var Cleanup = Tools.Scope.ExecuteOnDispose(() => {
			if (!ContainsScreen(Created))
				Created.Dispose();
		});
		// A custom constructor can cancel its request before returning a newly created control.
		cancellationToken.ThrowIfCancellationRequested();
		if (startupRestoration && !Created.CanRestoreAtStartup)
			return null;
		Created.Block = Block;
		Created.ScreenKind = definition?.ScreenKind ?? ScreenKind.Normal;
		if (!string.IsNullOrWhiteSpace(Title))
			Created.Title = Title;
		if (string.IsNullOrWhiteSpace(Created.Title))
			Created.Title = ScreenType.Name;
		return ShowScreenCore(Created, !AnswerHolds(asked), definition, registerBlock) ? Created : null;
	}

	// Whether the screen an activation asked is still the one it takes off screen. Registering the block and building the next screen run
	// a product's code, which can change the active screen; the screen that is active then has agreed to nothing and is asked in turn.
	private bool AnswerHolds(ApplicationScreen asked) => asked != null && ReferenceEquals(asked, ActiveScreen);

	private ApplicationScreen FindSingletonScreen(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition)
		=> Screens.FirstOrDefault(screen => ReferenceEquals(screen.Block, block) && ReferenceEquals(GetBinding(screen).Definition, definition) && ApplicationHelper.IsSingleton(screen.ActivationMode));

	// Whether activating a registration takes the active screen off screen, as far as that is known before the activation starts. A
	// startup restoration replaces only the placeholder and decides once its screen is built, so it asks where the screen is shown.
	private bool ActivationLeavesActiveScreen(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition, bool startupRestoration) {
		var active = ActiveScreen;
		if (active == null || startupRestoration || definition?.ScreenKind == ScreenKind.Empty && OpenScreens.Length > 0)
			return false;
		var existing = FindSingletonScreen(block, definition);
		// A screen that is already active, or in a window of its own, is shown without leaving the active one
		return existing == null || !ReferenceEquals(existing, active) && GetBinding(existing).Window == null;
	}

	// Asks the active screen whether a transition may take it off screen: its hide guard, and its close question when the transition
	// destroys it. Other messages may be handled before the answer comes, so the answer holds only while that screen is still the active one.
	private bool PermitLeavingActiveScreen() {
		var leaving = ActiveScreen;
		if (!CanHide(leaving))
			return false;
		return !ClosesWhenLeft(leaving) || ConfirmClose(new[] { leaving }) && ReferenceEquals(leaving, ActiveScreen);
	}

	private bool ShowScreenCore(ApplicationScreen Screen, bool checkHide, SharedUI.ApplicationScreenDefinition requestedDefinition = null,
		bool registerBlock = true, bool selectTab = true, bool undocked = false) {
		Guard.ArgumentNotNull(Screen, nameof(Screen));
		Guard.Argument(!Screen.IsDisposed, nameof(Screen), "Cannot show a disposed screen");
		Guard.Argument(Screen.Host == null || OwnsScreenAttachment(Screen), nameof(Screen), "Screen already belongs to another host");
		ObjectDisposedException.ThrowIf(_disposing, this);
		if (registerBlock && Screen.Host == null && Screen.Block != null)
			RegisterScreenTypes(Screen.Block);
		var ScreenType = Screen.GetType();
		var definition = requestedDefinition ?? (TryGetBinding(Screen, out var currentBinding) ? currentBinding.Definition
			: ResolveSuppliedScreenDefinition(Screen));
		if (Screen.Host == null && definition?.ActivationMode is { } activationMode)
			Screen.ConfigureActivationMode(activationMode);
		if (Screen.Host == null && definition != null)
			Screen.ScreenKind = definition.ScreenKind;
		ApplicationHelper.ValidateScreenPolicy(Screen.ActivationMode, Screen.ScreenKind);
		if (undocked && (ScreenMode != ScreenMode.MultiView || Screen.ScreenKind != ScreenKind.Normal || Screen.ActivationMode == ScreenActivationMode.PermanentSingleton))
			return false;
		if (Screen.ScreenKind == ScreenKind.Empty && OpenScreens.Length > 0)
			return false;
		Guard.Argument(!ApplicationHelper.IsSingleton(Screen.ActivationMode)
			|| !Screens.Any(existing => !ReferenceEquals(existing, Screen) && (definition != null ? ReferenceEquals(existing.Block, Screen.Block) && ReferenceEquals(GetBinding(existing).Definition, definition)
				: existing.GetType() == ScreenType && ReferenceEquals(existing.Block, Screen.Block))),
			nameof(Screen), "A single-instance screen for this registration already exists; use OpenScreenAsync to select it");
		if (TryGetBinding(Screen, out var Binding) && Binding.Window != null) {
			if (Binding.Window.WindowState == FormWindowState.Minimized)
				Binding.Window.WindowState = FormWindowState.Normal;
			Binding.Window.Activate();
			return true;
		}
		if (undocked) {
			using var undockedUpdate = EnterUpdateScope(repaintImmediately: selectTab);
			if (Binding != null && IsPresented(Screen, Binding))
				return UndockScreen(Screen);
			Binding ??= RetainScreen(Screen, definition);
			Binding.Window = CreateScreenForm(Screen);
			Binding.Window.Disposed += ScreenFormDisposed;
			_engine.SetOpen(Screen, true);
			if (FindForm() is { } owner)
				Binding.Window.Show(owner);
			else
				Binding.Window.Show();
			Screen.NotifyShow();
			return true;
		}
		if (ReferenceEquals(Screen, ActiveScreen)) {
			_engine.SelectScreen(Screen);
			return true;
		}
		// A screen this transition destroys answers its close question first. Other messages may be handled before the answer comes, so
		// what was read before it is read again. An activation has asked already, before it held the window's drawing.
		if (checkHide) {
			if (!PermitLeavingActiveScreen() || Screen.IsDisposed)
				return false;
			TryGetBinding(Screen, out Binding);
		}
		var Previous = ActiveScreen;
		if (ClosesWhenLeft(Previous))
			WaitOnUIThread(Previous.SaveSettingsAsync());
		using var update = EnterUpdateScope(repaintImmediately: selectTab);
		ChangeActiveScreen(null);
		if (Previous != null && (ScreenMode == ScreenMode.SingleView || Previous.ScreenKind == ScreenKind.Empty)) {
			RemovePresentation(Previous, GetBinding(Previous));
			if (Previous.ActivationMode == ScreenActivationMode.MultiInstance)
				DestroyScreen(Previous);
		}
		if (Binding == null)
			Binding = RetainScreen(Screen, definition);
		if (!IsPresented(Screen, Binding))
			AddPresentation(Screen, Binding);
		if (selectTab && Binding.Tab != null)
			_tabs.SelectedTab = Binding.Tab;
		ChangeActiveScreen(Screen);
		Screen.NotifyShow();
		return true;
	}

	private async void CloseAllRequested() {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await CloseAllScreensAsync();
		});
		if (error != null) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	private async void CloseOthersRequested(ApplicationScreen screen) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			await CloseAllOtherScreensAsync(screen);
		});
		if (error != null) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	// All guards succeed before capturing preferences; failed writes keep every screen retained and retryable.
	private async Task<bool> CloseAcceptedScreensAsync(IEnumerable<ApplicationScreen> screens, CancellationToken token) {
		Guard.ArgumentNotNull(screens, nameof(screens));
		var closing = screens.Distinct<ApplicationScreen>(ReferenceEqualityComparer.Instance).ToArray();
		if (closing.Any(screen => screen?.ActivationMode == ScreenActivationMode.PermanentSingleton) || !CanCloseScreens(closing))
			return false;
		token.ThrowIfCancellationRequested();

		// Every screen then answers its close question, and one refusal keeps them all.
		if (!await ConfirmCloseAsync(closing, token))
			return false;

		// Accepted tabs leave the strip at once and the next screen paints, before their settings are written and their controls disposed.
		var withdrawn = WithdrawTabs(closing);
		try {
			using var loading = ShowLoadingIndicator(closing.Length == 1 ? $"Closing {closing[0].Title}…" : $"Closing {closing.Length} Screens…");
			await SaveScreenSettingsAsync(closing, token);
		} catch {
			RestoreTabs(withdrawn);
			throw;
		}

		// Withdrawn screens are no longer drawn, so they are destroyed without suspending the window's painting.
		if (closing.Any(screen => GetBinding(screen).Tab != null || GetBinding(screen).Window != null || ReferenceEquals(screen, ActiveScreen)))
			CloseScreensCore(closing);
		else
			DestroyWithdrawnScreens(closing);
		foreach (var tab in withdrawn)
			tab.Page.Dispose();
		return true;
	}

	// Takes the closing screens' tabs off the strip and shows the screen that follows them, keeping each page to restore or dispose.
	private WithdrawnTab[] WithdrawTabs(ApplicationScreen[] closing) {
		// Only tabbed screens are withdrawn; a window or the single view closes as before.
		var tabbed = closing.Where(screen => GetBinding(screen).Tab != null).ToArray();
		if (tabbed.Length == 0)
			return Array.Empty<WithdrawnTab>();
		var active = ActiveScreen;
		using var update = EnterUpdateScope();
		var nextScreen = GetScreenAfterClosing(tabbed);
		var withdrawn = tabbed.Select(screen => new WithdrawnTab(screen, GetBinding(screen).Tab, _tabs.TabPages.IndexOf(GetBinding(screen).Tab), ReferenceEquals(screen, active)))
			.OrderBy(tab => tab.Index).ToArray();
		if (active != null && tabbed.Contains(active, ReferenceEqualityComparer.Instance))
			ChangeActiveScreen(null);
		foreach (var tab in withdrawn) {
			_tabs.TabPages.Remove(tab.Page);
			GetBinding(tab.Screen).Tab = null;
		}
		SelectRemainingScreen(nextScreen, showEmptyScreen: false);
		return withdrawn;
	}

	// Puts withdrawn tabs back where they were after a close failed, and shows the screen that was active among them.
	private void RestoreTabs(WithdrawnTab[] withdrawn) {
		// The screens are still retained, so only their pages and the selection return.
		if (withdrawn.Length == 0 || _disposing)
			return;
		using var update = EnterUpdateScope();
		foreach (var tab in withdrawn.Where(tab => ContainsScreen(tab.Screen))) {
			_tabs.TabPages.Insert(Math.Min(tab.Index, _tabs.TabPages.Count), tab.Page);
			GetBinding(tab.Screen).Tab = tab.Page;
		}
		if (withdrawn.FirstOrDefault(tab => tab.WasActive && ContainsScreen(tab.Screen)) is { } previous)
			ShowScreen(previous.Screen);
	}

	// Releases screens whose tabs were withdrawn, deferring the host's change notifications until all are gone.
	private void DestroyWithdrawnScreens(ApplicationScreen[] closing) {
		// Nothing withdrawn is on screen, so no rendering scope is needed.
		using var notifications = _engine.DeferChanges();
		foreach (var screen in closing)
			DestroyScreen(screen);
	}

	// Native callbacks can await persistence without holding rendering/layout scopes across the write.
	private async void CloseRequested(ApplicationScreen screen) {
		try {
			await CloseScreenAsync(screen);
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	// Legacy synchronous native entry points retain their existing message-pumping convention.
	private static void WaitOnUIThread(Task operation) {
		while (!operation.IsCompleted) {
			System.Windows.Forms.Application.DoEvents();
			if (!operation.IsCompleted)
				Thread.Sleep(1);
		}
		operation.GetAwaiter().GetResult();
	}

	private void CloseScreensCore(ApplicationScreen[] Closing, bool selectRemaining = true) {
		using var Update = EnterUpdateScope();
		var nextScreen = GetScreenAfterClosing(Closing);
		if (ActiveScreen != null && Closing.Contains(ActiveScreen, ReferenceEqualityComparer.Instance))
			ChangeActiveScreen(null);
		foreach (var Screen in Closing)
			DestroyScreen(Screen);
		if (selectRemaining)
			SelectRemainingScreen(nextScreen, showEmptyScreen: false);
	}

	private ApplicationScreen GetScreenAfterClosing(ApplicationScreen[] closing) {
		if (ActiveScreen == null || !closing.Contains(ActiveScreen, ReferenceEqualityComparer.Instance))
			return null;
		// Native removal chooses a page of its own. Resolve the successor against the visual order before any page is removed.
		var tabs = _tabs.TabPages.Cast<TabPage>().Select(page => (ApplicationScreen)page.Tag).ToArray();
		var activeIndex = Array.FindIndex(tabs, screen => ReferenceEquals(screen, ActiveScreen));
		return activeIndex < 0 ? null : ApplicationHelper.GetScreenAfterClosing(tabs, activeIndex, closing);
	}

	protected virtual ApplicationScreen CreateScreen(IApplicationBlock Block, Type ScreenType) {
		var Owner = FindForm();
		if (Owner != null && TypeActivator.TryActivateWithCompatibleArgs(ScreenType, new object[] { Block, Owner }, out var Instance))
			return (ApplicationScreen)Instance;
		if (TypeActivator.TryActivateWithCompatibleArgs(ScreenType, new object[] { Block }, out Instance))
			return (ApplicationScreen)Instance;
		return TypeActivator.ActivateWithCompatibleArgs<ApplicationScreen>(ScreenType, Array.Empty<object>());
	}

	// Activators create controls on this UI thread; only a new unattached result transfers to this attempt.
	private ApplicationScreen CreateRegisteredScreen(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition) {
		var activator = (definition as ApplicationScreenDefinition)?.Activator;
		var owner = FindForm();
		// Startup activation precedes deferred block-parent notifications; the containing form already owns its application.
		var application = block.Parent ?? (owner as BlockMainForm)?.Application;
		var screen = activator == null ? CreateScreen(block, definition.ScreenType)
			: activator(new ApplicationScreenActivationContext(block, this, definition,
				(application as Application)?.ApplicationServices, owner));
		Guard.Ensure(screen != null, "The registered screen activator returned null.");
		Guard.Ensure(screen.Host == null && screen.Parent == null && !ContainsScreen(screen),
			"The registered screen activator returned an already hosted or parented control; its existing owner is preserved.");
		Guard.Ensure(!screen.IsDisposed && !screen.Disposing, "The registered screen activator returned a disposed control.");

		var accepted = false;
		using var cleanup = Tools.Scope.ExecuteOnDispose(() => {
			if (!accepted)
				screen.Dispose();
		});
		Guard.Ensure(definition.ScreenType.IsInstanceOfType(screen), "The registered screen activator returned an incompatible control type.");
		Guard.Ensure(screen.Block == null || ReferenceEquals(screen.Block, block), "The registered screen activator returned a control for another block.");
		accepted = true;
		return screen;
	}

	// Supplied controls may retain the legacy unregistered path, but registered types must resolve unambiguously.
	private SharedUI.ApplicationScreenDefinition ResolveSuppliedScreenDefinition(ApplicationScreen screen) {
		var definitions = (screen.Block?.ScreenDefinitions ?? _engine.Definitions).Where(definition => definition.ScreenType == screen.GetType()).ToArray();
		if (definitions.Length == 0)
			return null;
		Guard.Argument(definitions.Length == 1, nameof(screen), "Set the screen's owning block and exact registration when this type has multiple registrations.");
		screen.Block ??= _engine.GetDefinitionOwner(definitions[0]);
		return definitions[0];
	}

	protected virtual ApplicationScreenForm CreateScreenForm(ApplicationScreen Screen) => new(this, Screen);

	protected override void Dispose(bool disposing) {
		if (!disposing || _disposing) {
			base.Dispose(disposing);
			return;
		}
		var errors = new List<Exception>();
		_disposing = true;
		Tools.Exceptions.ExecuteCapturingException(ClearDockPreview, errors);
		ScreenTransitionScope update = default;
		Tools.Exceptions.ExecuteCapturingException(() => update = EnterUpdateScope(), errors);
		using (Tools.Scope.ExecuteOnDispose(() => {
			Tools.Exceptions.ExecuteCapturingException(() => update?.Dispose(), errors);
		})) {
			Tools.Exceptions.ExecuteCapturingException(() => ChangeActiveScreen(null), errors);
			foreach (var screen in Screens)
				Tools.Exceptions.ExecuteCapturingException(() => DestroyScreen(screen), errors);
			Tools.Exceptions.ExecuteCapturingException(_engine.Dispose, errors);
		}
		Tools.Exceptions.ExecuteCapturingException(() => base.Dispose(disposing), errors);
		Tools.Exceptions.ExecuteCapturingException(_tabImages.Dispose, errors);
		if (errors.Count == 1)
			ExceptionDispatchInfo.Capture(errors[0]).Throw();
		if (errors.Count > 1)
			throw new AggregateException(errors);
	}

	private async Task LoadStartupScreenSettingsCoreAsync() {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			_startupSettingsProvider = UserSettings.Provider;
			var provider = _startupSettingsProvider;
			_startupScreenIdentity = await Task.Run(() => StartupScreenIdentity.FromSettings(provider.Get<ApplicationStartupScreenSettings>()));
			LastStartupScreenSettingsError = null;
		});
		if (error != null) {
			RecordStartupScreenSettingsError(error);
		}
	}

	private SharedUI.ApplicationScreenDefinition ResolveStartupScreen(IEnumerable<IApplicationBlock> blocks, out IApplicationBlock owner) {
		owner = null;
		if (_startupScreenIdentity == null || string.IsNullOrEmpty(_startupScreenIdentity.ScreenTypeName))
			return null;
		var owners = blocks.Where(block => _startupScreenIdentity.MatchesBlock(block)).ToArray();
		if (owners.Length != 1)
			return null;
		var definitions = owners[0].ScreenDefinitions.Where(definition => definition.ScreenKind == ScreenKind.Normal
			&& _startupScreenIdentity.MatchesRegistration(owners[0], definition)).ToArray();
		if (definitions.Length != 1)
			return null;
		var definition = definitions[0];
		var candidate = Screens.FirstOrDefault(screen => ReferenceEquals(GetBinding(screen).Definition, definition));
		if (candidate != null && !candidate.CanRestoreAtStartup)
			return null;
		owner = owners[0];
		return definition;
	}

	private void RecordStartupScreenSettingsError(Exception error) {
		LastStartupScreenSettingsError = error;
		Tools.Exceptions.ExecuteIgnoringException(() => ((ActiveBlock ?? SelectedBlock)?.Parent?.Logger ?? SystemLog.Logger).Exception(error, "Unable to load or save the startup screen preference."));
	}

	private bool TryActivateStartupScreen(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition) {
		var activated = false;
		Tools.Exceptions.Execute(() => activated = ActivateScreenCore(block, definition.ScreenType, definition.Title,
			requestedDefinition: definition, startupRestoration: true) != null, RecordStartupScreenSettingsError);
		return activated;
	}

	private sealed record StartupScreenIdentity(string PluginName, string BlockName, string ScreenTypeName, string ScreenAssemblyName, string RegistrationKey) {
		public static StartupScreenIdentity FromScreen(ApplicationScreen screen, SharedUI.ApplicationScreenDefinition definition) {
			return new(screen.Block.Source?.Name ?? string.Empty, screen.Block.Name,
				definition.ScreenType.FullName, definition.ScreenType.Assembly.GetName().Name, ApplicationHelper.GetScreenRegistrationKey(screen.Block, definition));
		}

		public static StartupScreenIdentity FromSettings(ApplicationStartupScreenSettings settings) => new(settings.PluginName ?? string.Empty, settings.BlockName ?? string.Empty,
			settings.ScreenTypeName ?? string.Empty, settings.ScreenAssemblyName ?? string.Empty, settings.RegistrationKey ?? string.Empty);

		public bool MatchesBlock(IApplicationBlock block) => string.Equals(PluginName, block.Source?.Name ?? string.Empty, StringComparison.Ordinal)
			&& string.Equals(BlockName, block.Name, StringComparison.Ordinal);

		public bool MatchesType(Type type) => string.Equals(ScreenTypeName, type.FullName, StringComparison.Ordinal)
			&& string.Equals(ScreenAssemblyName, type.Assembly.GetName().Name, StringComparison.Ordinal);

		// Legacy type-only choices restore only when one registration can own the saved preference.
		public bool MatchesRegistration(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition) {
			if (!MatchesBlock(block) || !MatchesType(definition.ScreenType))
				return false;
			var uniqueType = block.ScreenDefinitions.Count(candidate => candidate.ScreenType == definition.ScreenType) == 1;
			if (string.IsNullOrEmpty(RegistrationKey))
				return uniqueType;
			return (definition.StableKey != null || uniqueType)
				&& string.Equals(RegistrationKey, ApplicationHelper.GetScreenRegistrationKey(block, definition), StringComparison.Ordinal);
		}

		public void CopyTo(ApplicationStartupScreenSettings settings) {
			settings.PluginName = PluginName;
			settings.BlockName = BlockName;
			settings.ScreenTypeName = ScreenTypeName;
			settings.ScreenAssemblyName = ScreenAssemblyName;
			settings.RegistrationKey = RegistrationKey;
		}
	}

	private ScreenTransitionScope EnterUpdateScope(bool repaintImmediately = true) => new(this, repaintImmediately);

	// The window's loading indicator for a screen change, or null for a host outside a window that offers one.
	private IScope ShowLoadingIndicator(string message) => _disposing ? null : UserInterfaceServices?.LoadingIndicator.Show(message);

	private static bool CanHide(ApplicationScreen? Screen) {
		var Cancel = false;
		Screen?.NotifyHideScreen(ref Cancel);
		return !Cancel;
	}

	// Whether showing another screen destroys this one: a multi-instance screen is not kept off screen, in single view or as a placeholder.
	private bool ClosesWhenLeft(ApplicationScreen? screen)
		=> screen?.ActivationMode == ScreenActivationMode.MultiInstance && (ScreenMode == ScreenMode.SingleView || screen.ScreenKind == ScreenKind.Empty);

	// Asks the screens that are about to be closed, in order, once every hide guard allowed the close. The first refusal ends the asking.
	// A screen that left the host while a question was open ends the close too, since what was asked no longer holds.
	internal async Task<bool> ConfirmCloseAsync(IEnumerable<ApplicationScreen> screens, CancellationToken token) {
		Guard.ArgumentNotNull(screens, nameof(screens));
		var closing = screens.ToArray();
		foreach (var screen in closing) {
			if (!await screen.NotifyClosingAsync(token))
				return false;
			token.ThrowIfCancellationRequested();
		}
		return !_disposing && closing.All(ContainsScreen);
	}

	// The synchronous entry points wait for the answers while messages are handled, as they do while a screen's settings are saved.
	private bool ConfirmClose(ApplicationScreen[] closing) {
		var asking = ConfirmCloseAsync(closing, CancellationToken.None);
		WaitOnUIThread(asking);
		return asking.GetAwaiter().GetResult();
	}

	private void ChangeActiveScreen(ApplicationScreen? Screen) {
		if (ReferenceEquals(Screen, ActiveScreen))
			return;
		if (!_updating || !_activeSelectionChanged)
			OnActiveScreenChanging(ActiveScreen);
		_activeSelectionChanged = _updating;
		_engine.SelectScreen(Screen);
		if (!_updating) {
			UpdatePresentationVisibility();
			OnActiveScreenChanged(Screen);
		}
	}

	private bool ContainsScreen(ApplicationScreen screen) => screen != null && _screens.ContainsKey(screen);

	// Accept only this root's canonical detached projection; an adapter alone cannot transfer screen ownership.
	private bool OwnsScreenAttachment(ApplicationScreen screen) {
		if (ReferenceEquals(screen.Host, this))
			return true;
		return screen.Host is DetachedApplicationScreenHost detached && ReferenceEquals(detached.RootHost, this)
			&& ReferenceEquals(detached.ActiveScreen, screen) && TryGetBinding(screen, out var binding)
			&& ReferenceEquals(binding.Window?.ScreenHost, detached);
	}

	private bool TryGetBinding(ApplicationScreen screen, out ScreenBinding binding) {
		binding = null;
		return screen != null && _screens.TryGetValue(screen, out binding);
	}

	private ScreenBinding GetBinding(ApplicationScreen screen) {
		Guard.Argument(TryGetBinding(screen, out var binding), nameof(screen), "Screen does not belong to this host.");
		return binding;
	}

	private bool IsPresented(ApplicationScreen screen, ScreenBinding binding) => binding.Tab != null || binding.Window != null || ReferenceEquals(screen.Parent, _singleView);

	private ScreenBinding RetainScreen(ApplicationScreen screen, SharedUI.ApplicationScreenDefinition requestedDefinition = null) {
		var definition = requestedDefinition ?? ResolveSuppliedScreenDefinition(screen);
		// Registration, block and plugin already own the actual provider-loaded settings instances.
		screen.AttachSettings(definition?.Settings, screen.Block?.BlockSettings, screen.Block?.Source?.PluginSettings);
		var binding = new ScreenBinding { Definition = definition, ImageKey = Guid.NewGuid().ToString("N") };
		var image = screen.ScreenImage
			?? definition?.Activators.OfType<IApplicationMenuItem>().Select(item => item.Image16x16).FirstOrDefault(candidate => candidate != null);
		if (image != null)
			_tabImages.Images.Add(binding.ImageKey, image);
		_engine.Retain(screen, definition);
		_screens.Add(screen, binding);
		if (screen.ActivationMode == ScreenActivationMode.PermanentSingleton)
			_engine.SetOpen(screen, true);
		screen.TextChanged += ScreenTextChanged;
		screen.ScreenDestroyed += ScreenDestroyed;
		_engine.NotifyScreenChanged(screen);
		return binding;
	}

	private void UpdatePresentationVisibility() {
		var tabless = ScreenMode == ScreenMode.SingleView || ActiveScreen?.ScreenKind == ScreenKind.Empty;
		_tabs.Visible = !tabless;
		_singleView.Visible = tabless;
		if (tabless)
			_singleView.BringToFront();
		else
			_tabs.BringToFront();
	}

	private void AddPresentation(ApplicationScreen Screen, ScreenBinding Binding) {
		Screen.Dock = DockStyle.Fill;
		if (ScreenMode == ScreenMode.MultiView && Screen.ScreenKind == ScreenKind.Normal) {
			Binding.Tab = new TabPage(Screen.Title) { Tag = Screen, Padding = Padding.Empty,
				ImageKey = _tabImages.Images.ContainsKey(Binding.ImageKey) ? Binding.ImageKey : string.Empty };
			Binding.Tab.Controls.Add(Screen);
			_tabs.TabPages.Add(Binding.Tab);
		} else {
			_singleView.Controls.Add(Screen);
		}
		_engine.SetOpen(Screen, true);
	}

	private void RemovePresentation(ApplicationScreen Screen, ScreenBinding Binding) {
		Screen.Parent?.Controls.Remove(Screen);
		if (Binding.Tab != null) {
			_tabs.TabPages.Remove(Binding.Tab);
			Binding.Tab.Dispose();
			Binding.Tab = null;
		}
		if (Binding.Window != null) {
			var Window = Binding.Window;
			Binding.Window = null;
			Window.Disposed -= ScreenFormDisposed;
			Window.ReleaseScreen();
			Window.Dispose();
		}
		if (Screen.ActivationMode != ScreenActivationMode.PermanentSingleton)
			_engine.SetOpen(Screen, false);
	}

	private void DestroyScreen(ApplicationScreen Screen) {
		var Binding = GetBinding(Screen);
		Screen.TextChanged -= ScreenTextChanged;
		Screen.ScreenDestroyed -= ScreenDestroyed;
		RemovePresentation(Screen, Binding);
		_screens.Remove(Screen);
		_tabImages.Images.RemoveByKey(Binding.ImageKey);
		using var remove = Tools.Scope.ExecuteOnDispose(() => _engine.Remove(Screen));
		Screen.Dispose();
	}

	private void SelectRemainingScreen(ApplicationScreen preferredScreen = null, bool showEmptyScreen = true) {
		if (ActiveScreen != null || _disposing)
			return;
		// During a batched close the native selection can still name a removed page.
		var selectedIndex = _tabs.SelectedIndex;
		var next = preferredScreen ?? (selectedIndex >= 0 && selectedIndex < _tabs.TabPages.Count
			? _tabs.TabPages[selectedIndex].Tag as ApplicationScreen : null);
		next ??= Screens.FirstOrDefault(screen => IsPresented(screen, GetBinding(screen)) && GetBinding(screen).Window == null && screen.ScreenKind == ScreenKind.Normal);
		if (showEmptyScreen || ScreenMode == ScreenMode.SingleView)
			next ??= Screens.FirstOrDefault(screen => screen.ActivationMode == ScreenActivationMode.PermanentSingleton
				&& (showEmptyScreen || screen.ScreenKind == ScreenKind.Normal));
		if (next != null) {
			ShowScreen(next);
			return;
		}
		if (!showEmptyScreen || OpenScreens.Length > 0)
			return;
		var empty = ApplicationHelper.GetEmptyScreen(_engine.RegistrationBlocks);
		if (empty != null)
			ActivateScreenCore(_engine.GetDefinitionOwner(empty), empty.ScreenType, empty.Title, requestedDefinition: empty, registerBlock: false);
	}

	private void TabSelecting(object? Sender, TabControlCancelEventArgs Args) {
		if (!_updating && !_tabs.Reordering && Args.TabPage?.Tag is ApplicationScreen Screen)
			// The native control is already selecting this page. Complete the host transition without selecting it again or painting before native input returns.
			Args.Cancel = !ShowScreenCore(Screen, true, selectTab: false);
	}

	private void SynchronizeTabOrder() {
		using var update = EnterUpdateScope();
		var ordered = _tabs.TabPages.Cast<TabPage>().Select(page => (ApplicationScreen)page.Tag).ToArray();
		for (var index = 0; index < ordered.Length; index++)
			_engine.Move(ordered[index], index);
	}

	private void ScreenTextChanged(object? Sender, EventArgs Args) {
		if (Sender is not ApplicationScreen screen || !TryGetBinding(screen, out var binding))
			return;
		if (binding.Tab != null)
			binding.Tab.Text = screen.Title;
		_engine.NotifyScreenChanged(screen);
	}

	private void ScreenDestroyed(object? Sender, EventArgs Args) {
		if (_disposing || Sender is not ApplicationScreen Screen || !ContainsScreen(Screen))
			return;
		using var Update = EnterUpdateScope();
		var nextScreen = GetScreenAfterClosing(new[] { Screen });
		if (ReferenceEquals(ActiveScreen, Screen))
			ChangeActiveScreen(null);
		Screen.TextChanged -= ScreenTextChanged;
		Screen.ScreenDestroyed -= ScreenDestroyed;
		var binding = GetBinding(Screen);
		RemovePresentation(Screen, binding);
		_screens.Remove(Screen);
		_engine.Remove(Screen);
		SelectRemainingScreen(nextScreen, showEmptyScreen: false);
	}

	private void ScreenFormDisposed(object? Sender, EventArgs Args) {
		if (_disposing || Sender is not ApplicationScreenForm Window || !TryGetBinding(Window.Screen, out var Binding) || !ReferenceEquals(Binding.Window, Window))
			return;
		using var Update = EnterUpdateScope();
		Binding.Window = null;
		DestroyScreen(Window.Screen);
		SelectRemainingScreen(showEmptyScreen: false);
	}

	private void TabDragEnter(object? Sender, DragEventArgs Args) {
		if ((Args.AllowedEffect & DragDropEffects.Move) != 0 && Args.Data?.GetData(typeof(ApplicationScreen)) is ApplicationScreen Screen
			&& UpdateDockPreview(Screen, new Point(Args.X, Args.Y))) {
			Args.Effect = DragDropEffects.Move;
			return;
		}
		Args.Effect = DragDropEffects.None;
		ClearDockPreview();
	}

	private void TabDragDrop(object? Sender, DragEventArgs Args) {
		if (Args.Data?.GetData(typeof(ApplicationScreen)) is ApplicationScreen Screen)
			Args.Effect = CompleteScreenDock(Screen, new Point(Args.X, Args.Y)) ? DragDropEffects.Move : DragDropEffects.None;
		ClearDockPreview();
	}

	// A tab taken off the strip while its screen closes: its page, its place, and whether its screen was the active one.
	private sealed record WithdrawnTab(ApplicationScreen Screen, TabPage Page, int Index, bool WasActive);

	private sealed class ScreenBinding {
		public SharedUI.ApplicationScreenDefinition Definition { get; init; }
		public string ImageKey { get; init; }
		public TabPage? Tab { get; set; }
		public ApplicationScreenForm? Window { get; set; }
	}

	private sealed class ScreenTransitionScope : WinFormsSyncDisposableBase, IScope {
		private readonly ApplicationScreenHost _owner;
		private ControlRenderingScope _window;
		private ControlRenderingScope _rendering;
		private ActionScope? _notifications;

		public ScreenTransitionScope(ApplicationScreenHost owner, bool repaintImmediately) {
			_owner = owner;
			if (_owner._updateDepth++ > 0)
				return;
			_owner._updating = true;
			_owner._activeSelectionChanged = false;
			var entered = false;
			using var rollback = Tools.Scope.ExecuteOnDispose(() => {
				if (entered)
					return;
				Tools.Exceptions.ExecuteIgnoringException(() => _notifications?.Dispose());
				Tools.Exceptions.ExecuteIgnoringException(() => _rendering?.Dispose());
				Tools.Exceptions.ExecuteIgnoringException(() => _window?.Dispose());
				_owner._updateDepth--;
				_owner._updating = false;
				_owner._activeSelectionChanged = false;
			});
			if (!_owner._disposing) {
				// The host's tree, which the transition changes, is redrawn whole. The window around it holds its paint requests instead, so its
				// menus, tool bars and status strip repaint only what the transition changed in them.
				var window = _owner.FindForm();
				if (window != null && !window.IsDisposed && !window.Disposing)
					_window = window.EnterRenderingScope(RenderingSuppression.Layout | RenderingSuppression.Paint, repaintImmediately);
				_rendering = _owner.EnterRenderingScope(repaintImmediately);
			}
			_notifications = _owner._engine.DeferChanges();
			entered = true;
		}

		protected override void DisposeInternal() {
			if (--_owner._updateDepth > 0)
				return;
			// The window's scope ends last, so the host is released and painted together with the window's held areas.
			using var window = _window;
			using var rendering = _rendering;
			try {
				using var state = Tools.Scope.ExecuteOnDispose(() => {
					_owner._updating = false;
					_owner._activeSelectionChanged = false;
				});
				if (!_owner._disposing)
					_owner.UpdatePresentationVisibility();
				_owner._updating = false;
				if (_owner._activeSelectionChanged && !_owner._disposing)
					_owner.OnActiveScreenChanged(_owner.ActiveScreen);
			} finally {
				_notifications?.Dispose();
			}
		}


	}

	/// <summary>Tracks actual native controls in the common host while synchronous presentation remains on the UI thread.</summary>
	private sealed class NativeScreenHostEngine : SharedUI.ApplicationScreenHost<IApplicationBlock, ApplicationScreen> {
		private readonly ApplicationScreenHost _owner;

		public NativeScreenHostEngine(ApplicationScreenHost owner)
			: base(new NativeServices(owner)) {
			_owner = owner;
			SetTrackedScreenMode(ScreenMode.SingleView);
		}

		protected override SharedUI.IApplicationScreenHost ScreenOwner => _owner;

		// Blocks are admitted after construction, when the owning control can reach its application's provider; a standalone host decides against its own.
		protected override IServiceProvider AvailabilityServices => _owner?.ApplicationServices ?? Services;

		public SharedUI.ApplicationScreenDefinition[] Definitions => GetDefinitions();

		public IApplicationBlock[] RegistrationBlocks => TrackedBlocks;

		public SharedUI.ApplicationScreenDefinition GetBlockDefault(IApplicationBlock block) => GetDefaultScreen(block);

		public IApplicationBlock GetDefinitionOwner(SharedUI.ApplicationScreenDefinition definition) => GetDefinitionBlock(definition);

		public void InitializeState() => MarkInitialized();

		public bool CheckAvailability(IApplicationBlock block) => CheckBlockAvailability(block);

		public ActionScope DeferChanges() => DeferNotifications();

		public void RegisterDefinitions(SharedUI.ApplicationScreenDefinition[] definitions) => RegisterTrackedDefinitions(definitions);

		public void RegisterBlock(IApplicationBlock block) {
			if (RegistrationBlocks.Contains(block, ReferenceEqualityComparer.Instance))
				return;
			AddAvailableBlock(block);
			RegisterTrackedBlock(block);
			OnChanged();
		}

		public void UnregisterBlock(IApplicationBlock block) {
			UnregisterTrackedBlock(block);
			OnChanged();
		}

		public void ReorderBlocks(IEnumerable<IApplicationBlock> blocks) => ReorderTrackedBlocks(blocks);

		public void SelectBlock(IApplicationBlock block) => SetTrackedBlockSelection(block);

		public void Retain(ApplicationScreen screen, SharedUI.ApplicationScreenDefinition definition)
			=> TrackScreen(screen, screen.Block, definition, screen.ActivationMode, screen.ScreenKind);

		public void Remove(ApplicationScreen screen) {
			RemoveTrackedScreen(screen);
			OnChanged();
		}

		public void SelectScreen(ApplicationScreen screen) {
			var changed = !ReferenceEquals(ActiveScreen, screen);
			SetTrackedSelection(screen);
			if (changed)
				OnChanged();
		}

		public void SetOpen(ApplicationScreen screen, bool isOpen) {
			SetTrackedOpen(screen, isOpen);
			OnChanged();
		}

		public void SetMode(ScreenMode mode) {
			SetTrackedScreenMode(mode);
			OnChanged();
		}

		public void Move(ApplicationScreen screen, int index) {
			if (Array.FindIndex(OpenScreens, candidate => ReferenceEquals(candidate, screen)) == index)
				return;
			MoveTrackedScreen(screen, index);
			OnChanged();
		}

		public override Task InitializeAsync(CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			if (IsInitialized)
				return Task.CompletedTask;
			_owner.InitializeScreens(RegistrationBlocks);
			return Task.CompletedTask;
		}

		public override Task SelectBlockAsync(IApplicationBlock block, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			_owner.SelectBlock(block);
			return Task.CompletedTask;
		}

		public override async Task<ApplicationScreen> ActivateBlockAsync(IApplicationBlock block, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			EnsureRegistered(block);
			var definition = GetDefaultScreen(block);
			if (definition != null)
				return await OpenScreenAsync(block, definition, cancellationToken);
			if (await ClearSelectionAsync(cancellationToken))
				SetTrackedBlockSelection(block);
			return null;
		}

		public override Task<ApplicationScreen> ActivateScreenAsync(IApplicationBlock block, Type screenType, string title = null,
			CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			EnsureRegistered(block);
			var definition = ApplicationHelper.ResolveScreenRegistration(block.ScreenDefinitions, ApplicationScreenRegistration.ForType(screenType));
			RegisterDefinitions(GetDefinitions());
			return Task.FromResult(_owner.ActivateScreenCore(block, definition.ScreenType, title ?? definition.Title, definition, false));
		}

		public override Task<ApplicationScreen> ActivateScreenAsync(IApplicationBlock block, IScreenMenuItem item, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			EnsureRegistered(block);
			Guard.ArgumentNotNull(item, nameof(item));
			Guard.Argument(block.ScreenDefinitions.Contains(item.ScreenDefinition, ReferenceEqualityComparer.Instance), nameof(item), "The menu item does not refer to a registered screen.");
			return OpenScreenAsync(block, item.ScreenDefinition, cancellationToken);
		}

		public override Task<ApplicationScreen> OpenScreenAsync(IApplicationBlock block, SharedUI.ApplicationScreenDefinition definition, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			Guard.ArgumentNotNull(definition, nameof(definition));
			EnsureRegistered(block);
			Guard.Argument(block.ScreenDefinitions.Contains(definition, ReferenceEqualityComparer.Instance), nameof(definition), "The screen definition is not owned by this block.");
			ApplicationHelper.ValidateScreenType(definition.ScreenType, typeof(ApplicationScreen));
			RegisterDefinitions(GetDefinitions());
			return Task.FromResult(_owner.ActivateScreenCore(block, definition.ScreenType, definition.Title,
				definition, false, cancellationToken: cancellationToken));
		}

		public override Task RegisterBlockAsync(IApplicationBlock block, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			Guard.ArgumentNotNull(block, nameof(block));
			Guard.Argument(CheckBlockAvailability(block), nameof(block), "The block is not available.");
			if (_owner.FindForm() is BlockMainForm form) {
				if (!form.IsBlockRegistered(block))
					form.RegisterBlock(block);
			} else {
				if (IsInitialized)
					_owner.InitializeScreens(RegistrationBlocks.Append(block));
				else
					_owner.RegisterScreenTypes(block);
			}
			return Task.CompletedTask;
		}

		public override Task<bool> UnregisterBlockAsync(IApplicationBlock block, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			EnsureRegistered(block);
			if (_owner.FindForm() is BlockMainForm form) {
				form.UnregisterBlock(block);
				return Task.FromResult(!form.IsBlockRegistered(block));
			}
			return Task.FromResult(_owner.UnregisterScreenTypes(block));
		}

		public override async Task<bool> ClearSelectionAsync(CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			var previous = _owner.ActiveScreen;
			if (!CanHide(previous))
				return false;
			// A screen the cleared selection destroys answers its close question first.
			if (_owner.ClosesWhenLeft(previous) && (!await _owner.ConfirmCloseAsync(new[] { previous }, cancellationToken) || !ReferenceEquals(previous, _owner.ActiveScreen)))
				return false;
			using var update = _owner.EnterUpdateScope();
			_owner.ChangeActiveScreen(null);
			if (previous != null && (_owner.ScreenMode == ScreenMode.SingleView || previous.ScreenKind == ScreenKind.Empty)) {
				_owner.RemovePresentation(previous, _owner.GetBinding(previous));
				if (previous.ActivationMode == ScreenActivationMode.MultiInstance)
					_owner.DestroyScreen(previous);
			}
			if (OpenScreens.Length == 0)
				_owner.SelectRemainingScreen();
			return true;
		}

		public override Task<bool> TrySetScreenModeAsync(ScreenMode mode, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			return Task.FromResult(_owner.TrySetScreenMode(mode));
		}

		public override Task MoveScreenAsync(ApplicationScreen screen, int index, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			Guard.Argument(OpenScreens.Contains(screen, ReferenceEqualityComparer.Instance), nameof(screen), "The screen has no open tab.");
			Guard.ArgumentInRange(index, 0, OpenScreens.Length - 1, nameof(index));
			using var update = _owner.EnterUpdateScope();
			var binding = _owner.GetBinding(screen);
			if (binding.Tab != null) {
				var targetTab = OpenScreens.Take(index).Count(candidate => _owner.GetBinding(candidate).Tab != null);
				_owner._tabs.MoveTab(binding.Tab, Math.Min(targetTab, _owner._tabs.TabCount - 1));
			}
			Move(screen, index);
			return Task.CompletedTask;
		}

		public override Task<bool> ShowScreenAsync(ApplicationScreen screen, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			// The native owner validates both new supplied instances and retained screens before presentation.
			return Task.FromResult(_owner.ShowScreen(screen));
		}

		public override Task<bool> ShowScreenUndockedAsync(ApplicationScreen screen, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			return Task.FromResult(_owner.ShowScreenUndocked(screen));
		}

		public override Task<bool> CloseScreenAsync(ApplicationScreen screen, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			return RunTransitionAsync(token => _owner.CloseAcceptedScreensAsync(new[] { screen }, token), cancellationToken);
		}

		public override Task<bool> CloseActiveScreenAsync(CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			return RunTransitionAsync(token => ActiveScreen == null ? Task.FromResult(true) : _owner.CloseAcceptedScreensAsync(new[] { ActiveScreen }, token), cancellationToken);
		}

		public override Task<bool> CanCloseActiveScreenAsync(CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			return ActiveScreen == null ? Task.FromResult(true) : CanCloseScreenAsync(ActiveScreen, cancellationToken);
		}

		public override Task<bool> CloseScreensAsync(IEnumerable<ApplicationScreen> screens, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			return RunTransitionAsync(token => _owner.CloseAcceptedScreensAsync(screens, token), cancellationToken);
		}

		public override Task<bool> CanCloseScreenAsync(ApplicationScreen screen, CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			Guard.Argument(_owner.ContainsScreen(screen), nameof(screen), "The screen does not belong to this host.");
			// The hide guard decides first, and then the screen's close question.
			return screen.ActivationMode != ScreenActivationMode.PermanentSingleton && _owner.CanCloseScreens(new[] { screen })
				? _owner.ConfirmCloseAsync(new[] { screen }, cancellationToken)
				: Task.FromResult(false);
		}

		public override Task<bool> CanNavigateAsync(CancellationToken cancellationToken = default) {
			cancellationToken.ThrowIfCancellationRequested();
			EnsureUsable();
			// An exiting application closes every screen, so each answers its close question once every hide guard allowed the exit.
			var screens = _owner.Screens;
			return _owner.CanCloseScreens(screens) ? _owner.ConfirmCloseAsync(screens, cancellationToken) : Task.FromResult(false);
		}

		protected override void OnScreenRemoved(ApplicationScreen screen) {
			// Presentation removal and control disposal belong to the owning native host.
		}

		private void EnsureRegistered(IApplicationBlock block) {
			Guard.ArgumentNotNull(block, nameof(block));
			Guard.Argument(RegistrationBlocks.Contains(block, ReferenceEqualityComparer.Instance), nameof(block), "The block is not registered.");
		}
	}

	private sealed class NativeServices : IServiceProvider {
		private readonly ApplicationScreenHost _owner;

		public NativeServices(ApplicationScreenHost owner) => _owner = owner;

		public object GetService(Type serviceType) => serviceType == typeof(SharedUI.IApplicationScreenHost) || serviceType == typeof(IApplicationScreenHost)
			? _owner : serviceType == typeof(IUserInterfaceServices) ? _owner.FindForm() as IUserInterfaceServices : null;
	}
}

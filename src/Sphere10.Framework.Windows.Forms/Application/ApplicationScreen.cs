// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using Sphere10.Framework.Windows.Forms.Components.BlockFramework;
using SharedUI = global::Sphere10.Framework.Application.UI;

namespace Sphere10.Framework.Windows.Forms;

// This part holds the screen's identity, presentation lifecycle and settings. ApplicationScreen.Commands.cs holds its merged menus and
// toolbar, ApplicationScreen.Activity.cs its running commands, background work and status line, and ApplicationScreen.Closing.cs the
// question it answers before its host closes it.

/// <summary>
/// Application UIs can be presented as a screen. It is a proxy ApplicationServiceProvider
/// routing to parent provider.
///
/// NOTE: The ApplicationServiceProvider property, which defines the underlying provider all
/// such  calls are routed to, is guaranteed to be set post-construction.
/// </summary>
public partial class ApplicationScreen : ApplicationControl, IApplicationScreen {
	public event EventHandler ScreenLoaded;

	public event EventHandler ScreenDisplayed;

	public event EventHandler ScreenDisplayedFirstTime;

	public event EventHandler<HideScreenEventArgs> ScreenHidden;

	public event EventHandler ScreenDestroyed;

	private int _showCount;

	private bool _destroyed;

	private ScreenActivationMode _activationMode = ScreenActivationMode.MultiInstance;

	/// <summary>Creates a native screen with an optional owning application block.</summary>
	public ApplicationScreen()
		: this(null) {
	}

	/// <summary>Creates a native screen with an optional owning application block.</summary>
	public ApplicationScreen(IApplicationBlock applicationBlock) {
		// Identity and help.
		Block = applicationBlock;
		Url = FileName = null;
		Type = HelpType.None;
		_showCount = 0;

		// The activity presents itself on the screen's thread.
		Activity = new ApplicationScreenActivity(this);
		Activity.Changed += ActivityChanged;
	}

	[Browsable(true), Category("Layout"), Description("How this screen will be displayed to the user")]
	public ScreenDisplayMode DisplayMode { get; set; }

	/// <summary>Defaults to MultiInstance unless the constructor or this registration declares another policy.</summary>
	[Browsable(true), Category("Behavior"), DefaultValue(ScreenActivationMode.MultiInstance), Description("The instance policy declared by this screen type")]
	public ScreenActivationMode ActivationMode {
		get => _activationMode;
		protected set {
			ApplicationHelper.ValidateActivationMode(value);
			Guard.Ensure(Host == null, "A screen's activation mode cannot change while it belongs to a host");
			_activationMode = value;
		}
	}

	[Browsable(true), Category("Appearance"), Description("The title displayed in the screen tab and detached window")]
	public string Title {
		get => Text;
		set => Text = value;
	}

	/// <summary>A borrowed image supplied before hosting, with registered menu activator images used as the fallback.</summary>
	[Browsable(true), Category("Appearance"), DefaultValue(null), Description("The borrowed image used for this screen's tab. Set before the screen is first hosted.")]
	public Image ScreenImage { get; set; }

	/// <summary>Whether the registered screen can be reopened without session-specific launch state.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual bool CanRestoreAtStartup => true;

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IApplicationScreenHost Host { get; set; }

	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IApplicationBlock Block { get; set; }

	[Browsable(false)]
	public IApplicationBlock ApplicationBlock {
		get => Block;
		set => Block = value;
	}

	/// <summary>The registered presentation role. Empty screens occupy the workspace without a tab.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public ScreenKind ScreenKind { get; internal set; }

	public HelpType Type { get; }

	public string FileName { get; }

	public string Url { get; }

	public int? PageNumber { get; }

	public int? HelpTopicID { get; }

	public int? HelpTopicAlias { get; }

	/// <summary>Override with the ordinary settings type to declare this screen's preferences without constructing its control.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual SettingsObject ScreenSettings => DeclaredSettings;

	/// <summary>The owning host, for operations on this screen instance.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	protected SharedUI.IApplicationScreenHost ApplicationScreenHost => Host;

	/// <summary>Captures accepted native preferences before close or application shutdown; disposal never saves.</summary>
	public virtual async Task SaveSettingsAsync(CancellationToken cancellationToken = default) {
		CopyUIToModel();
		if (SettingsBinding != null)
			await SettingsBinding.SaveAsync(cancellationToken);
	}

	/// <summary>Applies the selected culture to this screen and its child application controls.</summary>
	public override void SetLocalizedText(CultureInfo culture = null) {
		base.SetLocalizedText(culture);
		SetLocalizedTextInApplicationControls(this.Controls);
	}

	// Runs the existing hide guard without changing screen ownership.
	bool IApplicationScreen.CanDeactivate() {
		var cancel = false;
		NotifyHideScreen(ref cancel);
		return !cancel;
	}

	// Runs this screen's existing display notification.
	void IApplicationScreen.OnActivated() => NotifyShow();

	// Runs this screen's existing hide notification.
	void IApplicationScreen.OnDeactivated() {
		// The native hide notification already runs as part of its cancelable guard.
	}

	// The reusable header menu resolves its screen and existing grid binding on demand.
	internal bool CanConfigureGrid(VisualGrid grid) => SettingsBinding?.CanConfigureGrid(grid) == true;

	// Explicit grid configuration saves use the screen's existing settings provider and notification path.
	internal Task SaveGridConfigurationAsync(VisualGrid grid, CancellationToken cancellationToken = default) {
		Guard.Ensure(SettingsBinding != null, "Declare settings before saving a grid configuration.");
		return SettingsBinding.SaveGridConfigurationAsync(grid, cancellationToken);
	}

	// The grid's Columns command edits and saves the same section Options shows for this screen.
	internal Task<bool> EditGridColumnsAsync(VisualGrid grid, CancellationToken cancellationToken = default) {
		Guard.Ensure(SettingsBinding != null, "Declare settings before editing a grid's columns.");
		return SettingsBinding.EditGridColumnsAsync(grid, cancellationToken);
	}

	// Reset only this grid's live presentation; saving the reset is a separate user action.
	internal Task RestoreGridDefaultsAsync(VisualGrid grid, CancellationToken cancellationToken = default) {
		Guard.Ensure(SettingsBinding != null, "Declare settings before restoring a grid configuration.");
		return SettingsBinding.RestoreGridDefaultsAsync(grid, cancellationToken);
	}

	// Sets registration policy before the screen becomes hosted.
	internal void ConfigureActivationMode(ScreenActivationMode Mode) => ActivationMode = Mode;

	// Notifies display listeners and the existing screen presentation hook.
	internal void NotifyShow() {
		OnShow();
		ScreenDisplayed?.Invoke(this, EventArgs.Empty);
	}

	// Notifies first-display listeners and the corresponding presentation hook.
	internal void NotifyShowScreenFirstTime() {
		OnShowFirstTime();
		ScreenDisplayedFirstTime?.Invoke(this, EventArgs.Empty);
	}

	// Runs the hide guard and notifies listeners when the screen may be hidden.
	internal void NotifyHideScreen(ref bool cancel) {
		// A screen whose close question is open stays where it is until the question is answered.
		if (_answeringClose) {
			cancel = true;
			return;
		}
		OnHide(ref cancel);
		if (!cancel) {
			var cancelArgs = new HideScreenEventArgs();
			ScreenHidden?.Invoke(this, cancelArgs);
			cancel = cancelArgs.Cancel;
		}
	}

	// Runs destruction once and releases settings subscriptions before callbacks; the screen's work then shows no more.
	internal void NotifyScreenDestroyed() {
		if (_destroyed)
			return;
		_destroyed = true;
		OnDestroyScreen();
		ScreenDestroyed?.Invoke(this, EventArgs.Empty);
		Activity.Dispose();
	}

	/// <summary>Reads the actual settings instance owned by this screen's block.</summary>
	protected TSettings GetBlockSettings<TSettings>()
		where TSettings : SettingsObject {
		Guard.Ensure(Block?.BlockSettings != null, "Declare block settings before reading them.");
		return Guard.ArgumentCast<TSettings>(Block.BlockSettings, nameof(TSettings));
	}

	/// <summary>Reads the actual settings instance owned by this screen's contributing plugin.</summary>
	protected TSettings GetPluginSettings<TSettings>()
		where TSettings : SettingsObject {
		Guard.Ensure(Block?.Source?.PluginSettings != null, "Declare plugin settings before reading them.");
		return Guard.ArgumentCast<TSettings>(Block.Source.PluginSettings, nameof(TSettings));
	}

	/// <summary>Binds a grid to one public property on the ordinary settings object.</summary>
	protected Task BindGridPreferencesAsync(VisualGrid grid, string propertyName, CancellationToken cancellationToken = default) {
		Guard.Ensure(SettingsBinding != null, "Declare settings before binding a screen-owned grid.");
		return SettingsBinding.BindGridAsync(grid, propertyName, null, cancellationToken);
	}

	/// <summary>Binds one named grid in a settings dictionary without repeated accessor delegates.</summary>
	protected Task BindGridPreferencesAsync(VisualGrid grid, string propertyName, string role, CancellationToken cancellationToken = default) {
		Guard.Ensure(SettingsBinding != null, "Declare settings before binding a screen-owned grid.");
		return SettingsBinding.BindGridAsync(grid, propertyName, role, cancellationToken);
	}

	/// <summary>Binds remembered output to one public property on the ordinary settings object.</summary>
	protected Task BindLogOutputPreferencesAsync(LogOutputSelectorControl selector, string propertyName, CancellationToken cancellationToken = default) {
		Guard.Ensure(SettingsBinding != null, "Declare settings before binding screen-owned logging.");
		return SettingsBinding.BindLogOutputAsync(selector, propertyName, cancellationToken);
	}

	/// <summary>Binds one declared grid section and imports its legacy record once without writing during display.</summary>
	protected Task BindGridPreferencesAsync<TSettings>(VisualGrid grid, string sectionPath, Func<TSettings, VisualGridSettings> get,
		Action<TSettings, VisualGridSettings> set, CancellationToken cancellationToken = default)
		where TSettings : SettingsObject {
		Guard.Ensure(SettingsBinding != null, "Declare typed settings before binding a screen-owned grid.");
		return SettingsBinding.BindGridAsync(grid, sectionPath, get, set, cancellationToken);
	}

	/// <summary>Binds remembered logger values to the actual screen settings without starting output during restoration.</summary>
	protected Task BindLogOutputPreferencesAsync<TSettings>(LogOutputSelectorControl selector, string sectionPath,
		Func<TSettings, LogOutputSelectorPreferences> get, Action<TSettings, LogOutputSelectorPreferences> set, CancellationToken cancellationToken = default)
		where TSettings : SettingsObject {
		Guard.Ensure(SettingsBinding != null, "Declare typed settings before binding screen-owned logging preferences.");
		return SettingsBinding.BindLogOutputAsync(selector, sectionPath, get, set, cancellationToken);
	}

	/// <summary>Marks deliberate edits to the actual typed settings for accepted close or an explicit awaited save.</summary>
	protected void MarkSettingsChanged() {
		Guard.Ensure(SettingsBinding != null, "Declare typed settings before changing preferences.");
		SettingsBinding.MarkChanged();
	}

	/// <summary>Allows a screen to initialize presentation when first displayed.</summary>
	protected virtual void OnShowFirstTime() {
	}

	/// <summary>Runs the existing control initialization before notifying screen listeners.</summary>
	protected override void OnLoad(EventArgs Args) {
		base.OnLoad(Args);
		ScreenLoaded?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>Releases settings subscriptions and screen-owned native command resources.</summary>
	protected override void Dispose(bool Disposing) {
		if (Disposing && !_destroyed) {
			// The commands return to the screen before it is destroyed and they are released.
			ReleaseSettings();
			UnmergeCommands();
			NotifyScreenDestroyed();
			ReleaseCommands();
		}
		base.Dispose(Disposing);
	}

	/// <summary>Allows a screen to update its presentation when displayed.</summary>
	protected virtual void OnShow() {
		if (_showCount++ == 0)
			NotifyShowScreenFirstTime();
	}

	/// <summary>Allows a screen to veto deactivation through its existing native hook. The base keeps the screen open while a command
	/// that must finish runs (<see cref="ExecuteUiActionAsync"/> with <c>blocksClosing</c>), so an override calls it. The host waits for
	/// no answer here; a screen that must ask the user before it closes overrides <see cref="ConfirmCloseAsync"/>.</summary>
	protected virtual void OnHide(ref bool cancelHide) {
		if (Activity.BlocksClosing)
			cancelHide = true;
	}

	/// <summary>Allows a screen to release resources before its native destruction notification.</summary>
	protected virtual void OnDestroyScreen() {
	}

	// Recurses through child application controls to apply the selected culture.
	private void SetLocalizedTextInApplicationControls(ControlCollection controls) {
		if (controls != null) {
			foreach (Control control in controls) {
				if (control is ApplicationControl) {
					((ApplicationControl)control).SetLocalizedText();
				}
				SetLocalizedTextInApplicationControls(
					control.Controls
				);
			}
		}
	}
}

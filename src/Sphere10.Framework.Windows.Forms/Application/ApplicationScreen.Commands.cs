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
using System.Linq;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

// Screen commands: the screen's own designer menu strip and toolbar, which the window merges while the screen is active, the menus that
// mirror the toolbar's commands (UseCommandMenus), and the portable menu and toolbar descriptors projected from those native items.
// Membership is fixed once the host first reads Menus or ToolBarItems; captions, images and states stay live on the native items.
public partial class ApplicationScreen {
	internal event EventHandlerEx NativeCommandsChanged;

	private readonly List<ToolStripItem> _menuStripItems = new();

	private ToolStripStableHeightBehavior _screenToolBarHeight;

	private IApplicationMenu[] _menus;

	private IApplicationMenuItem[] _toolBarItems;

	private MenuStrip _registeredMenuStrip;

	private ToolStripVisualInheritanceFixer _menuMerger;

	private ToolStripVisualInheritanceFixer _toolBarMerger;

	private ScreenCommandMenus _commandMenus;

	[Browsable(true), Category("Appearance")]
	public string ApplicationMenuStripText { get; set; }

	[Browsable(true), Category("Appearance")]
	public bool ShowInApplicationMenuStrip { get; set; }

	/// <summary>The actual menu items supplied by this screen.</summary>
	[Browsable(false)]
	public ToolStripItem[] MenuItems
		=> ScreenMenuStrip == null ? _menuStripItems.ToArray() : Menus.OfType<NativeToolStripMenu>().Select(menu => (ToolStripItem)menu.Item).ToArray();

	/// <summary>The screen-owned designer menu strip merged while this screen is active.</summary>
	/// <remarks>Assign during configuration. Its original callbacks, state and images remain on the native items.</remarks>
	[Browsable(true), Category("Behavior"), Description("The screen-owned MenuStrip whose actual items are merged while this screen is active.")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public MenuStrip ScreenMenuStrip {
		get => field;
		set {
			if (ReferenceEquals(field, value))
				return;
			EnsureCommandsNotActivated();
			field = value;
			NativeCommandsChanged?.Invoke();
		}
	}

	/// <summary>The screen-owned designer toolbar merged while this screen is active.</summary>
	/// <remarks>Assign during configuration. The merge control restores the same native items on deactivation.</remarks>
	[Browsable(true), Category("Behavior"), Description("The screen-owned ToolStrip whose actual items are merged while this screen is active.")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public ToolStrip ScreenToolBar {
		get => field;
		set {
			if (ReferenceEquals(field, value))
				return;
			EnsureCommandsNotActivated();
			_screenToolBarHeight?.Dispose();
			field = value;
			_screenToolBarHeight = value == null ? null : new ToolStripStableHeightBehavior(value);
			NativeCommandsChanged?.Invoke();
		}
	}

	/// <summary>Activates and caches this screen's fixed command membership.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual IApplicationMenu[] Menus => Tools.Array.Clone(_menus ??= GetMenus());

	/// <summary>Activates and caches the screen's toolbar commands; native item state remains live.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual IApplicationMenuItem[] ToolBarItems => Tools.Array.Clone(_toolBarItems ??= GetToolBarItems());

	/// <summary>The screen toolbar's own native items, wherever they are: in <see cref="ScreenToolBar"/>, or in the window's toolbar while the
	/// screen is active and its commands are merged there. Reading it does not activate the screen's commands.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	protected ToolStripItem[] ScreenToolBarItems => _toolBarItems != null
		? _toolBarItems.OfType<NativeToolStripCommand>().Select(command => command.Item).ToArray()
		: ScreenToolBar?.Items.Cast<ToolStripItem>().ToArray() ?? Array.Empty<ToolStripItem>();

	/// <summary>The top-level menu for the toolbar commands that a screen using <see cref="UseCommandMenus"/> has not placed under another
	/// menu. It defaults to the screen's title, whose ampersands are doubled so that the menu shows them instead of reading an access key.
	/// A screen that overrides it writes an access key with a single ampersand, as in any menu text.</summary>
	protected virtual string CommandMenuText => Title?.Replace("&", "&&");

	// The legacy registration API owns its source strip just as a designer-authored screen does.
	internal MenuStrip CommandMenuStrip {
		get {
			_ = Menus;
			return ScreenMenuStrip ?? _registeredMenuStrip;
		}
	}

	// Merge bookkeeping belongs to the reusable merge control, while this screen owns the native sources.
	internal void MergeCommandsInto(MenuStrip menuStrip, ToolStrip toolBar) {
		_ = Menus;
		_ = ToolBarItems;
		var sourceMenu = CommandMenuStrip;
		if (sourceMenu != null && menuStrip != null && !ReferenceEquals(sourceMenu, menuStrip)) {
			_menuMerger ??= new ToolStripVisualInheritanceFixer { ToolStrip = sourceMenu };
			_menuMerger.MergeInto(menuStrip, matchMenuText: true);
		}
		if (ScreenToolBar != null && toolBar != null && !ReferenceEquals(ScreenToolBar, toolBar)) {
			_toolBarMerger ??= new ToolStripVisualInheritanceFixer { ToolStrip = ScreenToolBar };
			_toolBarMerger.MergeInto(toolBar);
		}
	}

	// Return the source items before another window or the screen's disposal uses them.
	internal void UnmergeCommands() {
		_toolBarMerger?.Unmerge();
		_menuMerger?.Unmerge();
	}

	// Activate definitions before a detached window borrows originals; later provider reads cannot reparent its visible commands.
	internal bool ActivateDetachedCommands() {
		var header = _registeredMenuStrip?.Items.OfType<ToolStripMenuItem>().FirstOrDefault();
		var restoreSource = header != null && _menuStripItems.Any(item => ReferenceEquals(item.Owner, header.DropDown));
		_ = Menus;
		_ = ToolBarItems;
		return restoreSource;
	}

	// Return still-borrowed registrations to their previous grouped source, leaving standalone items unparented as before.
	internal void RestoreRegisteredMenuItems(MenuStrip detachedMenu, bool restoreSource) {
		var header = restoreSource ? _registeredMenuStrip?.Items.OfType<ToolStripMenuItem>().FirstOrDefault() : null;
		foreach (var item in _menuStripItems.Where(item => ReferenceEquals(item.Owner, detachedMenu))) {
			detachedMenu.Items.Remove(item);
			header?.DropDownItems.Add(item);
		}
	}

	/// <summary>Creates this screen's menu definitions once, after its designer configuration is complete.</summary>
	/// <remarks>A screen using <see cref="UseCommandMenus"/> builds its mirrored menus here first, from the commands
	/// <see cref="GetMenuCommands"/> offers. A screen that overrides this places its own commands before calling the base.</remarks>
	protected virtual IApplicationMenu[] GetMenus() {
		// The mirrored menus are completed when the host first reads them, after the screen has configured its toolbar.
		if (_commandMenus is { IsBuilt: false } && !Tools.Runtime.IsDesignMode)
			_commandMenus.Build(CommandMenuText, GetMenuCommands());

		// A legacy registered item list gets a strip of its own under one header.
		var source = ScreenMenuStrip;
		if (source == null && _menuStripItems.Count > 0 && ShowInApplicationMenuStrip) {
			_registeredMenuStrip = new MenuStrip();
			var header = new ToolStripMenuItem(ApplicationMenuStripText);
			header.DropDownItems.AddRange(_menuStripItems.ToArray());
			_registeredMenuStrip.Items.Add(header);
			source = _registeredMenuStrip;
		}

		// Each top-level native menu is one portable menu.
		return source == null ? Array.Empty<IApplicationMenu>() : source.Items.OfType<ToolStripMenuItem>()
			.Select(item => (IApplicationMenu)new NativeToolStripMenu(item, _ => true)).ToArray();
	}

	/// <summary>Creates toolbar definitions from this screen's original native controls.</summary>
	protected virtual IApplicationMenuItem[] GetToolBarItems() {
		return ScreenToolBar == null ? Array.Empty<IApplicationMenuItem>() : ScreenToolBar.Items.Cast<ToolStripItem>()
			.Select(item => (IApplicationMenuItem)NativeToolStripCommand.Create(item)).ToArray();
	}

	/// <summary>Offers every command of <see cref="ScreenToolBar"/> from the application's menus too, merged while the screen is active and
	/// returned when it is not. File and View join the menus of those names, commands placed with <see cref="AssignCommandMenu(string,
	/// ToolStripItem[])"/> go to the menu they name, and the rest go to a menu named <see cref="CommandMenuText"/>. Every entry clicks the
	/// toolbar command it mirrors.</summary>
	/// <remarks>Call it while configuring the screen, in its constructor. It assigns <see cref="ScreenMenuStrip"/>.</remarks>
	protected void UseCommandMenus() {
		EnsureCommandsNotActivated();
		_commandMenus ??= new ScreenCommandMenus();
		ScreenMenuStrip = _commandMenus.Strip;
	}

	/// <summary>Places commands under a named top-level menu, in order; a null command is a separator. File and View join the menus of
	/// those names.</summary>
	protected void AssignCommandMenu(string menu, params ToolStripItem[] commands) => CommandMenus.Assign(menu, commands);

	/// <summary>Places one command under a named top-level menu with a caption of its own, for a command whose text shows a value.</summary>
	protected void AssignCommandMenu(string menu, ToolStripItem command, string text) => CommandMenus.Assign(menu, command, text);

	/// <summary>Places commands ahead of everything already under a named top-level menu, in order; a null command is a separator.</summary>
	protected void AssignLeadingCommandMenu(string menu, params (ToolStripItem Command, string Text)[] commands) => CommandMenus.AssignLeading(menu, commands);

	/// <summary>The toolbar commands a screen using <see cref="UseCommandMenus"/> offers from its menus: every item of
	/// <see cref="ScreenToolBar"/>. A screen overrides it to leave out items that the menus place themselves.</summary>
	protected virtual IEnumerable<ToolStripItem> GetMenuCommands() => ScreenToolBar?.Items.Cast<ToolStripItem>() ?? Enumerable.Empty<ToolStripItem>();

	/// <summary>Keeps commands off the toolbar's face. The screen's menus, its context menus and the toolbar overflow still offer them.</summary>
	protected static void OfferFromMenus(params ToolStripItem[] commands) {
		Guard.ArgumentNotNull(commands, nameof(commands));
		foreach (var command in commands)
			command.Overflow = ToolStripItemOverflow.Always;
	}

	/// <summary>Returns commands to the toolbar's face as primary actions of the screen.</summary>
	protected static void OfferOnToolBar(params ToolStripItem[] commands) {
		Guard.ArgumentNotNull(commands, nameof(commands));
		foreach (var command in commands)
			command.Overflow = ToolStripItemOverflow.AsNeeded;
	}

	/// <summary>Adds a legacy native menu item before command membership activates.</summary>
	protected void RegisterMenuItem(ToolStripItem item) {
		EnsureCommandsNotActivated();
		_menuStripItems.Add(item);
	}

	// The mirrored menus of a screen that called UseCommandMenus.
	private ScreenCommandMenus CommandMenus {
		get {
			Guard.Ensure(_commandMenus != null, "Call UseCommandMenus while configuring the screen before assigning commands to menus.");
			return _commandMenus;
		}
	}

	// Command membership is configured before activation; native appearance and checked/enabled state remain mutable.
	private void EnsureCommandsNotActivated() => Guard.Ensure(_menus == null && _toolBarItems == null, "Command membership is read-only after activation.");

	// Releases the cached descriptors, the merge controls and the screen-owned native commands, after they were returned to this screen.
	private void ReleaseCommands() {
		// The merge controls go first.
		_menuMerger?.Dispose();
		_toolBarMerger?.Dispose();

		// Cached descriptor factories own their definitions; native projections retain their no-op disposal contract.
		var menus = (_menus ?? Array.Empty<IApplicationMenu>())
			.Distinct<IApplicationMenu>(ReferenceEqualityComparer.Instance).ToArray();
		var menuItems = new HashSet<IApplicationMenuItem>(menus.SelectMany(menu => menu.Items), ReferenceEqualityComparer.Instance);
		foreach (var menu in menus)
			menu.Dispose();
		foreach (var item in _toolBarItems ?? Array.Empty<IApplicationMenuItem>())
			if (menuItems.Add(item))
				item.Dispose();

		// The native strips and the legacy items the screen owns.
		_registeredMenuStrip?.Dispose();
		foreach (var Item in _menuStripItems)
			if (!Item.IsDisposed)
				Item.Dispose();
		ScreenMenuStrip?.Dispose();
		ScreenToolBar?.Dispose();
		_screenToolBarHeight?.Dispose();
	}
}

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
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>The menus that mirror one screen's toolbar commands. The application merges them into its menu strip while the screen is
/// active and returns them when it is not, as it does the screen's toolbar. <see cref="ApplicationScreen.UseCommandMenus"/> gives a
/// screen one.</summary>
/// <remarks>File joins the application's File menu. View and the other menus follow it. A command a screen has not placed goes to the
/// screen's own menu. Every entry clicks the toolbar command it mirrors, so commands keep one handler and one state.</remarks>
public sealed class ScreenCommandMenus {
	/// <summary>The menu that joins the application's File menu.</summary>
	public const string File = "File";

	/// <summary>The menu that follows File, for the commands that change what the screen shows.</summary>
	public const string View = "View";

	private readonly List<(string Menu, ToolStripItem Command, string Text)> _assigned = new();

	/// <summary>The screen-owned strip to assign as the screen's menu strip during its configuration.</summary>
	public MenuStrip Strip { get; } = new() { Name = "ScreenCommandMenus", Visible = false };

	/// <summary>Whether the menus have been created; assignments are fixed from then on.</summary>
	public bool IsBuilt => Strip.Items.Count > 0;

	/// <summary>Places commands under a named menu, in order. A null command is a separator.</summary>
	public void Assign(string menu, params ToolStripItem[] commands) {
		Guard.ArgumentNotNull(commands, nameof(commands));
		foreach (var command in commands)
			Assign(menu, command, (string)null);
	}

	/// <summary>Places one command under a named menu with a caption of its own, for a command whose text shows a value instead of naming
	/// itself.</summary>
	public void Assign(string menu, ToolStripItem command, string text) {
		Guard.ArgumentNotNullOrWhitespace(menu, nameof(menu));
		Guard.Ensure(!IsBuilt, "Assign commands to menus while configuring the screen.");
		_assigned.Add((menu, command, text));
	}

	/// <summary>Places commands ahead of everything already under a named menu, in order. A null command is a separator.</summary>
	public void AssignLeading(string menu, params (ToolStripItem Command, string Text)[] commands) {
		Guard.ArgumentNotNullOrWhitespace(menu, nameof(menu));
		Guard.ArgumentNotNull(commands, nameof(commands));
		Guard.Ensure(!IsBuilt, "Assign commands to menus while configuring the screen.");
		_assigned.InsertRange(0, commands.Select(entry => (menu, entry.Command, entry.Text)));
	}

	/// <summary>Creates the menus once: the assigned commands under their menus, then every remaining toolbar command under the screen's own
	/// menu.</summary>
	public void Build(string ownMenu, IEnumerable<ToolStripItem> toolBarCommands) {
		// The menus are fixed once built.
		Guard.ArgumentNotNull(toolBarCommands, nameof(toolBarCommands));
		if (IsBuilt)
			return;

		// File and View come first, and each other menu is created where a command first names it.
		var menus = new List<ToolStripCommandMenu> { new(File), new(View) };
		ToolStripCommandMenu Menu(string text) {
			var menu = menus.FirstOrDefault(candidate => string.Equals(candidate.Text, text, StringComparison.OrdinalIgnoreCase));
			if (menu == null)
				menus.Add(menu = new ToolStripCommandMenu(text));
			return menu;
		}
		foreach (var (menu, command, text) in _assigned) {
			if (command == null)
				Menu(menu).AddSeparator();
			else
				Menu(menu).AddCommand(command, text);
		}

		// The commands no menu names go to the screen's own menu.
		var placed = _assigned.Select(entry => entry.Command).Where(command => command != null).ToHashSet();
		var own = toolBarCommands.Where(command => !placed.Contains(command)).ToArray();
		if (!string.IsNullOrWhiteSpace(ownMenu) && own.Any(command => command is ToolStripButton or ToolStripDropDownItem))
			Menu(ownMenu).AddCommands(own);

		// File merges by its caption; the others take the positions after it, ahead of the application's own menus.
		var index = 1;
		foreach (var menu in menus) {
			if (menu.Commands.Length == 0) {
				menu.Dispose();
				continue;
			}
			menu.Name = menu.Text.Replace(" ", string.Empty) + "CommandMenu";
			if (!string.Equals(menu.Text, File, StringComparison.OrdinalIgnoreCase)) {
				menu.MergeAction = MergeAction.Insert;
				menu.MergeIndex = index++;
			}
			Strip.Items.Add(menu);
		}
	}
}

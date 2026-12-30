// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.AspNetCore.Blazor;

/// <summary>Immutable host branding and presentation defaults that can be resolved without constructing a circuit or its screen host.</summary>
public sealed record ApplicationOptions {
	public const string DefaultTitle = "Sphere10 application";

	public ApplicationOptions(string title = DefaultTitle, string faviconUrl = null, string faviconContentType = null, BlazorGridDensity gridDensity = BlazorGridDensity.Normal,
		bool toolBarText = false, bool tabIcons = true, bool autoSizeMenus = false, bool trimToolBarSeparators = false) {
		Guard.Argument(!string.IsNullOrWhiteSpace(title), nameof(title), "An application title is required.");
		Guard.Argument(faviconUrl == null || !string.IsNullOrWhiteSpace(faviconUrl), nameof(faviconUrl), "A favicon URL cannot be empty.");
		Guard.Argument(faviconContentType == null || !string.IsNullOrWhiteSpace(faviconContentType), nameof(faviconContentType), "A favicon content type cannot be empty.");
		Guard.Argument(System.Enum.IsDefined(gridDensity), nameof(gridDensity), "Select a supported grid density.");
		Title = title;
		FaviconUrl = faviconUrl;
		FaviconContentType = faviconContentType;
		GridDensity = gridDensity;
		ToolBarText = toolBarText;
		TabIcons = tabIcons;
		AutoSizeMenus = autoSizeMenus;
		TrimToolBarSeparators = trimToolBarSeparators;
	}

	public string Title { get; }

	public string FaviconUrl { get; }

	public string FaviconContentType { get; }

	/// <summary>The density of grids that do not set their own <c>Density</c>.</summary>
	public BlazorGridDensity GridDensity { get; }

	/// <summary>
	/// Shows every icon-bearing toolbar command's caption beside its icon, as a toolbar with text buttons does; otherwise a command
	/// shows its caption only when it sets <see cref="IApplicationMenuItem.ShowToolBarText"/>.
	/// </summary>
	public bool ToolBarText { get; }

	/// <summary>Whether each circuit's screen host starts with icons on its screens' tabs (<see cref="Sphere10.Framework.Application.UI.IApplicationScreenHost.ShowTabIcons"/>).</summary>
	public bool TabIcons { get; }

	/// <summary>
	/// Makes an open menu of the command bar as wide as its longest entry, between its fixed width of 13rem and its limit of 24rem, and
	/// keeps it inside the window. Otherwise a menu keeps the fixed width and wraps a longer entry.
	/// </summary>
	public bool AutoSizeMenus { get; }

	/// <summary>
	/// Leaves out a toolbar separator that would start or end a row once the toolbar's commands wrap. Otherwise every separator is
	/// drawn wherever it lands.
	/// </summary>
	public bool TrimToolBarSeparators { get; }
}

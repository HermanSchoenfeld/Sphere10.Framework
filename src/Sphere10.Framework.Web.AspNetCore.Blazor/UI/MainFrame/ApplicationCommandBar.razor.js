// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

// One behavior instance applies a command bar's layout options for the lifetime of the rendered bar. The bar's root element names the
// options that are on:
//   data-auto-size-menus  An open menu, which the stylesheet makes as wide as its longest entry, is moved back inside the window.
//   data-trim-separators  A toolbar separator that starts or ends a row of wrapped commands is not drawn.
// The behavior follows the bar's own changes (a menu opening, commands appearing), its size and the window's, so the component
// attaches it once and never calls it again.

// The room kept between a menu and the window's edge, in pixels.
const WindowMargin = 8;

export function Initialize(element) {
	let commands = null;
	let disposed = false;

	const On = option => element.dataset[option] === "true";

	// Moves an open menu sideways by what it passes the window's edge. A menu the stylesheet docks to the window is left alone.
	const FitMenus = () => {
		const fits = On("autoSizeMenus");
		for (const menu of element.querySelectorAll(".sphere10-command-menu")) {
			menu.style.removeProperty("left");
			if (!fits || !menu.offsetParent || getComputedStyle(menu).position !== "absolute")
				continue;
			const rect = menu.getBoundingClientRect();
			const left = Math.max(WindowMargin, Math.min(rect.left, document.documentElement.clientWidth - WindowMargin - rect.width));
			if (Math.abs(left - rect.left) < 1)
				continue;
			const parent = menu.offsetParent;
			menu.style.left = `${left - parent.getBoundingClientRect().left - parent.clientLeft}px`;
		}
	};

	// Removes the marks of an earlier pass. They never change where the commands wrap, so the measurements that follow are the same
	// with and without them.
	const ClearMarks = items => {
		for (const item of items) {
			item.removeAttribute("data-tool-trimmed");
			item.removeAttribute("data-tool-shifted");
			item.style.removeProperty("--sphere10-tool-row-shift");
		}
	};

	// Groups the commands and separators into the rows they wrapped to. A row's items share its center line, so an item that begins
	// at or below the lowest edge seen so far begins the next row.
	const Rows = items => {
		const rows = [];
		let bottom = 0;
		for (const item of items) {
			const rect = item.getBoundingClientRect();
			if (!rect.width && !rect.height)
				continue;
			if (!rows.length || rect.top >= bottom - 1) {
				rows.push([]);
				bottom = rect.bottom;
			}
			bottom = Math.max(bottom, rect.bottom);
			rows[rows.length - 1].push({ item, rect });
		}
		return rows;
	};

	// Marks each separator that starts or ends a row. A separator that is not drawn keeps its room, so the commands of a row that
	// began with one are marked to move back to the row's start by that room.
	const TrimSeparators = () => {
		const items = commands ? Array.from(commands.children) : [];
		ClearMarks(items);
		if (!On("trimSeparators") || !items.length)
			return;
		const rightToLeft = getComputedStyle(commands).direction === "rtl";
		const IsSeparator = entry => entry.item.getAttribute("role") === "separator";
		// Where an item's room begins in its row, which is its edge less its margin on that side.
		const Start = entry => {
			const style = getComputedStyle(entry.item);
			return rightToLeft ? entry.rect.right + parseFloat(style.marginRight) : entry.rect.left - parseFloat(style.marginLeft);
		};
		for (const row of Rows(items)) {
			let first = 0;
			while (first < row.length && IsSeparator(row[first]))
				row[first++].item.setAttribute("data-tool-trimmed", "");
			let last = row.length - 1;
			while (last > first && IsSeparator(row[last]))
				row[last--].item.setAttribute("data-tool-trimmed", "");
			if (first === 0 || first > last)
				continue;
			const shift = Math.abs(Start(row[first]) - Start(row[0]));
			for (const entry of row.slice(first)) {
				entry.item.setAttribute("data-tool-shifted", "");
				entry.item.style.setProperty("--sphere10-tool-row-shift", `${-shift}px`);
			}
		}
	};

	const Arrange = () => {
		if (disposed)
			return;
		// The toolbar is rendered only while it has commands, so its element is looked up on each pass.
		const current = element.querySelector(".sphere10-tool-commands");
		if (current !== commands) {
			if (commands)
				sizes.unobserve(commands);
			if (current)
				sizes.observe(current);
			commands = current;
		}
		FitMenus();
		TrimSeparators();
	};

	// Both observers report before the browser paints, so a menu or a separator is never drawn in the wrong place first. The marks
	// are attributes and styles of the bar's children, which neither observer follows.
	const sizes = new ResizeObserver(Arrange);
	const changes = new MutationObserver(Arrange);
	const Dispose = () => {
		if (disposed)
			return;
		disposed = true;
		sizes.disconnect();
		changes.disconnect();
		window.removeEventListener("resize", Arrange);
		for (const menu of element.querySelectorAll(".sphere10-command-menu"))
			menu.style.removeProperty("left");
		if (commands)
			ClearMarks(Array.from(commands.children));
	};
	sizes.observe(element);
	changes.observe(element, { childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: ["data-auto-size-menus", "data-trim-separators"] });
	window.addEventListener("resize", Arrange);
	// Icon and text fonts that arrive late change the commands' widths, and with them the rows.
	document.fonts?.ready.then(Arrange);
	Arrange();
	return { Dispose };
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

// One behavior instance owns column geometry and observers for the lifetime of this rendered grid.
export function Initialize(element, receiver, initialWidths = {}) {
	const viewport = element.querySelector(".sphere10-grid-viewport");
	const table = element.querySelector("table");
	let autoPageSize = false;
	let lastPageSize = 0;
	let capacityCeiling = 9999;
	let viewportWidth = 0;
	let viewportHeight = 0;
	let pageIdentity = "";
	let layoutPending = true;
	let frame = 0;
	let disposed = false;
	let drag = null;
	let wheelTravel = 0;
	let revealPending = false;
	let resizedWidths = new WeakMap();
	const naturalWidths = new WeakMap();
	let storedWidths = SanitizeWidths(initialWidths);
	const Configuration = column => column.dataset.gridWidth + ":" + column.dataset.gridExpands + ":" + element.dataset.gridAutoSize;

	const SetStyle = (target, property, value) => {
		if (target.style[property] !== value)
			target.style[property] = value;
	};
	const MeasureNaturalWidths = columns => {
		if (element.dataset.gridAutoSize !== "true" || element.getAttribute("aria-busy") === "true" || element.querySelector(".sphere10-grid-edit-bar"))
			return;
		// An empty result measures its headers alone, so they never break mid-word; those widths are provisional and the first
		// nonempty result measures again.
		const empty = !table.tBodies[0]?.querySelector("tr[aria-selected]");
		const Measured = column => {
			const entry = naturalWidths.get(column);
			return entry?.configuration === Configuration(column) && (!entry.provisional || empty);
		};
		if (columns.every(Measured))
			return;

		// Measure a detached presentation copy once; never resize the live rows while evaluating their natural widths.
		const probe = table.cloneNode(true);
		probe.removeAttribute("id");
		for (const detail of probe.querySelectorAll(".sphere10-grid-detail-row")) detail.remove();
		for (const placeholder of probe.querySelectorAll(".sphere10-grid-empty")) placeholder.closest("tr")?.remove();
		for (const identified of probe.querySelectorAll("[id]")) identified.removeAttribute("id");
		Object.assign(probe.style, { position: "absolute", visibility: "hidden", pointerEvents: "none", width: "max-content", minWidth: "0", tableLayout: "auto" });
		for (const column of probe.querySelectorAll("col")) column.style.width = "auto";
		for (const cell of probe.querySelectorAll("th, td")) Object.assign(cell.style, { whiteSpace: "nowrap", overflowWrap: "normal" });
		viewport.append(probe);
		try {
			const scale = table.getBoundingClientRect().width / (parseFloat(getComputedStyle(table).width) || 1);
			const headers = probe.tHead.rows[0].cells;
			const natural = Array.from(headers, header => Math.ceil(header.getBoundingClientRect().width / (scale || 1)));
			// The narrowest each column can be when its text wraps between words (never inside one): a grid wider than its viewport
			// narrows its columns towards these before it scrolls sideways. Cells keep their stylesheet white-space, so a cell that never
			// wraps (the row command icons) keeps its full width.
			probe.style.width = "min-content";
			for (const cell of probe.querySelectorAll("th, td")) Object.assign(cell.style, { whiteSpace: "", overflowWrap: "normal" });
			const narrowest = Array.from(headers, header => Math.ceil(header.getBoundingClientRect().width / (scale || 1)));
			for (let index = 0; index < columns.length; index++) {
				if (Measured(columns[index])) continue;
				naturalWidths.set(columns[index], { width: natural[index], minimum: Math.min(narrowest[index], natural[index]), configuration: Configuration(columns[index]), provisional: empty });
			}
		} finally {
			probe.remove();
		}
	};
	const LayoutColumns = () => {
		layoutPending = false;
		if (viewportWidth <= 0)
			return;
		const columns = Array.from(table.querySelector("colgroup").children);
		if (!columns.length)
			return;
		MeasureNaturalWidths(columns);
		const widths = columns.map(column => {
			const configuredWidth = Number(column.dataset.gridWidth);
			const resized = resizedWidths.get(column);
			if (resized && resized.configuration !== Configuration(column))
				resizedWidths.delete(column);
			if (!resizedWidths.has(column) && Number.isFinite(storedWidths[column.dataset.gridKey]))
				resizedWidths.set(column, { width: storedWidths[column.dataset.gridKey], configuration: Configuration(column) });
			const natural = naturalWidths.get(column);
			return resizedWidths.get(column)?.width ?? Math.max(configuredWidth, natural?.configuration === Configuration(column) ? natural.width : 0);
		});
		// Wider than the viewport: unresized columns give up width towards their word-wrapped minimum (never below it), in proportion
		// to what each can spare; only what remains scrolls. A column the user resized keeps its width.
		const viewportPixels = Math.floor(viewportWidth);
		let excess = widths.reduce((total, width) => total + width, 0) - viewportPixels;
		if (excess > 0) {
			const floors = columns.map((column, index) => {
				const natural = naturalWidths.get(column);
				if (resizedWidths.has(column) || natural?.configuration !== Configuration(column) || !Number.isFinite(natural.minimum))
					return widths[index];
				return Math.min(widths[index], natural.minimum);
			});
			const spare = widths.reduce((total, width, index) => total + (width - floors[index]), 0);
			if (spare > 0) {
				const share = Math.min(1, excess / spare);
				for (let index = 0; index < widths.length; index++)
					widths[index] = Math.max(floors[index], Math.floor(widths[index] - (widths[index] - floors[index]) * share));
			}
		}
		const stretches = columns.map(column => column.dataset.gridExpands === "true" && !resizedWidths.has(column));
		const stretchCount = stretches.filter(Boolean).length;
		const minimumWidth = widths.reduce((total, width) => total + width, 0);
		// clientWidth rounds fractional content widths up, which can repeatedly introduce a horizontal scrollbar at browser zoom.
		const tableWidth = stretchCount ? Math.max(minimumWidth, Math.floor(viewportWidth)) : minimumWidth;
		const extraWidth = stretchCount ? (tableWidth - minimumWidth) / stretchCount : 0;
		// Table-column percentage calculations are not interoperable; allocate spare pixels explicitly.
		for (let index = 0; index < columns.length; index++)
			SetStyle(columns[index], "width", (widths[index] + (stretches[index] ? extraWidth : 0)) + "px");
		SetStyle(table, "minWidth", minimumWidth + "px");
		SetStyle(table, "width", tableWidth + "px");
	};
	const Measure = () => {
		frame = 0;
		if (disposed || !element.isConnected)
			return;
		if (layoutPending)
			LayoutColumns();
		if (!autoPageSize || element.getAttribute("aria-busy") === "true" || element.querySelector(".sphere10-grid-edit-bar"))
			return;

		const rows = Array.from(table?.tBodies[0]?.rows ?? []).filter(row => !row.classList.contains("sphere10-grid-detail-row"));
		if (!rows.length || rows[0].querySelector(".sphere10-grid-empty"))
			return;
		const scale = viewport.getBoundingClientRect().height / (viewport.offsetHeight || 1);
		const available = viewport.clientHeight * scale - table.tHead.getBoundingClientRect().height - (table.caption?.getBoundingClientRect().height ?? 0);
		// Capacity counts source rows only. An expanded detail scrolls within the viewport and never pages its own row away.
		const heights = rows.map(row => row.getBoundingClientRect().height);
		if (heights.some(height => height <= 0) || available <= 0)
			return;
		// Count complete ordered rows, then estimate only the rows not yet fetched. An observed overflow bounds
		// further estimates for this viewport/page so a large next row cannot cause a shrink/grow request loop.
		let used = 0;
		let capacity = 0;
		for (const height of heights) {
			if (used + height > available + .5) break;
			used += height;
			capacity++;
		}
		if (capacity < heights.length)
			capacityCeiling = Math.min(capacityCeiling, Math.max(1, capacity));
		else
			capacity += Math.floor(Math.max(0, available - used) / heights[heights.length - 1]);
		const pageSize = Math.min(capacityCeiling, Math.max(1, capacity));
		if (pageSize !== lastPageSize) {
			lastPageSize = pageSize;
			receiver.invokeMethodAsync("SetViewportPageSizeAsync", pageSize).catch(() => {});
		}
	};
	const Schedule = () => {
		if (!frame && !disposed)
			frame = requestAnimationFrame(Measure);
	};
	const StopDrag = event => {
		if (event && drag && event.pointerId !== drag.pointerId)
			return;
		if (drag?.grip.hasPointerCapture(drag.pointerId))
			drag.grip.releasePointerCapture(drag.pointerId);
		if (drag) {
			const column = drag.columns[drag.index];
			if (column.dataset.gridKey && resizedWidths.has(column)) {
				storedWidths[column.dataset.gridKey] = resizedWidths.get(column).width;
				receiver.invokeMethodAsync("SetColumnWidthAsync", column.dataset.gridKey, storedWidths[column.dataset.gridKey]).catch(() => {});
			}
		}
		drag = null;
	};
	const OnPointerDown = event => {
		const grip = event.target.closest(".sphere10-grid-resizer");
		if (!grip || event.button !== 0 || grip.closest("table") !== table)
			return;
		event.preventDefault();
		event.stopPropagation();
		const header = grip.closest("th");
		const columns = Array.from(table.querySelector("colgroup").children);
		const scale = table.getBoundingClientRect().width / parseFloat(getComputedStyle(table).width);
		const widths = Array.from(table.tHead.rows[0].cells, cell => cell.getBoundingClientRect().width / scale);
		drag = { grip, columns, widths, scale, index: header.cellIndex, pointerId: event.pointerId, startX: event.clientX };
		grip.setPointerCapture(event.pointerId);
	};
	// A single click on a row that opens on a click (data-grid-open-row) opens it, unless it landed on a control inside the row, which
	// does only what that control does, or it ended a text selection. The second click of a double-click opens nothing more. Blazor's
	// own click handler still selects the row.
	const OnClick = event => {
		if (event.button !== 0 || event.detail > 1)
			return;
		const row = event.target.closest("tr[data-grid-open-row]");
		if (!row || row.parentElement?.parentElement !== table)
			return;
		const control = event.target.closest(RowControlSelector);
		if (control && row.contains(control))
			return;
		const selection = window.getSelection();
		if (selection && !selection.isCollapsed && row.contains(selection.anchorNode))
			return;
		receiver.invokeMethodAsync("OpenClickedRowAsync", Number(row.parentElement.dataset.gridRows), Number(row.dataset.gridOpenRow)).catch(() => {});
	};
	// Row navigation (data-grid-navigation): on a focused row of this table the arrow keys select the row above or below, Page Up and
	// Page Down turn the page, or move a screenful on a grid without pages, and Home and End select the first and last row. The wheel
	// moves the selected row, one row for each notch; with no row selected it scrolls the viewport as usual. Keys pressed inside a
	// control or an editor of a row stay with that control, and a nested grid's rows belong to its own behavior.
	const Navigate = (navigation, rows) => {
		revealPending = true;
		receiver.invokeMethodAsync("NavigateRowsAsync", navigation, rows).catch(() => {});
	};
	const OnKeyDown = event => {
		const navigation = NavigationKeys[event.key];
		if (navigation === undefined || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey || element.dataset.gridNavigation !== "true")
			return;
		const row = event.target;
		if (!(row instanceof HTMLTableRowElement) || !row.hasAttribute("aria-selected") || row.parentElement?.parentElement !== table)
			return;
		event.preventDefault();
		// An arrow moves one row. A page move carries the rows that fit beneath the header, which a grid without pages moves by.
		const available = viewport.clientHeight - table.tHead.offsetHeight;
		Navigate(navigation, navigation === NavigationPrevious || navigation === NavigationNext ? 1 : Math.max(1, Math.floor(available / (row.offsetHeight || 1))));
	};
	const OnWheel = event => {
		if (!event.deltaY || event.ctrlKey || element.dataset.gridNavigation !== "true" || event.target.closest?.("table") !== table
			|| !table.tBodies[0]?.querySelector(":scope > tr[aria-selected='true']"))
			return;
		event.preventDefault();
		// A wheel notch reports about 100 pixels, or 3 lines; a touchpad reports many small distances that add up to a row each.
		wheelTravel += event.deltaMode === 1 ? event.deltaY * 100 / 3 : event.deltaMode === 2 ? event.deltaY * 100 : event.deltaY;
		const steps = Math.trunc(wheelTravel / 100);
		if (!steps)
			return;
		wheelTravel -= steps * 100;
		Navigate(steps > 0 ? NavigationNext : NavigationPrevious, Math.abs(steps));
	};
	// After a move the selected row takes the focus, so the next key continues from it, and is scrolled clear of the sticky header
	// and the viewport's bottom edge. A page turn that left the focus on no row gives it to the page's first row.
	const RevealSelection = () => {
		if (!revealPending || element.getAttribute("aria-busy") === "true")
			return;
		revealPending = false;
		const body = table.tBodies[0];
		const row = body?.querySelector(":scope > tr[aria-selected='true']")
			?? (table.contains(document.activeElement) ? null : body?.querySelector(":scope > tr[aria-selected]"));
		if (!row)
			return;
		row.focus({ preventScroll: true });
		const box = viewport.getBoundingClientRect();
		const bounds = row.getBoundingClientRect();
		const top = box.top + table.tHead.getBoundingClientRect().height;
		const bottom = box.top + viewport.clientHeight;
		if (bounds.top < top)
			viewport.scrollTop -= top - bounds.top;
		else if (bounds.bottom > bottom)
			viewport.scrollTop += bounds.bottom - bottom;
	};
	const OnPointerMove = event => {
		if (!drag || event.pointerId !== drag.pointerId)
			return;
		const width = Math.min(100000, Math.max(40, drag.widths[drag.index] + (event.clientX - drag.startX) / drag.scale));
		// Only the dragged column receives an explicit override; other preferred columns still share spare width.
		const column = drag.columns[drag.index];
		resizedWidths.set(column, { width, configuration: Configuration(column) });
		layoutPending = true;
		capacityCeiling = 9999;
		Schedule();
	};
	const Dispose = () => {
		if (disposed)
			return;
		disposed = true;
		if (drag?.grip.hasPointerCapture(drag.pointerId))
			drag.grip.releasePointerCapture(drag.pointerId);
		drag = null;
		cancelAnimationFrame(frame);
		resizeObserver.disconnect();
		removalObserver.disconnect();
		element.removeEventListener("pointerdown", OnPointerDown);
		element.removeEventListener("pointermove", OnPointerMove);
		element.removeEventListener("pointerup", StopDrag);
		element.removeEventListener("pointercancel", StopDrag);
		element.removeEventListener("click", OnClick);
		element.removeEventListener("keydown", OnKeyDown);
		viewport.removeEventListener("wheel", OnWheel);
	};
	const resizeObserver = new ResizeObserver(entries => {
		let measurementPending = false;
		for (const entry of entries) {
			if (entry.target === viewport && viewportWidth !== entry.contentRect.width) {
				viewportWidth = entry.contentRect.width;
				capacityCeiling = 9999;
				layoutPending = true;
			}
			if (entry.target === viewport && viewportHeight !== entry.contentRect.height) {
				viewportHeight = entry.contentRect.height;
				capacityCeiling = 9999;
			}
			// Table height changes can affect page capacity; they must not feed column widths back into layout.
			measurementPending ||= layoutPending || autoPageSize;
		}
		if (measurementPending)
			Schedule();
	});
	resizeObserver.observe(viewport);
	resizeObserver.observe(table);
	const removalObserver = new MutationObserver(() => {
		if (!element.isConnected)
			Dispose();
	});
	removalObserver.observe(document.body, { childList: true, subtree: true });
	element.addEventListener("pointerdown", OnPointerDown);
	element.addEventListener("pointermove", OnPointerMove);
	element.addEventListener("pointerup", StopDrag);
	element.addEventListener("pointercancel", StopDrag);
	element.addEventListener("click", OnClick);
	element.addEventListener("keydown", OnKeyDown);
	// Not passive: a wheel that moves the selected row must not also scroll the viewport.
	viewport.addEventListener("wheel", OnWheel, { passive: false });

	// Blazor calls Update after rendering; geometry changes are coalesced into the next animation frame.
	return {
		ApplyWidths(widths) {
			storedWidths = SanitizeWidths(widths);
			resizedWidths = new WeakMap();
			layoutPending = true;
			Schedule();
		},
		Update(enabled) {
			if (enabled && !autoPageSize)
				lastPageSize = 0;
			autoPageSize = enabled;
			if (pageIdentity !== element.dataset.gridPageIdentity) {
				pageIdentity = element.dataset.gridPageIdentity;
				capacityCeiling = 9999;
				lastPageSize = 0;
			}
			// Rendering may replace column definitions or restore their declarative inline widths.
			layoutPending = true;
			Schedule();
			RevealSelection();
		},
		Dispose
	};
}

// The keys that move a grid's selected row, as BlazorGridRowNavigation numbers the moves.
const NavigationPrevious = 0;
const NavigationNext = 1;
const NavigationKeys = { ArrowUp: NavigationPrevious, ArrowDown: NavigationNext, PageUp: 2, PageDown: 3, Home: 4, End: 5 };

// The controls inside a row whose clicks never open it: the row commands, the detail toggle, editors, links, buttons and other
// interactive elements of cell templates, and anything a template marks with data-grid-no-open.
const RowControlSelector = "a[href], button, input, select, textarea, label, summary, [contenteditable]:not([contenteditable='false']), "
	+ "[role='button'], [role='link'], [role='checkbox'], [role='switch'], [role='menuitem'], [role='tab'], [data-grid-no-open], "
	+ ".sphere10-grid-actions, .sphere10-grid-detail-toggle, .sphere10-grid-editor";

// Reads an existing legacy value only; current preferences are saved through UserSettings.
export function ReadLegacySettings(key) {
	if (!key) return null;
	try {
		const parsed = JSON.parse(localStorage.getItem("sphere10-grid:" + key));
		if (!parsed || typeof parsed !== "object" || Array.isArray(parsed)) return null;
		return {
			pageMode: [0, 1, 2].includes(parsed.pageMode) ? parsed.pageMode : 0,
			pageSize: Number.isInteger(parsed.pageSize) ? Math.min(9999, Math.max(1, parsed.pageSize)) : 10,
			pageNumber: Number.isInteger(parsed.pageNumber) ? Math.min(2147483647, Math.max(0, parsed.pageNumber)) : 0,
			sortColumnName: typeof parsed.sortColumnName === "string" ? parsed.sortColumnName : null,
			sortDirection: [0, 1, 2].includes(parsed.sortDirection) ? parsed.sortDirection : 0,
			columnWidths: SanitizeWidths(parsed.columnWidths)
		};
	} catch {
		// Missing, damaged or unavailable browser records do not prevent a usable grid.
		return null;
	}
}

// Geometry accepts only bounded CSS pixel overrides; natural and stretch columns remain absent.
function SanitizeWidths(widths) {
	const result = {};
	if (widths && typeof widths === "object" && !Array.isArray(widths))
		for (const [key, width] of Object.entries(widths))
			if (key && Number.isFinite(width) && width > 0) result[key] = Math.min(100000, Math.max(40, width));
	return result;
}

// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

//////////////////////////
// Initialization
/////////////////////////

// Page lifecycle shared by every script of a page (see "Page lifecycle" below)
InitializePageLifecycle();

// Initialize native tabs
InitializeTabs();

// Initialize code block copy controls
InitializeCodeBlocks();

// Draw the views of databases that need a library, and keep the measure of the window that full-width media use
InitializeDatabaseViews();
InitializeViewportWidth();

// Apply feather icons, on a page whose theme loads them
if (window.feather) feather.replace();

// Apply some cosmetic fixes
$(document).ready(function () {
    RemoveEmptyBlockChildren();
});

// Render database frames (ensure async loaded script is loaded first)
$(document).ready(function () {
    InitializeDatabases();
});

// TOC initialization
$(document).ready(function () {
    InitializeTableOfContents();
});

// The same, for the content of every later page that site navigation shows in this document
LocalNotion.onNavigated(function () {
    InitializeTabs();
    InitializeCodeBlocks();
    InitializeDatabaseViews();
    if (window.feather) feather.replace();
    RemoveEmptyBlockChildren();
    InitializeDatabases();
    InitializeTableOfContents();
    RefreshContentLibraries();
});

////////////////////////////////////
// Global Functions
////////////////////////////////////

////////////////////////////////////
// Page lifecycle
////////////////////////////////////

/* The scripts of a page start their work through LocalNotion.onPage. A website whose pages are swapped into the open document by site
   navigation (cms_navigation.js) never loads them again, so a script that set up its page also runs for every later page:
     LocalNotion.onPage(start)       start(document) when the page's content is ready, and again for every page shown later
     LocalNotion.onNavigated(start)  only for the pages shown later, for scripts that set up the first page themselves
     LocalNotion.onLeave(stop)       once, before the content of the current page is removed: stop its timers and observers
     LocalNotion.navigationType()    "navigate", "reload" or "back_forward" for the page now shown
   The document raises "ln:page-leave" and "ln:page-load" at the same moments. */
function InitializePageLifecycle() {
    "use strict";
    if (window.LocalNotion && window.LocalNotion.onPage) return;
    const starters = [];
    const followers = [];
    let leavers = [];
    let shown = false;
    let navigationType = "navigate";
    try {
        const entry = window.performance && window.performance.getEntriesByType("navigation")[0];
        if (entry && entry.type) navigationType = entry.type;
    } catch { /* Navigation Timing is optional. */ }
    function run(work) {
        try { work(document); } catch (error) { console.error(error); }
    }
    window.LocalNotion = Object.assign(window.LocalNotion || {}, {
        onPage(start) {
            starters.push(start);
            if (shown) run(start);
        },
        onNavigated(start) {
            followers.push(start);
        },
        onLeave(stop) {
            leavers.push(stop);
        },
        navigationType() {
            return navigationType;
        },
        // Site navigation calls these two around the replacement of the content.
        leavePage() {
            const stopping = leavers;
            leavers = [];
            shown = false;
            stopping.reverse().forEach(run);
            document.dispatchEvent(new CustomEvent("ln:page-leave"));
        },
        enterPage(type) {
            navigationType = type || "navigate";
            shown = true;
            followers.forEach(run);
            starters.slice().forEach(run);
            document.dispatchEvent(new CustomEvent("ln:page-load", { detail: { navigationType } }));
        }
    });
    function enterFirstPage() {
        shown = true;
        starters.slice().forEach(run);
        document.dispatchEvent(new CustomEvent("ln:page-load", { detail: { navigationType } }));
    }
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", enterFirstPage, { once: true });
    else enterFirstPage();
}

////////////////////////////////////
// Page content
////////////////////////////////////

function RemoveEmptyBlockChildren() {
    $(".ln-block-children:not(:has(*))").remove();
    $(".ln-callout-children:not(:has(*))").remove();
}

function InitializeDatabases() {
    // Initialize the datatables (after lazy loaded datatables script loads)
    var maxRetries = 50; // Maximum number of polling attempts
    var interval = 100; // Polling interval in milliseconds
    var tables = $('.ln-database');
    if (!tables.length) return;
    var timer = null;
    // A table that was hidden when it was set up, such as one in a closed tab, is measured again once its tab opens.
    function AdjustDataTables() {
        if (typeof $.fn.DataTable !== 'undefined')
            $.fn.dataTable.tables({ visible: true, api: true }).columns.adjust();
    }
    window.addEventListener('resize', AdjustDataTables);
    LocalNotion.onLeave(function () {
        clearTimeout(timer);
        window.removeEventListener('resize', AdjustDataTables);
        if (typeof $.fn.DataTable !== 'undefined')
            tables.each(function () { if ($.fn.DataTable.isDataTable(this)) $(this).DataTable().destroy(); });
    });

    function SetDataTables(retries) {
        if (typeof $.fn.DataTable !== 'undefined') {
            // DataTables is loaded, initialize it. The table of a database view keeps the widths its columns were given and the order
            // its rows came in, which is the order of the view. It shows every row, as the view does, without the controls of a
            // data grid around it, and still sorts by the column whose name is clicked.
            var views = tables.filter('[data-ln-database-view]');
            tables.not(views).DataTable();
            if (views.length) views.DataTable({
                autoWidth: false, order: [], paging: false, searching: false, info: false,
                layout: { topStart: null, topEnd: null, bottomStart: null, bottomEnd: null }
            });
        } else if (retries > 0) {
            // DataTables is not loaded, check again after a delay
            timer = setTimeout(function () {
                SetDataTables(retries - 1);
            }, interval);
        } else {
            // Max retries reached, log an error or handle as needed
            console.warn('DataTables script did not load in time.');
        }
    }
    // Start polling with the maximum number of retries
    SetDataTables(maxRetries);
}

function InitializeTableOfContents() {
    // A heading inside a database view titles a card or a group, not a section of the page
    let heading = $("main .ln-page-content").find(":header").not("[data-toc-skip]").not(".ln-database-views :header");
    for (let i = 0; i < heading.length; i++) {
        const head = heading[i];
        const jhead = $(head);
        var id = jhead.attr('id')
        if (id === "") {
            const URL = head.innerText.replace(/ /g, '_');
            jhead.attr('id', URL);
        }
        let header_level = parseInt(head.tagName.slice(-1));
        let spacing = "";
        spacing = `style="padding-left: ` + (header_level - 1) * 2 + `rem;"`
        const this_head = `<li class="py-1 ln-behaviour-hover-highlight" style="transform: rotate(0);"><a ${spacing} class="text-secondary stretched-link" href="#${id}">${head.innerText}</a></li>`
        $('.ln-toc').append(this_head)
    }
}

// The libraries that a loaded page sets up by itself when they arrive: code highlighting, mathematics, diagrams and embedded posts and
// forms. Content shown later by site navigation asks them again, when they are there.
function RefreshContentLibraries() {
    const main = document.querySelector("main") || document.body;
    if (window.Prism && typeof window.Prism.highlightAllUnder === "function") window.Prism.highlightAllUnder(main);
    if (window.MathJax && typeof window.MathJax.typesetPromise === "function") {
        window.MathJax.typesetPromise([main]).catch(error => console.error(error));
        LocalNotion.onLeave(() => {
            if (typeof window.MathJax.typesetClear === "function") window.MathJax.typesetClear([main]);
        });
    }
    if (window.Sphere10Mermaid) window.Sphere10Mermaid.render(document);
    if (window.Sphere10Forms) window.Sphere10Forms.attach(document);
    if (window.twttr && window.twttr.widgets && typeof window.twttr.widgets.load === "function") window.twttr.widgets.load(main);
}

////////////////////////////////////
// Code block clipboard
////////////////////////////////////

function InitializeCodeBlocks() {
    function initialize() {
        document.querySelectorAll('[data-ln-code-block]').forEach(block => {
            const button = block.querySelector('[data-ln-code-copy]');
            const code = block.querySelector('pre > code');
            const status = block.querySelector('.ln-code-status');
            if (!button || !code || !status || button.dataset.lnCopyReady) return;
            button.dataset.lnCopyReady = 'true';
            button.hidden = false;
            const label = button.querySelector('span');
            let resetTimer;
            button.addEventListener('click', async () => {
                clearTimeout(resetTimer);
                button.disabled = true;
                status.textContent = '';
                try {
                    // textContent preserves whitespace and excludes the header and Prism markup.
                    if (navigator.clipboard && window.isSecureContext) {
                        await navigator.clipboard.writeText(code.textContent);
                    } else {
                        // Support exported files and HTTP hosts without the Clipboard API.
                        const selection = window.getSelection();
                        const previousRanges = [];
                        for (let index = 0; index < selection.rangeCount; index++)
                            previousRanges.push(selection.getRangeAt(index).cloneRange());
                        const range = document.createRange();
                        range.selectNodeContents(code);
                        try {
                            selection.removeAllRanges();
                            selection.addRange(range);
                            if (!document.execCommand('copy')) throw new Error('Clipboard unavailable');
                        } finally {
                            selection.removeAllRanges();
                            previousRanges.forEach(previous => selection.addRange(previous));
                        }
                    }
                    label.textContent = 'Copied';
                    status.textContent = 'Code copied to clipboard.';
                } catch {
                    label.textContent = 'Copy failed';
                    status.textContent = 'Copy failed. Select the code and copy it manually.';
                } finally {
                    button.disabled = false;
                    resetTimer = setTimeout(() => { label.textContent = 'Copy'; }, 2000);
                }
            });
        });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', initialize, { once: true });
    else initialize();
}

// Used to search articles on website, just redirects to google
function DoSearch(event) {
    if (event.type === "keypress" && event.key !== "Enter") {
        return; // Do nothing if the key is not Enter
    }

    event.preventDefault(); // Prevent form submission or default button behavior

    const parentElement = event.target.closest('.input-group'); // Get parent .input-group
    const inputElement = parentElement.querySelector('input[type="search"]'); // Find the input inside the parent
    const query = inputElement.value; // Get the value of the input

    if (query.trim() !== "") {
        const domainAndPath = window.location.host + window.location.pathname;
        const googleSearchUrl = `https://www.google.com/search?q=${encodeURIComponent(query)} site:${domainAndPath}`;
        window.location.href = googleSearchUrl; // Redirect to Google search
    }
}

////////////////////////////////////
// Native Notion tabs
////////////////////////////////////

/* Sphere10.VisualRenderer native tabs. MIT license. */
function InitializeTabs() {
    "use strict";
    // Content that site navigation shows later is set up by the controller that the first page made.
    if (window.localNotionTabs) {
        window.localNotionTabs.initialize();
        return;
    }
    const controllers = new WeakMap();
    let nextId = 0;
    function uniqueId() {
        let id;
        do { id = "ln-tab-button-" + (++nextId); } while (document.getElementById(id));
        return id;
    }
    function initialize(group) {
        if (controllers.has(group)) return;
        const panels = Array.from(group.children).filter(child => child.hasAttribute("data-ln-tab"));
        if (!panels.length) return;
        const labels = panels.map(panel => panel.querySelector(":scope > [data-ln-tab-label]"));
        if (labels.some(label => !label)) return;
        const list = document.createElement("div");
        list.className = "ln-tab-list";
        list.setAttribute("role", "tablist");
        list.setAttribute("aria-label", group.getAttribute("aria-label") || "Content tabs");
        const buttons = panels.map((panel, index) => {
            const button = document.createElement("button");
            button.type = "button";
            button.id = uniqueId();
            button.setAttribute("role", "tab");
            button.setAttribute("aria-controls", panel.id);
            const label = labels[index].cloneNode(true);
            // Labels retain rich formatting, but a tab button cannot contain another control.
            label.querySelectorAll("a, button, input, select, textarea, [tabindex]").forEach(element => {
                element.replaceWith(...element.childNodes);
            });
            label.querySelectorAll("[id]").forEach(element => element.removeAttribute("id"));
            button.append(...label.childNodes);
            if (!button.textContent.trim() && !button.querySelector("img[alt]"))
                button.setAttribute("aria-label", "Tab " + (index + 1));
            panel.setAttribute("role", "tabpanel");
            panel.setAttribute("aria-labelledby", button.id);
            panel.tabIndex = 0;
            button.addEventListener("click", () => activate(index));
            button.addEventListener("keydown", event => {
                let target;
                const rtl = getComputedStyle(list).direction === "rtl";
                if (event.key === "ArrowRight") target = index + (rtl ? -1 : 1);
                else if (event.key === "ArrowLeft") target = index + (rtl ? 1 : -1);
                else if (event.key === "Home") target = 0;
                else if (event.key === "End") target = panels.length - 1;
                else return;
                event.preventDefault();
                target = (target + panels.length) % panels.length;
                activate(target);
                buttons[target].focus();
            });
            list.append(button);
            return button;
        });
        function activate(index) {
            panels.forEach((panel, item) => {
                panel.hidden = item !== index;
                buttons[item].setAttribute("aria-selected", String(item === index));
                buttons[item].tabIndex = item === index ? 0 : -1;
            });
            // Existing image/diagram/layout consumers can remeasure a newly visible panel.
            window.dispatchEvent(new Event("resize"));
        }
        controllers.set(group, { panels, activate });
        group.prepend(list);
        group.classList.add("ln-tabs-enhanced");
        labels.forEach(label => { label.hidden = true; });
        activate(0);
    }
    function revealHash() {
        let id;
        try { id = decodeURIComponent(location.hash.slice(1)); } catch { return; }
        const target = id && document.getElementById(id);
        if (!target) return;
        let panel = target.closest("[data-ln-tab]");
        let revealed = false;
        while (panel) {
            const group = panel.parentElement;
            const controller = controllers.get(group);
            if (controller) {
                controller.activate(controller.panels.indexOf(panel));
                revealed = true;
            }
            panel = group.closest("[data-ln-tab]");
        }
        if (revealed) requestAnimationFrame(() => target.scrollIntoView());
    }
    function initializeAll() {
        document.querySelectorAll("[data-ln-tabs]").forEach(initialize);
        revealHash();
    }
    window.localNotionTabs = { initialize: initializeAll };
    window.addEventListener("hashchange", revealHash);
    // Clicking the current fragment again does not raise hashchange.
    document.addEventListener("click", event => {
        const link = event.target.closest && event.target.closest("a[href]");
        if (!link) return;
        const url = new URL(link.href, location.href);
        if (url.origin === location.origin && url.pathname === location.pathname && url.search === location.search && url.hash === location.hash)
            requestAnimationFrame(revealHash);
    });
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initializeAll, { once: true });
    else initializeAll();
}

////////////////////////////////////
// Authored layout
////////////////////////////////////

// Full-width media are as wide as the window without its scroll bar, which a stylesheet cannot measure.
function InitializeViewportWidth() {
    "use strict";
    if (window.localNotionViewportWidth) return;
    window.localNotionViewportWidth = true;
    function measure() {
        document.documentElement.style.setProperty("--ln-viewport-width", document.documentElement.clientWidth + "px");
    }
    window.addEventListener("resize", measure);
    measure();
}

////////////////////////////////////
// Database views
////////////////////////////////////

/* The calendar, timeline, chart and map views of a database. Such a view names the library that draws it in data-ln-require-script and
   data-ln-require-style, carries its data as JSON, and shows a readable list or table until it is drawn. A library is loaded once, when
   a page holds a view that needs it. InitializeDatabaseViews() can be called again at any time: it draws the views that are new or that
   have become visible, such as the panel of a tab that was opened. window.localNotionDatabaseViews.initialize() does the same. */
function InitializeDatabaseViews() {
    "use strict";
    // Content that site navigation shows later is drawn by the controller that the first page made.
    if (window.localNotionDatabaseViews) {
        window.localNotionDatabaseViews.initialize();
        return;
    }
    const loads = new Map();
    const palette = ["#337EA9", "#D9730D", "#448361", "#9065B0", "#D44C47", "#CB912F", "#C14C8A", "#9F6B53", "#787774"];
    let drawn = [];
    let leaving = false;

    // A script or a stylesheet is loaded once, however many views ask for it.
    function load(url, isStyle) {
        if (!loads.has(url)) loads.set(url, new Promise((resolve, reject) => {
            const element = document.createElement(isStyle ? "link" : "script");
            if (isStyle) {
                element.rel = "stylesheet";
                element.href = url;
            } else {
                element.src = url;
                element.async = false;
            }
            element.addEventListener("load", () => resolve(), { once: true });
            element.addEventListener("error", () => {
                loads.delete(url);
                reject(new Error("Could not load " + url));
            }, { once: true });
            document.head.append(element);
        }));
        return loads.get(url);
    }

    // The stylesheets of a view are in place before its scripts run, and the scripts run in the order the view names them.
    function loadRequirements(view) {
        const named = attribute => (view.getAttribute(attribute) || "").split(/\s+/).filter(Boolean);
        return Promise.all(named("data-ln-require-style").map(url => load(url, true)))
            .then(() => named("data-ln-require-script").reduce((chain, url) => chain.then(() => load(url, false)), Promise.resolve()));
    }

    // A colour of the page's palette by its name, as the stylesheet defines it.
    function paletteColor(name, fallback) {
        const value = name && getComputedStyle(document.documentElement).getPropertyValue("--ln-" + name.replace("-background", "")).trim();
        return value || fallback;
    }

    function escapeHtml(text) {
        return String(text == null ? "" : text).replace(/[&<>"']/g, character => "&#" + character.charCodeAt(0) + ";");
    }

    // Writes each figure at its bar, point or slice, for a chart that asks for it.
    const valueLabels = {
        id: "lnValueLabels",
        afterDatasetsDraw(chart) {
            const context = chart.ctx;
            const style = getComputedStyle(chart.canvas);
            context.save();
            context.font = "12px " + style.fontFamily;
            context.fillStyle = style.color;
            context.textAlign = "center";
            context.textBaseline = "bottom";
            chart.data.datasets.forEach((dataset, index) => {
                const meta = chart.getDatasetMeta(index);
                if (meta.hidden) return;
                meta.data.forEach((element, item) => {
                    if (dataset.data[item] == null) return;
                    const position = element.tooltipPosition();
                    context.fillText(String(dataset.data[item]), position.x, position.y - 4);
                });
            });
            context.restore();
        }
    };

    // Each drawer draws one kind of view into its canvas and returns what removes the drawing again, or nothing when it cannot draw.
    const drawers = {
        calendar(view, data, canvas) {
            const options = {
                initialView: data.week ? "dayGridWeek" : "dayGridMonth",
                weekends: data.weekends,
                height: "auto",
                dayMaxEvents: 4,
                headerToolbar: { start: "title", center: "", end: "today prev,next" },
                events: data.events.map(event => ({
                    title: event.title || "Untitled",
                    start: event.start,
                    end: event.end || undefined,
                    allDay: event.allDay,
                    url: event.url || undefined
                }))
            };
            const calendar = new FullCalendar.Calendar(canvas, options);
            calendar.render();

            // A week without events is no use to open on, so the calendar moves to the next event, or to the last one.
            const isShown = event => new Date(event.start) < calendar.view.activeEnd && new Date(event.end || event.start) >= calendar.view.activeStart;
            if (!data.events.some(isShown)) {
                const starts = data.events.map(event => event.start).sort();
                calendar.gotoDate(starts.find(start => new Date(start) >= calendar.view.activeStart) || starts[starts.length - 1]);
            }
            return () => calendar.destroy();
        },

        timeline(view, data, canvas) {
            // The chart writes a name as markup, so the name is escaped. A click on a bar opens the page of its row, and the chart
            // opens at its first bar.
            const modes = { hours: "Hour", day: "Day", week: "Week", biweek: "Week", month: "Month", quarter: "Month", year: "Year", years: "Year" };
            const tasks = data.tasks.map((task, index) => ({
                id: "ln-task-" + index,
                name: escapeHtml(task.name || "Untitled"),
                start: data.timed ? new Date(task.start) : task.start,
                end: data.timed ? new Date(task.end) : task.end,
                progress: 0,
                color: paletteColor(task.color, undefined),
                url: task.url
            }));
            new Gantt(canvas, tasks, {
                view_mode: modes[data.scale] || "Month",
                view_mode_select: true,
                readonly: true,
                today_button: false,
                infinite_padding: false,
                scroll_to: tasks.map(task => task.start).sort((first, second) => new Date(first) - new Date(second))[0],
                popup: false,
                on_click: task => {
                    if (task.url) window.location.href = task.url;
                }
            });
            return () => canvas.replaceChildren();
        },

        chart(view, data, canvas) {
            // A donut colours its slices, and every other chart its series.
            const isDonut = data.type === "donut";
            const isLine = data.type === "line";
            const datasets = data.series.map((series, index) => {
                const color = paletteColor(series.color, palette[index % palette.length]);
                return {
                    label: series.label,
                    data: series.values,
                    backgroundColor: isDonut ? data.categories.map((category, slice) => palette[slice % palette.length]) : isLine ? color + "33" : color,
                    borderColor: isDonut ? "#fff" : color,
                    borderWidth: isLine || isDonut ? 2 : 0,
                    tension: data.smooth ? 0.35 : 0,
                    fill: isLine && data.fill
                };
            });
            const categoryAxis = { stacked: data.stacked, grid: { display: false }, title: { display: !!data.categoryTitle, text: data.categoryTitle || "" } };
            const valueAxis = { stacked: data.stacked, beginAtZero: true, title: { display: !!data.valueTitle, text: data.valueTitle || "" } };
            if (data.minimum != null) valueAxis.min = data.minimum;
            if (data.maximum != null) valueAxis.max = data.maximum;
            const isHorizontal = data.type === "bar";
            const chart = new Chart(canvas.querySelector("canvas"), {
                type: isDonut ? "doughnut" : isLine ? "line" : "bar",
                data: { labels: data.categories, datasets },
                options: {
                    indexAxis: isHorizontal ? "y" : "x",
                    responsive: true,
                    maintainAspectRatio: false,
                    layout: { padding: data.labels ? { top: 16, right: 16 } : 0 },
                    plugins: { legend: { display: !!data.legend, position: isDonut ? "right" : "top" } },
                    scales: isDonut ? {} : isHorizontal ? { x: valueAxis, y: categoryAxis } : { x: categoryAxis, y: valueAxis }
                },
                plugins: data.labels ? [valueLabels] : []
            });
            return () => chart.destroy();
        },

        map(view, data, canvas) {
            // A map needs tiles, which only a page on the web has, and places with coordinates. Without them the list of places stays.
            const tiles = view.getAttribute("data-ln-map-tiles") || "";
            if (!tiles.includes("{z}") || !data.places.length) return null;
            const map = L.map(canvas, { scrollWheelZoom: false });
            L.tileLayer(tiles, { attribution: view.getAttribute("data-ln-map-attribution") || "", maxZoom: 19 }).addTo(map);
            const markers = data.places.map(place => {
                // The popup is built from text, never from markup.
                const popup = document.createElement("div");
                const title = document.createElement(place.url ? "a" : "strong");
                title.textContent = place.title || place.name || "Untitled";
                if (place.url) title.href = place.url;
                popup.append(title);
                [place.name, place.address].filter(Boolean).forEach(line => {
                    const element = document.createElement("div");
                    element.textContent = line;
                    popup.append(element);
                });
                return L.marker([place.latitude, place.longitude], { title: place.title || place.name || "" }).bindPopup(popup).addTo(map);
            });
            // A map that is drawn inside a closed tab has no size yet, so the places are fitted again whenever the canvas changes its
            // size, until the reader moves the map.
            const bounds = L.featureGroup(markers).getBounds().pad(0.2);
            const touches = ["pointerdown", "wheel", "keydown"];
            let moved = false;
            const touch = () => { moved = true; };
            const fit = () => {
                map.invalidateSize();
                if (!moved && canvas.clientWidth && canvas.clientHeight) map.fitBounds(bounds, { maxZoom: 14, animate: false });
            };
            touches.forEach(name => canvas.addEventListener(name, touch, { passive: true }));
            map.fitBounds(bounds, { maxZoom: 14 });
            const observer = new ResizeObserver(fit);
            observer.observe(canvas);
            return () => {
                observer.disconnect();
                touches.forEach(name => canvas.removeEventListener(name, touch));
                map.remove();
            };
        }
    };

    function draw(view) {
        const drawer = drawers[view.getAttribute("data-ln-database-live")];
        const source = view.querySelector(":scope > script[type='application/json']");
        const canvas = view.querySelector(":scope > .ln-database-canvas");
        if (!drawer || !source || !canvas) return;
        view.setAttribute("data-ln-live-state", "loading");
        loadRequirements(view).then(() => {
            if (!view.isConnected) return;
            // A view whose tab closed while its library loaded is drawn when that tab opens.
            if (view.offsetParent === null) {
                view.removeAttribute("data-ln-live-state");
                return;
            }
            // The canvas takes its place before the library measures it.
            view.classList.add("ln-database-live-ready");
            const dispose = drawer(view, JSON.parse(source.textContent), canvas);
            if (dispose) drawn.push(dispose);
            else view.classList.remove("ln-database-live-ready");
            view.setAttribute("data-ln-live-state", dispose ? "ready" : "static");
        }).catch(error => {
            // The readable form stays in place of a view that could not be drawn.
            view.classList.remove("ln-database-live-ready");
            view.setAttribute("data-ln-live-state", "failed");
            console.error(error);
        });
    }

    function initialize() {
        // A view inside a closed tab is drawn when its tab opens, which raises a resize.
        document.querySelectorAll("[data-ln-database-live]:not([data-ln-live-state])").forEach(view => {
            if (view.offsetParent !== null) draw(view);
        });
        if (leaving) return;
        leaving = true;
        LocalNotion.onLeave(() => {
            leaving = false;
            drawn.forEach(dispose => {
                try { dispose(); } catch (error) { console.error(error); }
            });
            drawn = [];
        });
    }

    window.localNotionDatabaseViews = { initialize };
    window.addEventListener("resize", initialize);
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initialize, { once: true });
    else initialize();
}

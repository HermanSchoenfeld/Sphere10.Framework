// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

/* The forms runtime. VisualRenderer draws a complete form, and this script makes it behave: it checks each field as the visitor fills
   it in with the same rules and messages as the server's FormValidator, fetches the option lists that the page fetches for itself, keeps
   a half-filled form when the form asks for that, arms the spam trap and the captcha, and posts the form with fetch.

   A form with data-frame on its captcha holder shows the captcha in a frame of that address, which is a page of the receiver. That page
   tells the form its token with window.parent.postMessage({ type: "ln-form-captcha", token: "...", height: 70 }, "*"), where an empty
   token withdraws the last one and the optional height sizes the frame in pixels.

     Sphere10Forms.attach(root)                       sets up every form in root that is not set up yet, and may be called again
     Sphere10Forms.validate(spec, value, values, upload)  the message of a field's first failing check, or null
     Sphere10Forms.validateAll(specs, values, uploads)    the messages of every failing field, by field name

   A specification is the JSON of a field's data-ln-form-spec attribute. The script shows every message itself, in the field's slot and
   the form's summary, and never in the browser's own bubble or an alert.

   A field whose own script has not finished with it, such as a signature drawn but not yet signed, says so with a message in the
   data-ln-form-incomplete attribute of its data-ln-form-field element. That message is the field's, before any other check, until the
   script takes the attribute away and tells the field with a change event. The message says what to do, so the banner puts the field's
   label before it, as "Customer signature: Press Finish to sign", which tells several such fields apart. */
(function () {
    "use strict";

    if (typeof window !== "undefined" && window.Sphere10Forms) {
        if (typeof document !== "undefined") window.Sphere10Forms.attach(document);
        return;
    }

    ////////////////////////////////////
    // Rules
    ////////////////////////////////////

    // .NET's \w is a letter, a non-spacing mark, a decimal digit or a connector, and Tools.Mail.IsValidEmail does not anchor its expression.
    const word = "[\\p{L}\\p{Mn}\\p{Nd}\\p{Pc}]";
    const emailPattern = new RegExp(word + "+([-+.']" + word + "+)*@" + word + "+([-.]" + word + "+)*\\." + word + "+([-.]" + word + "+)*", "u");
    const numberPattern = /^[+-]?(\d+\.?\d*|\.\d+)$/;
    const datePattern = /^(\d{4})-(\d{2})-(\d{2})$/;
    const timePattern = /^(\d{2}):(\d{2})(?::(\d{2})(?:\.(\d{3}))?)?$/;
    const dateTimePattern = /^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2})(?::(\d{2})(?:\.(\d{3}))?)?| (\d{2}):(\d{2}):(\d{2}))$/;

    function isBlank(value) {
        return value == null || /^\s*$/.test(value);
    }

    function splitList(value) {
        return (value || "").split("\n").map(item => item.trim()).filter(item => item.length > 0);
    }

    // Whether a form's address may take the visitor away from the page: a web address, or a path of the page's own site. A browser reads a
    // path that starts with two slashes, or a slash and a backslash, as another site's address, and drops tabs and line breaks before it
    // reads any address, so an address with a control character is not followed either.
    function isSafeRedirect(address) {
        return !/[\u0000-\u001F\u007F]/.test(address) && /^(https?:\/\/|\/(?![\/\\]))/i.test(address);
    }

    function moment(year, month, day, hours, minutes, seconds, milliseconds) {
        const y = +year, m = +month, d = +day;
        if (y < 1 || m < 1 || m > 12 || d < 1) return null;
        const days = [31, (y % 4 === 0 && y % 100 !== 0) || y % 400 === 0 ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
        if (d > days[m - 1]) return null;
        const time = clock(hours || "00", minutes || "00", seconds, milliseconds);
        if (time === null) return null;
        return Date.UTC(y, m - 1, d) + time;
    }

    function clock(hours, minutes, seconds, milliseconds) {
        const h = +hours, m = +minutes, s = seconds == null ? 0 : +seconds;
        if (h > 23 || m > 59 || s > 59) return null;
        return ((h * 60 + m) * 60 + s) * 1000 + (milliseconds == null ? 0 : +milliseconds);
    }

    // The value of a field in the order its kind gives values, as FormField.TryGetComparable reads it, or null.
    function comparable(kind, text) {
        text = text == null ? "" : String(text);
        let match;
        switch (kind) {
            case "date":
                match = datePattern.exec(text);
                return match ? moment(match[1], match[2], match[3]) : null;
            case "time":
                match = timePattern.exec(text);
                return match ? clock(match[1], match[2], match[3], match[4]) : null;
            case "dateTime":
                match = dateTimePattern.exec(text);
                if (!match) return null;
                return match[4] != null
                    ? moment(match[1], match[2], match[3], match[4], match[5], match[6], match[7])
                    : moment(match[1], match[2], match[3], match[8], match[9], match[10]);
            default:
                return numberPattern.test(text) ? parseFloat(text) : null;
        }
    }

    // Whether a value is one the kind of field accepts at all, as FormField.IsWellFormed decides it.
    function isWellFormed(spec, value) {
        switch (spec.kind) {
            case "email":
                return emailPattern.test(value);
            case "phone":
                return new RegExp("^(?:" + spec.pattern + ")$").test(value);
            case "url":
                try {
                    const address = new URL(value);
                    return address.protocol === "http:" || address.protocol === "https:";
                } catch {
                    return false;
                }
            case "number":
            case "date":
            case "time":
            case "dateTime":
                return comparable(spec.kind, value) !== null;
            case "dropDown":
            case "radio":
                return !spec.options || spec.options.length === 0 || spec.options.indexOf(value) >= 0;
            case "check":
                return !spec.options || spec.options.length === 0 || splitList(value).every(item => spec.options.indexOf(item) >= 0);
            case "checkBox":
                return value === "1" || value === "0";
            case "photo":
            case "video":
            case "attachment":
                return /^[0-9a-f]{8}-?[0-9a-f]{4}-?[0-9a-f]{4}-?[0-9a-f]{4}-?[0-9a-f]{12}$/i.test(value) || /^\{[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\}$/i.test(value);
            default:
                return true;
        }
    }

    function integer(text) {
        const number = parseInt(text, 10);
        return isNaN(number) ? 0 : number;
    }

    // Whether a value meets a rule, as the rule's IsSatisfiedBy decides it. A rule the page does not know is the server's to check.
    function isSatisfied(rule, spec, value, values, upload) {
        switch (rule.type) {
            case "length": {
                const length = value.replace(/\r\n/g, "\n").length;
                const min = integer(rule.min), max = integer(rule.max);
                return length >= min && (max === 0 || length <= max);
            }
            case "count": {
                const count = splitList(value).length;
                const min = integer(rule.min), max = integer(rule.max);
                return count >= min && (max === 0 || count <= max);
            }
            case "range": {
                const actual = comparable(spec.kind, value);
                if (actual === null) return true;
                const min = rule.min == null || rule.min === "" ? null : comparable(spec.kind, rule.min);
                const max = rule.max == null || rule.max === "" ? null : comparable(spec.kind, rule.max);
                return (min === null || actual >= min) && (max === null || actual <= max);
            }
            case "pattern":
                return new RegExp("^(?:" + rule.pattern + ")$").test(value);
            case "equalTo": {
                const other = values && Object.prototype.hasOwnProperty.call(values, rule.field) ? values[rule.field] : "";
                return value === (other == null ? "" : String(other));
            }
            case "file": {
                if (!upload) return true;
                const accepted = (rule.accept || "").split(",").map(entry => entry.trim()).filter(entry => entry.length > 0);
                const fileName = (upload.fileName || "").toLowerCase();
                const contentType = (upload.contentType || "").toLowerCase();
                const typeAccepted = accepted.length === 0 || accepted.some(entry => {
                    entry = entry.toLowerCase();
                    if (entry.startsWith(".")) return fileName.endsWith(entry);
                    if (entry.endsWith("/*")) return contentType.startsWith(entry.substring(0, entry.length - 1));
                    return contentType === entry;
                });
                return typeAccepted && (rule.maxBytes == null || upload.length <= rule.maxBytes);
            }
            default:
                return true;
        }
    }

    // The message of a field's first failing check, or null. The order is the server's: required, then the kind of value, then each rule.
    function validate(spec, value, values, upload) {
        value = value == null ? "" : String(value);
        const hasUpload = !!upload;
        const isEmpty = !hasUpload && (isBlank(value) || (spec.kind === "checkBox" && value === "0"));
        if (isEmpty && spec.required)
            return spec.requiredMessage || ((spec.label || spec.name) + " is required");
        if (!isEmpty && !hasUpload && !isWellFormed(spec, value))
            return spec.invalidMessage || ((spec.label || spec.name) + " is not valid");
        const rules = spec.rules || [];
        for (const rule of rules) {
            const appliesToEmpty = rule.type === "equalTo" || rule.type === "count";
            if ((!isEmpty || appliesToEmpty) && !isSatisfied(rule, spec, value, values, upload))
                return rule.message;
        }
        return null;
    }

    function validateAll(specs, values, uploads) {
        const messages = {};
        for (const spec of specs) {
            const upload = (uploads || []).find(candidate => candidate.fieldName === spec.name);
            const message = validate(spec, values[spec.name], values, upload);
            if (message !== null) messages[spec.name] = message;
        }
        return messages;
    }

    const api = { attach: attach, validate: validate, validateAll: validateAll };
    if (typeof window !== "undefined") window.Sphere10Forms = api;
    if (typeof module !== "undefined" && module.exports) module.exports = api;
    if (typeof document === "undefined") return;

    ////////////////////////////////////
    // Fields of a page
    ////////////////////////////////////

    function controlsOf(field) {
        return Array.from(field.querySelectorAll("input:not([type=hidden]), select, textarea"));
    }

    function valueOf(field, spec) {
        const controls = controlsOf(field);
        switch (spec.kind) {
            case "check":
                return controls.filter(control => control.checked).map(control => control.value).join("\n");
            case "radio": {
                const checked = controls.find(control => control.checked);
                return checked ? checked.value : "";
            }
            case "checkBox":
                return controls[0] && controls[0].checked ? "1" : "0";
            case "photo":
            case "video":
            case "attachment":
                return "";
            default:
                return controls[0] ? controls[0].value : "";
        }
    }

    function uploadOf(field, spec) {
        if (spec.kind !== "photo" && spec.kind !== "video" && spec.kind !== "attachment") return null;
        const control = controlsOf(field)[0];
        const file = control && control.files && control.files[0];
        return file ? { fieldName: spec.name, fileName: file.name, contentType: file.type, length: file.size, file: file } : null;
    }

    function showMessage(field, message) {
        const slot = field.querySelector("[data-ln-form-message]");
        const controls = controlsOf(field);
        const group = field.querySelector(".ln-form-choices");
        if (slot) {
            slot.textContent = message || "";
            slot.classList.toggle("d-block", !!message);
        }
        for (const control of controls) {
            if (!control.classList.contains("form-check-input") || field.dataset.lnFormKind === "checkBox")
                control.classList.toggle("is-invalid", !!message);
            if (message) control.setAttribute("aria-invalid", "true");
            else control.removeAttribute("aria-invalid");
            if (typeof control.setCustomValidity === "function") control.setCustomValidity(message || "");
        }
        if (group) group.classList.toggle("is-invalid", !!message);
    }

    // The message of a field of the page: what its own script says it still needs, or the message of its first failing check.
    function messageOf(field, values) {
        const incomplete = field.element.getAttribute("data-ln-form-incomplete");
        return incomplete ? incomplete : validate(field.spec, values[field.spec.name], values, uploadOf(field.element, field.spec));
    }

    // A field's message as the banner lists it: a message of the field's own script, which says what to do, after the field's label.
    function listed(field, message) {
        return message === field.element.getAttribute("data-ln-form-incomplete") ? (field.spec.label || field.spec.name) + ": " + message : message;
    }

    function fieldsOf(form) {
        return Array.from(form.querySelectorAll("[data-ln-form-field][data-ln-form-spec]")).map(element => {
            let spec;
            try {
                spec = JSON.parse(element.getAttribute("data-ln-form-spec"));
            } catch {
                spec = { name: element.dataset.lnFormField, kind: "text" };
            }
            return { element: element, spec: spec };
        });
    }

    function valuesOf(form, fields) {
        const values = {};
        for (const field of fields) values[field.spec.name] = valueOf(field.element, field.spec);
        for (const hidden of form.querySelectorAll("input[data-ln-form-hidden]")) values[hidden.name] = hidden.value;
        return values;
    }

    ////////////////////////////////////
    // Forms of a page
    ////////////////////////////////////

    let turnstileLoading = null;

    function loadTurnstile() {
        if (window.turnstile) return Promise.resolve(window.turnstile);
        if (turnstileLoading) return turnstileLoading;
        turnstileLoading = new Promise((resolve, reject) => {
            const script = document.createElement("script");
            script.src = "https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit";
            script.async = true;
            script.onload = () => resolve(window.turnstile);
            script.onerror = () => reject(new Error("The captcha could not be loaded."));
            document.head.appendChild(script);
        });
        return turnstileLoading;
    }

    function fillFromPage(form) {
        // A hidden value written as a page token takes it from the page, and an empty one takes the query parameter of its name.
        const query = new URLSearchParams(window.location.search);
        for (const hidden of form.querySelectorAll("input[data-ln-form-hidden]")) {
            const value = hidden.value;
            if (value === "{PageUrl}") hidden.value = window.location.href;
            else if (value === "{Referrer}") hidden.value = document.referrer;
            else if (/^\{Query:[^{}]+\}$/.test(value)) hidden.value = query.get(value.substring(7, value.length - 1)) || "";
            else if (value === "" && query.has(hidden.name)) hidden.value = query.get(hidden.name);
        }
    }

    function draftKey(body) {
        return "ln-form-draft:" + (body.dataset.lnFormName || "") + ":" + window.location.pathname;
    }

    function restoreDraft(body, fields) {
        let draft = null;
        try {
            draft = JSON.parse(window.localStorage.getItem(draftKey(body)) || "null");
        } catch {
            draft = null;
        }
        if (!draft) return;
        for (const field of fields) {
            if (!Object.prototype.hasOwnProperty.call(draft, field.spec.name)) continue;
            const value = draft[field.spec.name];
            const controls = controlsOf(field.element);

            // A list the page fetches may not have the option yet, so it chooses the value when its options arrive.
            if (field.element.querySelector("[data-ln-form-source]")) field.pending = value;
            switch (field.spec.kind) {
                case "check": {
                    const chosen = splitList(value);
                    controls.forEach(control => { control.checked = chosen.indexOf(control.value) >= 0; });
                    break;
                }
                case "radio":
                    controls.forEach(control => { control.checked = control.value === value; });
                    break;
                case "checkBox":
                    if (controls[0]) controls[0].checked = value === "1";
                    break;
                case "photo":
                case "video":
                case "attachment":
                    break;
                default:
                    if (controls[0] && controls[0].value === "") controls[0].value = value;
            }
        }
    }

    function saveDraft(body, fields) {
        try {
            const draft = {};
            for (const field of fields)
                if (field.spec.kind !== "photo" && field.spec.kind !== "video" && field.spec.kind !== "attachment")
                    draft[field.spec.name] = valueOf(field.element, field.spec);
            window.localStorage.setItem(draftKey(body), JSON.stringify(draft));
        } catch { /* A browser without storage keeps no draft. */ }
    }

    function clearDraft(body) {
        try {
            window.localStorage.removeItem(draftKey(body));
        } catch { /* Nothing was kept. */ }
    }

    // Fetches the options of a list that the page fetches for itself, with the values of the fields its address names.
    function refreshSource(form, field, source, fields) {
        const values = valuesOf(form, fields);
        if (source.dependsOn.some(name => isBlank(values[name]))) {
            replaceOptions(field, []);
            return Promise.resolve();
        }
        const address = source.url.replace(/\{([^{}]+)\}/g, (token, name) => encodeURIComponent(values[name] == null ? "" : values[name]));
        field.element.setAttribute("aria-busy", "true");
        return fetch(address, { headers: { Accept: "application/json" } })
            .then(response => response.ok ? response.json() : [])
            .then(rows => replaceOptions(field, (Array.isArray(rows) ? rows : []).map(row => ({
                value: String(row[source.valueField] == null ? "" : row[source.valueField]),
                text: String(row[source.textField] == null ? row[source.valueField] : row[source.textField])
            }))))
            .catch(() => { /* The list keeps the options it was drawn with. */ })
            .finally(() => field.element.removeAttribute("aria-busy"));
    }

    function replaceOptions(field, options) {
        // A value restored before the options arrived is chosen once they do.
        const previous = field.pending != null ? field.pending : valueOf(field.element, field.spec);
        if (options.length > 0) field.pending = null;
        field.spec.options = options.map(option => option.value);
        const select = field.element.querySelector("select");
        if (select) {
            const empty = select.querySelector("option[value='']");
            select.replaceChildren();
            if (empty) select.appendChild(empty);
            for (const option of options) {
                const element = document.createElement("option");
                element.value = option.value;
                element.textContent = option.text;
                element.selected = option.value === previous;
                select.appendChild(element);
            }
            return;
        }
        const group = field.element.querySelector(".ln-form-choices");
        if (!group) return;
        const type = field.spec.kind === "radio" ? "radio" : "checkbox";
        const chosen = splitList(previous);
        group.replaceChildren();
        options.forEach((option, index) => {
            const id = group.id + "-" + (index + 1);
            const wrapper = document.createElement("div");
            wrapper.className = "form-check";
            const input = document.createElement("input");
            input.id = id;
            input.className = "form-check-input";
            input.type = type;
            input.name = field.spec.name;
            input.value = option.value;
            input.checked = chosen.indexOf(option.value) >= 0;
            if (type === "radio" && field.spec.required) input.required = true;
            const label = document.createElement("label");
            label.className = "form-check-label";
            label.htmlFor = id;
            label.textContent = option.text;
            wrapper.append(input, label);
            group.appendChild(wrapper);
        });
    }

    function setState(container, state) {
        container.setAttribute("data-ln-form-state", state);
    }

    function attachForm(container) {
        const body = container.querySelector("form.ln-form-body");
        if (!body) return;
        container.dataset.lnFormAttached = "";
        body.noValidate = true;
        const shownAt = Date.now();
        const fields = fieldsOf(body);
        const byName = new Map(fields.map(field => [field.spec.name, field]));
        const touched = new Set();
        const summary = container.querySelector("[data-ln-form-summary]");
        const summaryList = summary && summary.querySelector(".ln-form-summary-list");
        const formError = container.querySelector("[data-ln-form-error]");
        const live = container.querySelector("[data-ln-form-live]");
        const submitted = container.querySelector("[data-ln-form-submitted]");
        const button = body.querySelector("button[type=submit]");
        const keepDraft = body.hasAttribute("data-ln-form-keep-draft");
        let captchaWidget = null;
        let captchaFrame = null;
        let captchaToken = null;
        // What the banner lists once a submission has failed: each field's message by its name. It follows the fields from then on.
        let bannerMessages = null;
        // The banner's entries by field name, kept while their field is listed so that a link with the focus keeps it.
        const bannerItems = new Map();

        fillFromPage(body);
        if (keepDraft) restoreDraft(body, fields);

        function check(field) {
            const values = valuesOf(body, fields);
            const message = messageOf(field, values);
            showMessage(field.element, message);
            followSummary(field, message);
            return message;
        }

        function showFormError(message) {
            if (!formError) return;
            formError.textContent = message || "";
            formError.hidden = !message;
        }

        // A submission that failed lists its fields' messages in the banner and announces it. From then on the banner follows the fields:
        // a field that becomes valid leaves it, one that fails again comes back, and the banner hides once it lists nothing. Those changes
        // are not announced again, because each field's own message is, and the focus stays where the visitor is.
        function showSummary(failures) {
            bannerMessages = failures.length === 0 ? null : new Map();
            for (const failure of failures)
                if (!bannerMessages.has(failure.field.spec.name)) bannerMessages.set(failure.field.spec.name, listed(failure.field, failure.message));
            drawSummary(true);
        }

        function followSummary(field, message) {
            message = message === null ? null : listed(field, message);
            if (bannerMessages === null || bannerMessages.get(field.spec.name) === (message === null ? undefined : message)) return;
            if (message === null) bannerMessages.delete(field.spec.name);
            else bannerMessages.set(field.spec.name, message);
            drawSummary(false);
        }

        function drawSummary(announce) {
            if (!summary || !summaryList) return;
            const listed = bannerMessages === null ? [] : fields.filter(field => bannerMessages.has(field.spec.name));
            // An entry whose field left the list goes; a link that had the focus gives it to its field, which is where the visitor is.
            for (const [name, item] of Array.from(bannerItems)) {
                if (bannerMessages !== null && bannerMessages.has(name)) continue;
                const focused = item.contains(document.activeElement);
                item.remove();
                bannerItems.delete(name);
                const control = focused && byName.get(name) ? controlsOf(byName.get(name).element)[0] : null;
                if (control) control.focus();
            }
            // The listed fields keep their entries, in the order of the form, and a new one is put in its place.
            let next = summaryList.firstElementChild;
            for (const field of listed) {
                let item = bannerItems.get(field.spec.name);
                if (!item) {
                    item = document.createElement("li");
                    const link = document.createElement("a");
                    const control = controlsOf(field.element)[0];
                    link.href = "#" + (control ? control.id : "");
                    link.addEventListener("click", event => {
                        event.preventDefault();
                        if (control) control.focus();
                    });
                    item.appendChild(link);
                    bannerItems.set(field.spec.name, item);
                }
                const link = item.firstElementChild;
                if (link.textContent !== bannerMessages.get(field.spec.name)) link.textContent = bannerMessages.get(field.spec.name);
                if (item === next) next = next.nextElementSibling;
                else summaryList.insertBefore(item, next);
            }
            while (next) {
                const stale = next;
                next = next.nextElementSibling;
                stale.remove();
            }
            summary.hidden = listed.length === 0;
            if (live && (announce || listed.length === 0)) live.textContent = listed.length === 0 ? "" : summary.querySelector(".ln-form-summary-heading").textContent;
        }

        // A field is checked once the visitor has left it, and its message goes as soon as its value is valid.
        body.addEventListener("focusout", event => {
            const element = event.target.closest("[data-ln-form-field]");
            const field = element && byName.get(element.dataset.lnFormField);
            if (!field) return;
            touched.add(field.spec.name);
            check(field);
        });
        function onEdit(event) {
            const element = event.target.closest("[data-ln-form-field]");
            const field = element && byName.get(element.dataset.lnFormField);
            // A choice or a chosen file is complete when it is made, so it is checked at once.
            const complete = ["checkBox", "radio", "check", "photo", "video", "attachment"];
            if (field && (touched.has(field.spec.name) || complete.indexOf(field.spec.kind) >= 0)) {
                touched.add(field.spec.name);
                check(field);
            }
            // A field compared with this one is checked again, once the visitor has touched it.
            for (const other of fields)
                if (other !== field && touched.has(other.spec.name) && (other.spec.rules || []).some(rule => rule.type === "equalTo" && field && rule.field === field.spec.name))
                    check(other);
            if (keepDraft) saveDraft(body, fields);
        }
        body.addEventListener("input", onEdit);
        body.addEventListener("change", onEdit);

        // The lists that are fetched by the page, at once or whenever a field they depend on changes.
        for (const field of fields) {
            const holder = field.element.querySelector("[data-ln-form-source]");
            if (!holder) continue;
            let source;
            try {
                source = JSON.parse(holder.getAttribute("data-ln-form-source"));
            } catch {
                continue;
            }
            source.dependsOn = source.dependsOn || [];
            // A list whose fields already have values, from a draft or the values being edited, fetches its options at once.
            const values = valuesOf(body, fields);
            if (source.dependsOn.every(name => !isBlank(values[name]))) refreshSource(body, field, source, fields);
            for (const name of source.dependsOn) {
                const dependency = byName.get(name);
                if (dependency) dependency.element.addEventListener("change", () => refreshSource(body, field, source, fields));
            }
        }

        // A form in a page of another site cannot show the captcha itself, so a page of the receiver shows it in a frame and tells this
        // page the token. Only a message from that frame, sent from the receiver's own origin, is taken.
        const captcha = container.querySelector("[data-ln-form-captcha]");
        let frameAddress = null;
        try {
            frameAddress = captcha && captcha.dataset.frame ? new URL(captcha.dataset.frame, window.location.href) : null;
        } catch {
            frameAddress = null;
        }
        if (frameAddress && /^https?:$/.test(frameAddress.protocol)) {
            captchaFrame = document.createElement("iframe");
            captchaFrame.className = "ln-form-captcha-frame";
            captchaFrame.title = "Captcha";
            captchaFrame.src = frameAddress.href;
            captcha.replaceChildren(captchaFrame);
            window.addEventListener("message", event => {
                if (event.source !== captchaFrame.contentWindow || event.origin !== frameAddress.origin) return;
                const told = event.data;
                if (!told || told.type !== "ln-form-captcha") return;
                captchaToken = typeof told.token === "string" && told.token !== "" ? told.token : null;
                if (typeof told.height === "number" && told.height > 0) captchaFrame.style.height = told.height + "px";
            });
        } else if (captcha && captcha.dataset.sitekey)
            loadTurnstile()
                .then(turnstile => { captchaWidget = turnstile.render(captcha, { sitekey: captcha.dataset.sitekey }); })
                .catch(error => console.error(error));

        body.addEventListener("submit", event => {
            event.preventDefault();
            if (container.getAttribute("data-ln-form-state") === "submitting") return;
            showFormError(null);

            // Every field is checked, and the first that fails takes the focus.
            const values = valuesOf(body, fields);
            const failures = [];
            for (const field of fields) {
                touched.add(field.spec.name);
                const message = messageOf(field, values);
                showMessage(field.element, message);
                if (message !== null) failures.push({ field: field, message: message });
            }
            showSummary(failures);
            if (failures.length > 0) {
                const first = controlsOf(failures[0].field.element)[0];
                if (first) first.focus();
                setState(container, "error");
                return;
            }
            if (body.hasAttribute("data-ln-form-preview") || !body.getAttribute("action")) return;

            // The values go as JSON, or as the payload part of a multipart post when files go with them.
            const trap = body.querySelector("input[name='ln-trap']");
            const payload = {
                values: values,
                version: body.dataset.lnFormVersion || null,
                hash: body.dataset.lnFormHash || null,
                page: window.location.href,
                elapsed: Date.now() - shownAt,
                trap: trap ? trap.value : "",
                captcha: captchaFrame
                    ? captchaToken
                    : captchaWidget !== null && window.turnstile ? window.turnstile.getResponse(captchaWidget) || null : null
            };

            // What the receiver gave the form to keep goes back to it as it was given.
            if (body.dataset.lnFormReceiverState) payload.receiverState = body.dataset.lnFormReceiverState;
            const uploads = fields.map(field => uploadOf(field.element, field.spec)).filter(upload => upload !== null);
            let request;
            if (uploads.length > 0) {
                const data = new FormData();
                data.append("payload", JSON.stringify(payload));
                for (const upload of uploads) data.append(upload.fieldName, upload.file, upload.fileName);
                request = { method: "POST", mode: "cors", body: data, headers: { Accept: "application/json" } };
            } else
                request = { method: "POST", mode: "cors", body: JSON.stringify(payload), headers: { "Content-Type": "application/json", Accept: "application/json" } };

            setState(container, "submitting");
            if (button) button.disabled = true;
            fetch(body.getAttribute("action"), request)
                .then(response => response.json().catch(() => null))
                .then(reply => {
                    if (!reply) throw new Error("The reply could not be read.");
                    if (reply.accepted) {
                        if (keepDraft) clearDraft(body);
                        if (reply.redirect && /^https?:\/\//i.test(reply.redirect)) {
                            window.location.assign(reply.redirect);
                            return;
                        }
                        const redirect = body.dataset.lnFormRedirect;
                        if (redirect && isSafeRedirect(redirect)) {
                            window.location.assign(redirect);
                            return;
                        }
                        // The receiver draws the form's success message itself, with the answers filled in, and the one-line message
                        // stands in when it sends none.
                        if (submitted) {
                            if (typeof reply.successHtml === "string" && reply.successHtml.trim() !== "") {
                                submitted.innerHTML = reply.successHtml;
                                submitted.setAttribute("data-ln-form-success", "");
                            } else
                                submitted.textContent = reply.message || body.dataset.lnFormSubmittedMessage || submitted.textContent;
                            submitted.hidden = false;
                        }
                        body.hidden = true;
                        setState(container, "submitted");
                        if (submitted) submitted.focus();
                        return;
                    }
                    // The server's messages take the same places as the page's own.
                    const failures = [];
                    const general = [];
                    for (const error of reply.errors || []) {
                        const field = error.field ? byName.get(error.field) : null;
                        if (field) {
                            showMessage(field.element, error.message);
                            failures.push({ field: field, message: error.message });
                        } else
                            general.push(error.message);
                    }
                    if (reply.message) general.push(reply.message);
                    showSummary(failures);
                    showFormError(general.join(" "));
                    setState(container, "error");
                    if (failures.length > 0) {
                        const first = controlsOf(failures[0].field.element)[0];
                        if (first) first.focus();
                    }
                })
                .catch(() => {
                    showFormError(body.dataset.lnFormFailedMessage || "The form could not be sent.");
                    setState(container, "error");
                })
                .finally(() => {
                    if (button) button.disabled = false;
                    if (container.getAttribute("data-ln-form-state") === "submitted") return;
                    // A token is good for one submission, so a form that was not accepted asks for a new one.
                    if (captchaFrame) {
                        captchaToken = null;
                        captchaFrame.src = frameAddress.href;
                    } else if (captchaWidget !== null && window.turnstile)
                        window.turnstile.reset(captchaWidget);
                });
        });
        setState(container, "ready");
    }

    function attach(root) {
        root = root || document;
        const containers = Array.from(root.querySelectorAll("[data-ln-form]"));
        if (root.matches && root.matches("[data-ln-form]")) containers.unshift(root);
        for (const container of containers)
            if (!container.hasAttribute("data-ln-form-attached") && container.getAttribute("data-ln-form-mode") !== "view")
                attachForm(container);
    }

    if (document.readyState === "loading")
        document.addEventListener("DOMContentLoaded", function () { attach(document); }, { once: true });
    else
        attach(document);
})();

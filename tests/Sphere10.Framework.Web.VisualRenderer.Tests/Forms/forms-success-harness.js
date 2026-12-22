// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

// Runs the forms script in a page of three forms without fields, each with its success panel. Each is posted once and accepted: the
// first reply carries the success message the receiver drew, the second a one-line message, and the third nothing, so the form's own
// message stands. The results say what each panel shows and whether it holds markup. Only what the script touches of a page exists
// here. Arguments: the path of forms.js, the path to write the results to.
"use strict";
const fs = require("fs");
const [scriptPath, resultsPath] = process.argv.slice(2);
const replies = [];

// An element holds its attributes and its data, and finds the descendants it was given by the selectors the script asks with.
function createElement(attributes, dataset, descendants) {
    return {
        attributes: attributes,
        dataset: dataset,
        handlers: {},
        hidden: false,
        textContent: "",
        markup: null,
        set innerHTML(value) { this.markup = value; this.textContent = value.replace(/<[^>]*>/g, ""); },
        get innerHTML() { return this.markup; },
        hasAttribute(name) { return name in this.attributes; },
        getAttribute(name) { return name in this.attributes ? this.attributes[name] : null; },
        setAttribute(name, value) { this.attributes[name] = value; },
        querySelector(selector) { return descendants[selector] || null; },
        querySelectorAll() { return []; },
        addEventListener(type, handler) { this.handlers[type] = handler; },
        focus() { }
    };
}

// A form of the page, which is its container, its body that posts to the receiver and its success panel.
function createForm(data) {
    const submitted = createElement({}, {}, {});
    submitted.hidden = true;
    submitted.textContent = "Thank you.";
    const body = createElement({ action: "https://forms.example.com/api/forms/v1/enquiry/submissions" }, data, {});
    const container = createElement({}, {}, { "form.ln-form-body": body, "[data-ln-form-submitted]": submitted });
    return { container: container, body: body, submitted: submitted };
}

// Lets everything that is waiting on a promise run.
function settle() {
    return new Promise(resolve => setImmediate(resolve));
}

const forms = [createForm({}), createForm({}), createForm({ lnFormSubmittedMessage: "Your message is on its way." })];
globalThis.window = {
    location: { href: "https://customer.example.org/contact", search: "", pathname: "/contact", assign() { throw new Error("No form here redirects."); } },
    addEventListener() { }
};
globalThis.document = {
    readyState: "complete",
    referrer: "",
    querySelectorAll() { return forms.map(form => form.container); }
};
Object.defineProperty(globalThis, "fetch", {
    configurable: true,
    writable: true,
    value: () => Promise.resolve({ json: () => Promise.resolve(replies.shift()) })
});

// The script sets up the forms as it loads, since the page is complete.
require(scriptPath);

(async () => {
    await settle();
    const answers = [
        { accepted: true, message: "Sent", successHtml: "<h2>Thanks, Ada</h2><p>We will reply to <strong>ada@example.test</strong>.</p>" },
        { accepted: true, message: "Sent", successHtml: "  " },
        { accepted: true }
    ];
    for (let index = 0; index < forms.length; index++) {
        replies.push(answers[index]);
        forms[index].body.handlers.submit({ preventDefault() { } });
        await settle();
    }
    const results = forms.map(form => ({
        state: form.container.attributes["data-ln-form-state"],
        shown: !form.submitted.hidden,
        bodyHidden: form.body.hidden,
        markup: form.submitted.markup,
        text: form.submitted.textContent,
        success: form.submitted.hasAttribute("data-ln-form-success")
    }));
    fs.writeFileSync(resultsPath, JSON.stringify(results), "utf8");
})().catch(error => {
    console.error(error);
    process.exit(1);
});

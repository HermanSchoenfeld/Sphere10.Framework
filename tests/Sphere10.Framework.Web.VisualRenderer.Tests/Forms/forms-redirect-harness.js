// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

// Runs the forms script in a page of forms without fields, each naming another address to send the visitor to after an accepted
// submission. Each is posted once and accepted with a reply that names no address, so the form's own address decides. The results say,
// for each address, where the script sent the visitor, or null when it stayed on the page. Only what the script touches of a page exists
// here. Arguments: the path of forms.js, the path to write the results to.
"use strict";
const fs = require("fs");
const [scriptPath, resultsPath] = process.argv.slice(2);
const redirects = [
    "https://example.org/thanks",
    "HTTP://EXAMPLE.ORG/THANKS",
    "/thanks",
    "/",
    "//attacker.example/thanks",
    "/\\attacker.example/thanks",
    "/\t/attacker.example/thanks",
    "/\n/attacker.example/thanks",
    "javascript:alert(1)",
    "thanks"
];
let sentTo = null;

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

// A form of the page, which is its container, its body that posts to the receiver with the address to go to, and its success panel.
function createForm(redirect) {
    const submitted = createElement({}, {}, {});
    submitted.hidden = true;
    const body = createElement({ action: "https://forms.example.com/api/forms/v1/enquiry/submissions" }, { lnFormRedirect: redirect }, {});
    const container = createElement({}, {}, { "form.ln-form-body": body, "[data-ln-form-submitted]": submitted });
    return { container: container, body: body };
}

// Lets everything that is waiting on a promise run.
function settle() {
    return new Promise(resolve => setImmediate(resolve));
}

const forms = redirects.map(createForm);
globalThis.window = {
    location: { href: "https://customer.example.org/contact", search: "", pathname: "/contact", assign(address) { sentTo = address; } },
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
    value: () => Promise.resolve({ json: () => Promise.resolve({ accepted: true, message: "Sent" }) })
});

// The script sets up the forms as it loads, since the page is complete.
require(scriptPath);

(async () => {
    await settle();
    const results = [];
    for (let index = 0; index < forms.length; index++) {
        sentTo = null;
        forms[index].body.handlers.submit({ preventDefault() { } });
        await settle();
        results.push({ redirect: redirects[index], sentTo: sentTo });
    }
    fs.writeFileSync(resultsPath, JSON.stringify(results), "utf8");
})().catch(error => {
    console.error(error);
    process.exit(1);
});

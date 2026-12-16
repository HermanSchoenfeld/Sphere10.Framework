// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

// Runs the forms script in a page of two forms without fields. The first shows its captcha in a frame of the receiver, and the second
// shows the captcha itself. Only the first carries a text of its receiver. Each step tells the first form something and posts it, and the results say what each post carried as its
// captcha and how often the frame was loaded by then. Only what the script touches of a page exists here. Arguments: the path of
// forms.js, the path to write the results to.
"use strict";
const fs = require("fs");
const [scriptPath, resultsPath] = process.argv.slice(2);
const frameAddress = "https://forms.example.com/captcha?form=enquiry";
const frames = [];
const listeners = [];
const replies = [];
const posted = [];

// An element holds its attributes and its data, and finds the descendants it was given by the selectors the script asks with.
function createElement(attributes, dataset, descendants) {
    return {
        attributes: attributes,
        dataset: dataset,
        handlers: {},
        children: [],
        hidden: false,
        hasAttribute(name) { return name in this.attributes; },
        getAttribute(name) { return name in this.attributes ? this.attributes[name] : null; },
        setAttribute(name, value) { this.attributes[name] = value; },
        querySelector(selector) { return descendants[selector] || null; },
        querySelectorAll() { return []; },
        addEventListener(type, handler) { this.handlers[type] = handler; },
        replaceChildren(...children) { this.children = children; }
    };
}

// A form of the page, which is its container, its body that posts to the receiver and its captcha holder.
function createForm(captcha, data) {
    const holder = createElement({}, captcha, {});
    const body = createElement({ action: "https://forms.example.com/api/forms/v1/enquiry/submissions" }, data, {});
    const container = createElement({}, {}, { "form.ln-form-body": body, "[data-ln-form-captcha]": holder });
    return { container: container, body: body, holder: holder };
}

// Lets everything that is waiting on a promise run.
function settle() {
    return new Promise(resolve => setImmediate(resolve));
}

// Posts a form, answers it with a reply and gives the captcha the post carried.
async function post(form, reply) {
    replies.push(reply);
    form.body.handlers.submit({ preventDefault() { } });
    await settle();
    return posted[posted.length - 1].captcha;
}

// Sends the page a message, as a window does with postMessage.
function tell(source, origin, data) {
    for (const listener of listeners) listener({ source: source, origin: origin, data: data });
}

const framed = createForm({ frame: frameAddress, sitekey: "framed-key" }, { lnFormReceiverState: "AQ+/=.sealed" });
const inline = createForm({ sitekey: "inline-key" }, {});
const turnstile = {
    rendered: [],
    resets: [],
    render(holder, options) {
        this.rendered.push(options.sitekey);
        return "widget-" + this.rendered.length;
    },
    getResponse() { return "inline-token"; },
    reset(widget) { this.resets.push(widget); }
};
globalThis.window = {
    location: { href: "https://customer.example.org/contact", search: "", pathname: "/contact" },
    addEventListener(type, listener) { if (type === "message") listeners.push(listener); },
    turnstile: turnstile
};
globalThis.document = {
    readyState: "complete",
    referrer: "",
    querySelectorAll() { return [framed.container, inline.container]; },
    createElement() {
        const frame = { style: {}, contentWindow: {}, loads: [], set src(address) { this.loads.push(address); } };
        frames.push(frame);
        return frame;
    }
};
Object.defineProperty(globalThis, "fetch", {
    configurable: true,
    writable: true,
    value: (address, request) => {
        posted.push({ address: address, captcha: JSON.parse(request.body).captcha, payload: JSON.parse(request.body) });
        return Promise.resolve({ json: () => Promise.resolve(replies.shift()) });
    }
});

// The script sets up both forms as it loads, since the page is complete.
require(scriptPath);

(async () => {
    await settle();
    const frame = frames[0];
    const origin = new URL(frameAddress).origin;
    const refused = { accepted: false, message: "Refused" };
    const steps = [];
    const step = async (name, reply) => steps.push({ name: name, captcha: await post(framed, reply), loads: frame.loads.length });

    await step("nothing told", refused);
    tell({}, origin, { type: "ln-form-captcha", token: "from-another-window" });
    await step("told by another window", refused);
    tell(frame.contentWindow, "https://elsewhere.example.net", { type: "ln-form-captcha", token: "from-another-origin" });
    await step("told from another origin", refused);
    tell(frame.contentWindow, origin, { type: "something-else", token: "of-another-type" });
    tell(frame.contentWindow, origin, null);
    await step("told something else", refused);
    tell(frame.contentWindow, origin, { type: "ln-form-captcha", token: "token-1", height: 80 });
    await step("told a token", refused);
    await step("posted again", refused);
    tell(frame.contentWindow, origin, { type: "ln-form-captcha", token: "token-2" });
    tell(frame.contentWindow, origin, { type: "ln-form-captcha", token: "" });
    await step("told a token and then none", refused);
    tell(frame.contentWindow, origin, { type: "ln-form-captcha", token: "token-3" });
    await step("told a token before a failed post", null);
    tell(frame.contentWindow, origin, { type: "ln-form-captcha", token: "token-4" });
    await step("told a token that is accepted", { accepted: true });

    const results = {
        frameAddress: frame.loads[0],
        frames: frames.length,
        frameInHolder: framed.holder.children.length === 1 && framed.holder.children[0] === frame,
        frameHeight: frame.style.height || null,
        steps: steps,
        state: framed.container.attributes["data-ln-form-state"],
        inlineCaptcha: await post(inline, refused),
        rendered: turnstile.rendered,
        resets: turnstile.resets
    };
    results.framedState = posted[0].payload.receiverState;
    results.inlinePayload = Object.keys(posted[posted.length - 1].payload);
    fs.writeFileSync(resultsPath, JSON.stringify(results), "utf8");
})().catch(error => {
    console.error(error);
    process.exit(1);
});

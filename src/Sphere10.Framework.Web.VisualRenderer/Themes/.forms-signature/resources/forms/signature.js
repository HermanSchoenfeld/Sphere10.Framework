/* Sphere10 forms: the signature box.

   A page loads this script, beside the forms script, only when one of its forms asks for a signature. The visitor draws in the box as with a
   pen, with a mouse, a finger or a pen through pointer events, under a pen cursor and with a line as thick as a pen presses, or types a
   name, which is drawn in the box in place of strokes. A drawing is not yet a signature: Finish signs it. It locks the drawing, puts it, on
   white, as signature.png into the field's file input and the moment, in ISO 8601 UTC, into the field's hidden value, and shows the moment
   under the box in the visitor's own time and zone. Redo empties the box, finished or not, to start again. The
   forms script then checks and posts the field as it does any attachment: the drawing as the field's file of a multipart post, and the
   moment as the field's value. A box that is not finished leaves both empty. A drawing that is not finished is the field's error, "Press
   Finish to sign, or Redo to clear", which stops the form whether the box is required or not, so that no drawing is dropped unseen; Redo back to an empty
   box clears it, and an empty box is then what any attachment is, required or not.

   A box found in the page when the script runs, or added to it later, is brought to life once. */
(function () {
    "use strict";
    if (typeof window === "undefined" || typeof document === "undefined" || window.Sphere10Signatures) return;

    const NotSigned = "Not signed. Draw with a mouse, a finger or a pen, or choose Type instead, then Finish.";
    const NotFinished = "Not finished. Choose Finish to sign, or Redo to start again.";
    const PressFinish = "Press Finish to sign, or Redo to clear";

    // The largest drawing the server reads (SignatureBox.MaxWidth and MaxHeight), which the canvas never passes.
    const MaxWidth = 2048, MaxHeight = 1024;

    // Only a pen says truly how hard it presses: a mouse reports half while a button is down, and a finger reports what its device makes of
    // it, which on some phones is always the most. So a mouse and a finger draw the line at its plain width, as a pen pressing half does, and
    // a pen's line follows its pressure between Thinnest and Thickest times the plain width, easing towards it so that it never jumps.
    const PlainPressure = 0.5, Thinnest = 0.45, Thickest = 1.75, Easing = 0.35;

    // The state of each box: the strokes, each a list of points [x, y, width] with x and y fractions of the box's width and height, so that
    // they keep their shape when the box is resized, and the width a factor of the plain line; a typed name; and the moment it was finished.
    const pads = new WeakMap();

    function attachAll(root) {
        if (root.matches && root.matches("[data-ln-form-pad]")) attach(root);
        if (root.querySelectorAll) root.querySelectorAll("[data-ln-form-pad]").forEach(attach);
    }

    function attach(holder) {
        const field = holder.closest("[data-ln-form-field]") || holder.parentElement;
        const canvas = holder.querySelector("canvas");
        const file = holder.querySelector("[data-ln-form-pad-file]");
        const moment = holder.querySelector("[data-ln-form-pad-moment]");
        if (!canvas || !file || !moment || pads.has(holder)) return;
        const pad = { strokes: [], typedName: "", finishedAt: null };
        pads.set(holder, pad);
        const context = canvas.getContext("2d");
        const typed = field.querySelector("[data-ln-form-pad-typed]");
        const typeButton = field.querySelector("[data-ln-form-pad-type]");
        const redo = field.querySelector("[data-ln-form-pad-redo]");
        const finish = field.querySelector("[data-ln-form-pad-finish]");
        const signedAt = field.querySelector("[data-ln-form-pad-signed]");
        const status = holder.querySelector("[data-ln-form-pad-status]");
        let current = null;
        let pointer = null;

        function isDrawn() {
            return pad.strokes.length > 0 || pad.typedName !== "";
        }

        function isFinished() {
            return pad.finishedAt !== null;
        }

        // The moment belongs to a finished drawing. The forms script fills an empty hidden value from the page's query, so a box that is not
        // finished empties it again before the form reads its values.
        function keepMomentWithSignature() {
            if (!isFinished()) moment.value = "";
        }
        keepMomentWithSignature();
        const form = holder.closest("form");
        if (form)
            for (const name of ["submit", "click", "focusout", "change", "input"])
                form.addEventListener(name, keepMomentWithSignature, true);

        // The canvas has as many pixels as the screen shows, up to twice the box's size and never more than the server reads, so the strokes
        // stay sharp. A finished drawing keeps the file it was signed with.
        function fit() {
            const width = holder.clientWidth, height = holder.clientHeight;
            if (width === 0 || height === 0) return;
            const ratio = Math.min(window.devicePixelRatio || 1, 2, MaxWidth / width, MaxHeight / height);
            const pixelWidth = Math.round(width * ratio), pixelHeight = Math.round(height * ratio);
            if (canvas.width === pixelWidth && canvas.height === pixelHeight) return;
            canvas.width = pixelWidth;
            canvas.height = pixelHeight;
            draw();
        }

        function plainWidth() {
            return Math.max(1.5, canvas.width / 260);
        }

        function ink() {
            context.lineCap = "round";
            context.lineJoin = "round";
            context.strokeStyle = context.fillStyle = "#111";
        }

        // Draws the piece of a stroke at one of its points. A stroke runs through the midpoints of its points, curving at each point, so
        // that it is smooth however fast the pointer moved: the first piece runs from the first point to the first midpoint, each piece
        // after it curves through its point from the midpoint before to the midpoint after, and the last piece runs on to the last point. A
        // stroke of one point is a dot.
        function drawPiece(stroke, index) {
            const width = canvas.width, height = canvas.height;
            const point = stroke[index];
            const at = p => [p[0] * width, p[1] * height];
            const between = (a, b) => [(a[0] + b[0]) / 2 * width, (a[1] + b[1]) / 2 * height];
            if (stroke.length === 1) {
                const [x, y] = at(point);
                context.beginPath();
                context.arc(x, y, plainWidth() * point[2] / 2, 0, Math.PI * 2);
                context.fill();
                return;
            }
            context.lineWidth = plainWidth() * point[2];
            context.beginPath();
            if (index === 0) {
                context.moveTo(...at(point));
                context.lineTo(...between(point, stroke[1]));
            } else if (index < stroke.length - 1) {
                context.moveTo(...between(stroke[index - 1], point));
                context.quadraticCurveTo(...at(point), ...between(point, stroke[index + 1]));
            } else {
                context.moveTo(...between(stroke[index - 1], point));
                context.lineTo(...at(point));
            }
            context.stroke();
        }

        function drawStroke(stroke) {
            for (let i = 0; i < stroke.length; i++) drawPiece(stroke, i);
        }

        function draw() {
            const width = canvas.width, height = canvas.height;
            context.clearRect(0, 0, width, height);
            ink();
            for (const stroke of pad.strokes) drawStroke(stroke);
            if (pad.typedName !== "") {
                context.font = "italic " + Math.round(height * 0.4) + "px 'Segoe Script', 'Brush Script MT', 'Snell Roundhand', cursive";
                context.textAlign = "center";
                context.textBaseline = "alphabetic";
                context.fillText(pad.typedName, width / 2, height * 0.7, width * 0.88);
            }
        }

        // The moment as the visitor reads it, in their own language, time and zone, such as 26 Dec 2026, 09:41:07 am AEDT.
        function readable(date) {
            try {
                return new Intl.DateTimeFormat(undefined, {
                    year: "numeric", month: "short", day: "numeric", hour: "2-digit", minute: "2-digit", second: "2-digit", timeZoneName: "short"
                }).format(date);
            } catch (error) {
                return date.toString();
            }
        }

        // Shows the box's state: its classes, the words a screen reader hears, the line under it, and which of its actions can be taken. A
        // finished box is locked until Redo, so Finish and Type instead are off and the typed name, drawn in the box, is put away, which takes
        // them out of the keyboard's way.
        function show() {
            holder.classList.toggle("ln-form-signature-drawn", isDrawn());
            holder.classList.toggle("ln-form-signature-signed", isFinished());
            if (finish) finish.disabled = !isDrawn() || isFinished();
            if (typeButton) typeButton.disabled = isFinished();
            if (typed) {
                typed.readOnly = isFinished();
                if (isFinished() && !typed.hidden) {
                    typed.hidden = true;
                    if (typeButton) typeButton.setAttribute("aria-expanded", "false");
                }
            }
            if (signedAt) {
                signedAt.textContent = "";
                if (isFinished()) {
                    const time = document.createElement("time");
                    time.dateTime = pad.finishedAt.toISOString();
                    time.textContent = readable(pad.finishedAt);
                    signedAt.append("Signed at ", time);
                }
                signedAt.hidden = !isFinished();
            }
            if (status)
                status.textContent = isFinished() ? "Signed at " + readable(pad.finishedAt) + "." : isDrawn() ? NotFinished : NotSigned;
            // The forms script reads a drawing that is not finished as the field's error.
            if (field.hasAttribute("data-ln-form-field")) {
                if (isDrawn() && !isFinished()) field.setAttribute("data-ln-form-incomplete", PressFinish);
                else field.removeAttribute("data-ln-form-incomplete");
            }
        }

        // A field that shows its message is checked again as soon as the drawing changes, so that it says at once what it needs now, as any
        // field does once its message shows. One that shows none speaks when the visitor leaves it or sends the form.
        function recheckIfShown() {
            if (file.classList.contains("is-invalid")) file.dispatchEvent(new Event("change", { bubbles: true }));
        }

        // Finish signs: the drawing goes into the file input and the moment into the hidden value, and the forms script hears of it as it
        // hears of a chosen file.
        function finishDrawing() {
            if (!isDrawn() || isFinished()) return;
            current = null;
            pointer = null;
            draw();
            const transfer = new DataTransfer();
            transfer.items.add(new File([pngOf(canvas)], "signature.png", { type: "image/png" }));
            file.files = transfer.files;
            pad.finishedAt = new Date();
            moment.value = pad.finishedAt.toISOString();
            show();
            file.dispatchEvent(new Event("change", { bubbles: true }));
            holder.focus();
        }

        // Redo empties the box, finished or not, fits the canvas to the box afresh and puts the focus in it to start again.
        function redoDrawing() {
            pad.strokes = [];
            pad.typedName = "";
            pad.finishedAt = null;
            current = null;
            pointer = null;
            if (typed) typed.value = "";
            file.value = "";
            moment.value = "";
            canvas.width = canvas.height = 0;
            fit();
            draw();
            show();
            file.dispatchEvent(new Event("change", { bubbles: true }));
            holder.focus();
        }

        function pointOf(event, previous) {
            const box = canvas.getBoundingClientRect();
            const pressure = event.pointerType === "pen" && event.pressure > 0 ? event.pressure : PlainPressure;
            const factor = pressure <= PlainPressure
                ? Thinnest + (1 - Thinnest) * pressure / PlainPressure
                : 1 + (Thickest - 1) * (pressure - PlainPressure) / (1 - PlainPressure);
            return [
                Math.min(1, Math.max(0, (event.clientX - box.left) / box.width)),
                Math.min(1, Math.max(0, (event.clientY - box.top) / box.height)),
                previous ? previous[2] + (factor - previous[2]) * Easing : factor
            ];
        }

        // One pointer draws at a time: a second finger that touches the box while the first draws is not a stroke. A finished box draws
        // nothing until Redo.
        canvas.addEventListener("pointerdown", event => {
            if (current || isFinished() || (event.pointerType === "mouse" && event.button !== 0)) return;
            event.preventDefault();
            if (canvas.setPointerCapture) canvas.setPointerCapture(event.pointerId);
            pointer = event.pointerId;
            // A drawing replaces a typed name.
            if (pad.typedName !== "") {
                pad.typedName = "";
                if (typed) typed.value = "";
                draw();
            }
            current = [pointOf(event, null)];
            pad.strokes.push(current);
            ink();
            drawPiece(current, 0);
        });
        canvas.addEventListener("pointermove", event => {
            if (!current || event.pointerId !== pointer) return;
            event.preventDefault();
            const from = current.length;
            const coalesced = typeof event.getCoalescedEvents === "function" ? event.getCoalescedEvents() : [];
            for (const each of coalesced.length > 0 ? coalesced : [event]) current.push(pointOf(each, current[current.length - 1]));
            // The pieces up to the point before the last are drawn; the last waits for the point after it, or for the stroke's end.
            ink();
            for (let i = Math.max(0, from - 1); i < current.length - 1; i++) drawPiece(current, i);
        });
        function endStroke(event) {
            if (!current || event.pointerId !== pointer) return;
            if (current.length > 1) {
                ink();
                drawPiece(current, current.length - 1);
            }
            current = null;
            pointer = null;
            show();
            recheckIfShown();
        }
        canvas.addEventListener("pointerup", endStroke);
        canvas.addEventListener("pointercancel", endStroke);
        canvas.addEventListener("lostpointercapture", endStroke);

        // A touch that draws is only a stroke: no scroll, zoom or fling comes of it, which would otherwise swallow the tap on Finish after it.
        for (const name of ["touchstart", "touchmove"])
            canvas.addEventListener(name, event => {
                if (event.cancelable) event.preventDefault();
            }, { passive: false });

        if (redo) redo.addEventListener("click", redoDrawing);
        if (finish) finish.addEventListener("click", finishDrawing);

        // A visitor who cannot draw types a name, which is drawn in the box in place of strokes, and Enter in the name finishes it, unless
        // it only chooses what an input method is composing. Enter or Space in the box opens it too.
        function toggleTyped() {
            if (isFinished()) return;
            typed.hidden = !typed.hidden;
            typeButton.setAttribute("aria-expanded", typed.hidden ? "false" : "true");
            if (!typed.hidden) typed.focus();
        }
        if (typeButton && typed) {
            typeButton.addEventListener("click", toggleTyped);
            holder.addEventListener("keydown", event => {
                if (event.target !== holder || (event.key !== "Enter" && event.key !== " ") || isFinished()) return;
                event.preventDefault();
                if (typed.hidden) toggleTyped();
                else typed.focus();
            });
            typed.addEventListener("input", event => {
                event.stopPropagation();
                if (isFinished()) return;
                pad.strokes = [];
                pad.typedName = typed.value.trim();
                draw();
                show();
                recheckIfShown();
            });
            typed.addEventListener("change", event => event.stopPropagation());
            typed.addEventListener("keydown", event => {
                if (event.key !== "Enter" || event.isComposing || event.keyCode === 229) return;
                event.preventDefault();
                event.stopPropagation();
                finishDrawing();
            });
        }

        // The forms script marks the field's controls and focuses the first of them, which is the file input out of sight, so the box shows the
        // mark and takes the focus.
        function mirror() {
            const invalid = file.classList.contains("is-invalid");
            holder.classList.toggle("is-invalid", invalid);
            if (invalid) holder.setAttribute("aria-invalid", "true");
            else holder.removeAttribute("aria-invalid");
        }
        new MutationObserver(mirror).observe(file, { attributes: true, attributeFilter: ["class"] });
        file.addEventListener("focus", () => holder.focus());

        if (typeof ResizeObserver === "function") new ResizeObserver(fit).observe(holder);
        else window.addEventListener("resize", fit);
        fit();
        show();
    }

    // The drawing as a PNG file, on white as the box shows it.
    function pngOf(canvas) {
        const copy = document.createElement("canvas");
        copy.width = canvas.width;
        copy.height = canvas.height;
        const context = copy.getContext("2d");
        context.fillStyle = "#fff";
        context.fillRect(0, 0, copy.width, copy.height);
        context.drawImage(canvas, 0, 0);
        const address = copy.toDataURL("image/png");
        const text = atob(address.substring(address.indexOf(",") + 1));
        const bytes = new Uint8Array(text.length);
        for (let i = 0; i < text.length; i++) bytes[i] = text.charCodeAt(i);
        return new Blob([bytes], { type: "image/png" });
    }

    window.Sphere10Signatures = { attach: attachAll };
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", () => attachAll(document));
    else attachAll(document);
    new MutationObserver(records => {
        for (const record of records)
            for (const node of record.addedNodes)
                if (node.nodeType === 1) attachAll(node);
    }).observe(document.documentElement, { childList: true, subtree: true });
})();

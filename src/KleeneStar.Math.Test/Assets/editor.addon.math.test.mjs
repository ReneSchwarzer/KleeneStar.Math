import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { runInNewContext } from "node:vm";

// the page is the core's, whose repository lies in the workspace folder KleeneStar beside this one
import { load } from "../../../../KleeneStar/KleeneStar.Core/src/KleeneStar.Core.Test/Assets/editor.addon.stub.mjs";

const asset = (name) => readFileSync(new URL("../../KleeneStar.Math/Assets/" + name, import.meta.url), "utf8");
const KATEX = asset("katex/katex.min.js");
const FOLDER = "/kleenestar/kleenestar.math/assets";
const SCRIPTS = ["i18n/en.js", "i18n/de.js", "kleenestar.math.library.js", "kleenestar.math.palette.js", "kleenestar.math.field.js", "editor/addons/math.js", "editor/plugins/math.js"];
const settle = async () => {
    // as many turns as the files that follow each other, with room to spare
    for (let i = 0; i < 20; i++) await new Promise((resolve) => setTimeout(resolve, 0));
};

// what the elements of the stub lack
const node = Object.getPrototypeOf(Object.getPrototypeOf(load().element("a")));

Object.defineProperty(node, "textContent", { ...Object.getOwnPropertyDescriptor(node, "textContent"), set(text) { this.replaceChildren(text); } });
Object.defineProperty(node, "id", { get() { return this.attributes.id ?? ""; }, set(id) { this.attributes.id = id; } });
node.prepend = function (child) {
    if (child.parentElement) child.remove();
    child.parentElement = this;
    this.childNodes.unshift(child);
};

/** The tabs of the framework, reduced to what the plugin uses of them. */
class TabCtrl {
    constructor(element) { this._element = element; this.active = element.children[0].attributes.id; }
    selectTab(id) {
        if (id === this.active) return;
        this.active = id;
        this._element.listeners.tab?.({ detail: { tabId: id } });
    }
}

/**
 * The editing field, reduced to what the plugin uses of it.
 */
function mathfield(page) {
    return class {
        constructor() {
            const input = page.element("math-field");

            Object.assign(input, {
                value: "", mode: "math", commands: [], keybindings: [{ key: "[Escape]", ifMode: "math" }, { key: "[Escape]", ifMode: "latex" }, { key: "[Tab]", ifMode: "math" }],
                setValue(text) { this.value = text; },
                insert(text) { this.value += text.replace(/#[@?]/g, "\\placeholder{}"); },
                executeCommand(command) { this.commands.push([command].flat()[0]); }
            });
            page.input = input;

            return input;
        }
    };
}

/**
 * Loads the scripts into a page.
 * @param {object} options - The language, whether KaTeX is there from the start, the files that cannot be loaded, and what the browser remembers.
 */
function open({ language = "en", ready = true, broken = [], stored = {} } = {}) {
    const page = load({ language });
    const { element } = page;
    const asked = [], texts = new Map(), missing = new Set(), addons = {}, controllers = {}, plugins = {};
    const head = element("head"), body = element("body");
    const context = {
        console, Map, Promise, URL,
        webexpress: {
            webui: {
                Ctrl: class { constructor(x) { this._element = x; } },
                Controller: { instanceMap: new Map(), registerClass: (name, type) => { controllers[name] = type; } },
                TabCtrl,
                Event: { SELECTED_TAB_EVENT: "tab" },
                LocalStorage: { getItem: (key) => stored[key] ?? null, setItem: (key, value) => { stored[key] = value; } },
                EditorAddOns: { register: (name, definition) => { addons[name] = { id: name, ...definition }; }, get: (name) => addons[name] },
                EditorPlugins: { register: (name, position, definition) => { plugins[name] = definition; } },
                EditorModel: {
                    node: (type, children, attrs) => ({ type, children, attrs }),
                    block: (doc) => doc,
                    activeMarks: (state) => state.marks ?? {},
                    // every letter and every formula takes one position
                    slice: (children, from, to) => children.flatMap((x) => x.type === "text" ? [...x.text].map((text) => ({ type: "text", text })) : [x]).slice(from, to)
                },
                IconSet: { resolve: (name) => "icon-" + name },
                I18N: {
                    register: (lang, plugin, entries) => lang === language && Object.entries(entries).forEach(([key, value]) => texts.set(plugin + ":" + key, value)),
                    translate: (key) => {
                        if (key.startsWith("kleenestar.") && !texts.has(key)) missing.add(key);

                        return texts.get(key) ?? key;
                    }
                }
            }
        },
        kleenestar: {
            core: {
                EditorAddons: {
                    category: "KleeneStar",
                    el: (tag, attributes, ...children) => element(tag, Object.fromEntries(Object.entries(attributes).filter(([, x]) => x !== null && x !== undefined)), ...children.filter((x) => x !== null && x !== undefined)),
                    note: (text) => element("span", { class: "ks-addon-quiet" }, text),
                    endpoint: (name) => name === "kleenestar.math.assets" ? FOLDER : null
                }
            }
        },
        document: { body, documentElement: { lang: language }, activeElement: body, querySelector: () => head, createElement: (tag) => element(tag) }
    };

    context.window = context;
    context.requestAnimationFrame = (action) => action();

    const append = head.appendChild.bind(head);

    head.appendChild = (x) => {
        const address = x.attributes.src ?? x.attributes.href;

        append(x);
        asked.push(address);
        setTimeout(() => {
            if (broken.some((name) => address.endsWith(name))) {
                x.listeners.error();
                return;
            }

            if (address.endsWith("katex.min.js")) runInNewContext(KATEX, context);
            if (address.endsWith("mathlive.min.js")) context.MathLive = { MathfieldElement: mathfield(page) };

            x.listeners.load();
        }, 0);

        return x;
    };

    if (ready) runInNewContext(KATEX, context);

    SCRIPTS.forEach((name) => runInNewContext(asset("js/" + name), context, { filename: name }));

    // the tabs of a field
    const tabs = (field) => context.webexpress.webui.Controller.instanceMap.get(field.querySelector(".ks-math-views"));

    return Object.assign(page, { tabs, stored, context, math: context.kleenestar.math, asked, texts, missing, addons, controllers, plugins, head, body, broken });
}

/**
 * An editor with a single line, as far as the plugin looks at it.
 */
function writing(children, selection, { type = "p", disabled = false, marks = {}, code = false } = {}) {
    const length = children.reduce((sum, x) => sum + (x.type === "text" ? x.text.length : 1), 0);
    const dispatched = [], opened = [];
    const addons = { _openContentForNode: (_, frame) => opened.push(frame) };

    return { dispatched, opened, disabled, selection, _addonPlugin: addons, _codeSelection: () => code, dispatch: (action) => dispatched.push(action), _state: { marks, doc: { node: { type, children }, start: 0, end: length + 1 } } };
}

const line = (text) => [{ type: "text", text }];
const at = (position) => ({ anchor: position, focus: position });
// objects from the page have another prototype than those of the test
const plain = (value) => JSON.parse(JSON.stringify(value));

test("every symbol has a name in both languages and can be drawn", () => {
    for (const language of ["en", "de"]) {
        const { math, missing, texts } = open({ language });
        const { GROUPS, BRACKETS } = math.Palette;

        for (const group of GROUPS) {
            math.Library.draw(group.sample, false);
            assert.ok(texts.has("kleenestar.math:group." + group.id), group.id);

            const entries = math.Palette.entries(group);

            assert.equal(new Set(entries.map((x) => x.name)).size, entries.length, group.id);

            for (const entry of entries) {
                assert.match(math.Library.draw(entry.show, false), /class="katex"/, entry.name);
                // what is inserted can be shown before its places are filled in
                math.Library.draw(entry.insert.replace(/#[@?]/g, "\\placeholder{}").replace(/^\^/, "{}^"), true);
            }
        }

        for (const [name, text, show] of BRACKETS) {
            assert.ok(texts.has("kleenestar.math:field." + text), text);
            math.Library.draw(show, false);
            math.Library.draw(math.Palette.matrix(name, 2, 3).replaceAll("#?", "x"), true);
        }

        assert.deepEqual([...missing], []);
    }
});

test("the search knows names and commands", () => {
    const names = (page, term) => plain(page.math.Palette.find(term).map((x) => x.name));
    const german = open({ language: "de" }), english = open();

    assert.deepEqual(names(german, "wurzel").slice(0, 2), ["Quadratwurzel", "n-te Wurzel"]);
    assert.equal(names(german, "größer")[0], "Größer");
    assert.equal(names(german, "pfeil rechts")[0], "Pfeil nach rechts, gegen");
    assert.equal(names(english, "\\int")[0], "Integral sign");
    assert.equal(names(english, "ALPHA")[0], "alpha");
    assert.deepEqual(names(english, "  "), []);
    assert.deepEqual(names(english, "no such thing"), []);
    assert.equal(english.math.Palette.matrix("bmatrix", 2, 3), "\\begin{bmatrix}#?&#?&#?\\\\#?&#?&#?\\end{bmatrix}");
});

test("a formula is drawn, and shown as it was written when it cannot be", () => {
    const { addons, controllers, missing } = open();
    const draw = (name, data) => {
        const element = addons[name].build(data);

        new controllers["wx-kleenestar-addon-math"](element);

        return element;
    };
    const block = draw("ks-math", { latex: " \\frac{a}{b} ", align: "right", tag: " 3 " });
    const [body, number] = block.children;

    assert.equal(block.tag, "div");
    assert.deepEqual([block.dataset.latex, block.dataset.align, number.textContent], ["\\frac{a}{b}", "right", "(3)"]);
    assert.match(body.innerHTML, /katex-display/);
    // somebody who cannot see it has it read out
    assert.match(body.innerHTML, /<math/);

    const inline = draw("ks-math-inline", { latex: "x^2" });

    assert.equal(inline.tag, "span");
    assert.doesNotMatch(inline.children[0].innerHTML, /katex-display/);

    const faulty = draw("ks-math-inline", { latex: "\\frac{" });

    assert.ok(faulty.classes.includes("ks-math-faulty"));
    assert.equal(faulty.textContent, "\\frac{");
    assert.ok(faulty.attributes.title);

    // a setting nobody offers
    assert.equal(addons["ks-math"].build({ latex: "x", align: "top" }).dataset.align, "center");

    // the formula has a size, the number beside it keeps that of the text
    for (const [size, shown] of [["150", "150%"], ["50", "50%"], ["300", "300%"], ["100", undefined], [undefined, undefined], ["", undefined], ["49", undefined], ["310", undefined], ["1e2", undefined], ["12px", undefined]]) {
        const [formula, tag] = addons["ks-math"].build({ latex: "x", size, tag: "1" }).children;

        assert.deepEqual([formula.style.fontSize, tag.style.fontSize], [shown, undefined], String(size));
    }

    assert.ok(addons["ks-math"].build({ latex: "", size: "150" }).querySelector(".ks-addon-quiet"));

    const empty = addons["ks-math"].build({ latex: "  " });

    assert.ok(!empty.classes.includes("wx-kleenestar-addon-math"));
    assert.ok(empty.querySelector(".ks-addon-quiet"));
    assert.ok(addons["ks-math-inline"].build(undefined).querySelector(".ks-addon-quiet"));
    assert.deepEqual([...missing], []);
});

test("the pen opens the formula, the gear its options", () => {
    const { addons, texts, missing } = open({ language: "de" });
    const parts = (name) => [true, false].map((isContent) => plain(addons[name].properties.filter((x) => !!x.content === isContent).map((x) => x.name)));

    assert.deepEqual(parts("ks-math"), [["latex"], ["align", "size", "tag"]]);
    // within the text a formula follows it, so there is nothing to set
    assert.deepEqual(parts("ks-math-inline"), [["latex"], []]);

    for (const option of addons["ks-math"].properties.filter((x) => !x.content)) {
        assert.ok([...texts.values()].includes(option.label), option.name);
    }

    assert.deepEqual([...missing], []);
});

test("a formula brings no markup, address or style of its own", () => {
    const { math } = open();

    for (const latex of ["\\href{javascript:alert(1)}{x}", "\\url{https://example.com}", "\\includegraphics{https://example.com/a.png}", "\\htmlStyle{position:fixed}{x}", "\\htmlData{wx-action=x}{x}", "\\text{<img src=x onerror=alert(1)>}"]) {
        let html = "";

        try {
            html = math.Library.draw(latex, true);
        } catch {
            // refused
        }

        // within a tag; what is between them is text
        assert.doesNotMatch(html, /<(?:a|img)\b|<[^>]*(?:href=|src=|data-|position:fixed)/, latex);
    }

    // one that calls itself ends
    assert.throws(() => math.Library.draw("\\def\\a{\\a\\a}\\a", true));
    // and one that defines something does so for itself only
    math.Library.draw("\\gdef\\mine{x}\\mine", true);
    assert.throws(() => math.Library.draw("\\mine", true));
});

test("the libraries are loaded once, when they are needed, and again after a failure", async () => {
    const page = open({ ready: false, broken: ["katex.min.js"] });
    const { addons, controllers, asked, math } = page;
    const draw = () => {
        const element = addons["ks-math"].build({ latex: "x" });

        new controllers["wx-kleenestar-addon-math"](element);

        return element;
    };

    assert.deepEqual(asked, []);

    const first = draw();

    await settle();
    assert.equal(first.textContent, "x");

    page.broken.length = 0;

    const [second, third] = [draw(), draw()];

    await settle();
    assert.match(second.children[0].innerHTML, /katex/);
    assert.match(third.children[0].innerHTML, /katex/);
    assert.deepEqual(asked, ["katex/katex.min.css", "katex/katex.min.js", "katex/katex.min.js"].map((x) => FOLDER + "/" + x));
    // who reads does not load what writes
    assert.ok(!page.context.MathLive);

    const type = await math.Library.loadEditor();

    assert.equal(asked.at(-1), FOLDER + "/mathlive/mathlive.min.js");
    assert.deepEqual([type.fontsDirectory, type.soundsDirectory, type.locale, type.decimalSeparator], [null, null, "en", "."]);
});

test("the formula and its LaTeX are the same at any time", async () => {
    const page = open({ language: "de" });
    const field = page.addons["ks-math"].properties[0].create("e-addon-properties-latex");

    field.value = "a^2";
    await settle();

    const { input, context } = page, source = field.querySelector("textarea"), message = field.querySelector(".ks-math-message");

    assert.deepEqual([input.id, input.value, source.value, field.value], ["e-addon-properties-latex", "a^2", "a^2", "a^2"]);
    assert.equal(context.MathLive.MathfieldElement.decimalSeparator, ",");
    assert.deepEqual(field.querySelectorAll(".ks-math-pane").map((x) => x.dataset.label), ["Formel", "LaTeX"]);

    // Escape closes the dialog
    input.listeners.mount();
    assert.deepEqual(input.keybindings.map((x) => x.key + x.ifMode), ["[Escape]latex", "[Tab]math"]);

    input.value = "\\differentialD x+\\exponentialE^{x}";
    input.listeners.input();
    assert.deepEqual([source.value, field.value], ["\\mathrm{d}x+\\mathrm{e}^{x}", "\\mathrm{d}x+\\mathrm{e}^{x}"]);

    source.value = "\\foo + 1";
    source.listeners.input();
    assert.deepEqual([input.value, field.value], ["\\foo + 1", "\\foo + 1"]);
    assert.match(message.textContent, /\\foo/);
    assert.ok(message.classes.includes("ks-math-faulty"));

    field.value = "";
    field.querySelectorAll(".ks-math-key")[0].listeners.click();
    assert.equal(field.value, "\\frac{\\placeholder{}}{\\placeholder{}}");
    assert.equal(message.textContent, page.texts.get("kleenestar.math:field.open"));
    assert.ok(!message.classes.includes("ks-math-faulty"));

    // a command still being typed is part of the formula
    input.mode = "latex";
    input.executeCommand = function () { this.mode = "math"; this.value = "\\alpha"; };
    assert.equal(field.value, "\\alpha");
    assert.deepEqual([...page.missing], []);
});

test("the formula and its LaTeX are tabs with one palette, and the last one opens again", async () => {
    const page = open();
    const field = page.addons["ks-math"].properties[0].create("id");

    field.value = "x";
    await settle();

    const [formula, latex] = field.querySelectorAll(".ks-math-pane"), source = field.querySelector("textarea"), preview = field.querySelector(".ks-math-preview");
    const key = () => field.querySelectorAll(".ks-math-key").find((x) => x.attributes["aria-label"] === "alpha").listeners.click();

    // the caret is in the formula, not in the search the dialog finds first
    assert.ok(page.input.focused);
    assert.ok(formula.querySelector(".ks-math-palette"));

    page.tabs(field).selectTab(latex.attributes.id);
    assert.ok(latex.querySelector(".ks-math-palette"));
    assert.equal(formula.querySelector(".ks-math-palette"), null);

    // what is picked goes where one writes
    Object.assign(source, { selectionStart: 1, selectionEnd: 1, setRangeText(text, start, end) { this.value = this.value.slice(0, start) + text + this.value.slice(end); } });
    field.querySelectorAll(".ks-math-tab").find((x) => x.textContent.endsWith("Greek")).listeners.click();
    key();
    assert.equal(field.value, "x\\alpha");

    // the last formula stays while the next one is being typed
    const drawn = preview.innerHTML;

    source.value = "x\\frac{";
    source.listeners.input();
    assert.match(drawn, /katex/);
    assert.equal(preview.innerHTML, drawn);
    assert.ok(preview.classes.includes("ks-math-outdated"));
    source.value = "";
    source.listeners.input();
    assert.deepEqual([preview.innerHTML, preview.classes.includes("ks-math-outdated")], ["", false]);

    // in another editor, whose ids differ
    const again = open({ stored: page.stored });
    const other = again.addons["ks-math"].properties[0].create("other");

    await settle();
    assert.ok(other.querySelectorAll(".ks-math-pane")[1].querySelector(".ks-math-palette"));
    assert.ok(other.querySelector("textarea").focused);
    assert.deepEqual([...again.missing], []);
});

test("Enter takes the formula over, and adds a row to a matrix", async () => {
    const page = open();
    const field = page.addons["ks-math"].properties[0].create("id");
    const save = page.element("button", { class: "save-prop" });
    let saved = 0;

    save.click = () => saved++;
    page.element("dialog", { class: "wx-prop-modal" }, field, save);
    await settle();

    const { input } = page;
    const press = (target, options = {}) => {
        const event = { key: "Enter", target, preventDefault() { this.stopped = true; }, stopPropagation() { }, ...options };

        field.listeners.keydown(event);

        return !!event.stopped;
    };

    // nothing to take over
    assert.ok(press(input));
    assert.equal(saved, 0);

    input.value = "x";
    input.listeners.input();
    assert.ok(press(input));
    assert.equal(saved, 1);

    input._mathfield = { model: { parentEnvironment: { environmentName: "pmatrix" } } };
    input.listeners["selection-change"]();

    const tools = field.querySelector(".ks-math-tools"), buttons = tools.querySelectorAll("button");

    assert.ok(!tools.hidden);
    assert.equal(buttons.length, 12);
    assert.equal(tools.querySelector("[aria-pressed=\"true\"]").attributes.title, "Parentheses");
    buttons[1].listeners.click();
    buttons[7].listeners.click();
    assert.deepEqual(input.commands, ["addRowAfter", "setEnvironment"]);

    assert.ok(press(input));
    assert.deepEqual([saved, input.commands.at(-1)], [1, "addRowAfter"]);
    assert.ok(press(input, { ctrlKey: true }));
    assert.equal(saved, 2);

    // a line of the LaTeX ends with Enter, a command as well
    const source = field.querySelector("textarea");

    assert.ok(!press(source));
    assert.ok(press(source, { ctrlKey: true }));
    input.mode = "latex";
    assert.ok(!press(input));

    input._mathfield = null;
    input.listeners["selection-change"]();
    assert.ok(tools.hidden);
});

test("without the editing field the LaTeX remains, with a preview", async () => {
    const { addons, missing, stored, tabs } = open({ broken: ["mathlive.min.js"] });
    const field = addons["ks-math-inline"].properties[0].create("id");

    field.value = "ab";
    await settle();

    const source = field.querySelector("textarea");

    Object.assign(source, {
        selectionStart: 0, selectionEnd: 2,
        setRangeText(text, start, end) { this.value = this.value.slice(0, start) + text + this.value.slice(end); },
        setSelectionRange(start) { this.caret = start; }
    });
    assert.equal(tabs(field).active, field.querySelectorAll(".ks-math-pane")[1].attributes.id);
    assert.equal(field.querySelector(".ks-math-stage").textContent, "The formula editor is not available. Write the formula as LaTeX.");
    // it was not the author who chose it
    assert.deepEqual(stored, {});
    assert.match(field.querySelector(".ks-math-preview").innerHTML, /katex/);

    // the selected text goes into the root, the caret to the place to fill in
    field.querySelectorAll(".ks-math-key").find((x) => x.attributes["aria-label"] === "nth root").listeners.click();
    assert.deepEqual([field.value, source.caret], ["\\sqrt[]{ab}", 6]);
    assert.deepEqual([...missing], []);
});

test("a formula is told from an amount of money", () => {
    const { Writing } = open().math;
    const read = (text) => { const found = Writing.read(text); return found && [found.latex, found.isBlock]; };

    for (const [text, expected] of [
        ["$x$", ["x", false]], ["$x^2$", ["x^2", false]], [" $\\alpha$ ", ["\\alpha", false]], ["\\(a+b\\)", ["a+b", false]], ["\\(ab\\)", ["ab", false]],
        ["$$E=mc^2$$", ["E=mc^2", true]], ["\\[ x \\]", ["x", true]], ["\\begin{pmatrix}1\\\\2\\end{pmatrix}", ["\\begin{pmatrix}1\\\\2\\end{pmatrix}", true]],
        ["\\begin{align*}a&=b\\end{align*}", ["\\begin{aligned}a&=b\\end{aligned}", true]], ["\\begin{equation}x\\end{equation}", ["x", true]],
        ["$10$", null], ["$5 und 7$", null], ["$ x^2$", null], ["$x^2 $", null], ["$a$ und $b$", null], ["Text", null], ["", null], ["$$", null], ["$$$$", null], [null, null],
        ["\\begin{a}x\\end{b}", null], ["$" + "x^2".repeat(5000) + "$", null]
    ]) {
        assert.deepEqual(read(text), expected, text);
    }
});

test("a formula between dollars becomes one as soon as it is complete", () => {
    const { plugins } = open();
    const type = (text, options) => {
        const editor = writing(line(text), at(text.length), options);

        plugins["ks-math"].onTransaction(editor, { type: "insertText", text: "$" });

        return plain(editor.dispatched.map((x) => [x.nodes[0].attrs.name, x.nodes[0].attrs.data.latex, x.selection.anchor, x.selection.focus, x.source]));
    };

    assert.deepEqual(type("Es gilt $x^2$"), [["ks-math-inline", "x^2", 8, 13, "shortcut"]]);
    assert.deepEqual(type("($a$"), [["ks-math-inline", "a", 1, 4, "shortcut"]]);
    assert.deepEqual(type("$$x^2$$"), [["ks-math", "x^2", 0, 7, "shortcut"]]);

    // the first of the two dollars at the end, an amount, a word, an escaped dollar
    for (const text of ["$$x^2$", "5$ und 7$", "US$a$", "\\$a$", "$"]) {
        assert.deepEqual(type(text), [], text);
    }

    assert.deepEqual(type("$x^2$", { type: "pre" }), []);
    assert.deepEqual(type("$x^2$", { marks: { code: true } }), []);

    // with text behind it a formula stays in its line
    const between = writing(line("$$x^2$$ folgt"), at(7));

    plugins["ks-math"].onTransaction(between, { type: "insertText", text: "$" });
    assert.equal(between.dispatched[0].nodes[0].attrs.name, "ks-math-inline");

    // what was undone is not done again
    const undone = writing(line("$x^2$"), at(5));

    plugins["ks-math"].onTransaction(undone, { type: "insertText", text: "$", source: "shortcut" });
    plugins["ks-math"].onTransaction(undone, { type: "delete" });
    assert.deepEqual(undone.dispatched, []);
});

test("a pasted formula becomes one, any other text does not", () => {
    const { plugins } = open();
    const paste = (text, editor) => [plugins["ks-math"].onTransfer(editor, { getData: (type) => type === "text/plain" ? text : "" }), ...editor.dispatched.map((x) => x.nodes[0].attrs.name)];

    assert.deepEqual(paste("\\[x^2\\]", writing([], at(0))), [true, "ks-math"]);
    assert.deepEqual(paste("\\[x^2\\]", writing(line("Also "), at(5))), [true, "ks-math-inline"]);
    assert.deepEqual(paste("$x^2$", writing([], at(0))), [true, "ks-math-inline"]);
    assert.deepEqual(paste("Es gilt $x^2$.", writing([], at(0))), [false]);
    assert.deepEqual(paste("$x^2$", writing(line("abc"), { anchor: 0, focus: 3 })), [false]);
    assert.deepEqual(paste("$x^2$", writing([], at(0), { type: "pre" })), [false]);
});

test("a double click opens a formula again, and the library alone offers new ones", () => {
    const { plugins, element, missing } = open();
    const formula = element("span", { class: "ks-math" }), frame = element("span", { "data-addon-id": "ks-math-inline" }, formula), other = element("span", {});
    const listeners = {};
    const surface = { contains: () => true };
    const editor = { ...writing([], at(0)), getEditorElement: () => surface, listen: (_, name, listener) => { listeners[name] = listener; } };

    plugins["ks-math"].init(editor);
    listeners.dblclick({ target: formula, preventDefault() { } });
    listeners.dblclick({ target: other, preventDefault() { } });
    assert.deepEqual(editor.opened, [frame]);

    editor.disabled = true;
    listeners.dblclick({ target: formula, preventDefault() { } });
    assert.equal(editor.opened.length, 1);

    // neither a button in the toolbar nor, for want of a registry here, an entry in the slash menu
    assert.equal(plugins["ks-math"].createToolbar, undefined);
    assert.deepEqual([...missing], []);
});

test("the editing field still has what the plugin relies on", () => {
    const library = asset("mathlive/mathlive.min.js");

    assert.match(library, /^\/\*\* MathLive 0\.112\.1/);

    // the way to the matrix around the caret, which is not part of its interface, and what is asked of it
    for (const name of ["_mathfield", "parentEnvironment", "environmentName", "addRowBefore", "addRowAfter", "removeRow", "addColumnBefore", "addColumnAfter", "removeColumn", "setEnvironment", "accept-all",
        "popoverPolicy", "environmentPopoverPolicy", "mathVirtualKeyboardPolicy", "selection-change", "--ML__static-fonts"]) {
        assert.ok(library.includes(name), name);
    }
});

var kleenestar = kleenestar || {};
kleenestar.math = kleenestar.math || {};

/**
 * The field of the dialog that holds a formula. One tab has the formula itself, written as it looks, the
 * other its LaTeX for those who would rather type that, with a preview; the palette serves the one that is
 * open. Both show the same formula at any time. Its value is the LaTeX, which is what the document stores.
 *
 * Without the editing field - an old browser, a file that did not arrive - the tab of the LaTeX remains.
 */
kleenestar.math.FormulaField = class {
    /**
     * How the arrow keys lead through a row of buttons.
     */
    static STEPS = { ArrowLeft: -1, ArrowRight: 1 };

    /**
     * Where the browser remembers the tab, so who writes LaTeX finds it open the next time. The tabs would
     * remember it by an id that differs from editor to editor.
     */
    static TAB_KEY = "kleenestar.math.field";

    /**
     * The commands that change the matrix around the caret: the command, the key of its text and its icon.
     */
    static MATRIX_COMMANDS = [
        ["addRowBefore", "row.above", "add-row-above"], ["addRowAfter", "row.below", "add-row-below"], ["removeRow", "row.delete", "table-row-delete"],
        ["addColumnBefore", "column.before", "add-column-above"], ["addColumnAfter", "column.after", "add-column-below"], ["removeColumn", "column.delete", "table-column-delete"]
    ];

    /**
     * Builds the field.
     * @param {string} id - The id the label of the setting points at.
     * @param {boolean} [display=true] - Whether the formula has a line of its own.
     * @returns {HTMLElement} The element, read and filled through its value.
     */
    static create(id, display = true) {
        return new this(id, display)._element;
    }

    /**
     * Returns the LaTeX everybody else understands: the editing field has commands of its own for upright
     * constants.
     * @param {string} latex - What the editing field says.
     * @returns {string} The LaTeX.
     */
    static portable(latex) {
        const { MACROS } = kleenestar.math.Library;

        return latex.replace(/\\(?:differentialD|capitalDifferentialD|exponentialE|imaginaryI|imaginaryJ)(?![a-zA-Z])\s*/g, (command) => MACROS[command.trim()]);
    }

    /**
     * Constructor
     * @param {string} id - The id the label of the setting points at.
     * @param {boolean} display - Whether the formula has a line of its own.
     */
    constructor(id, display) {
        const { el } = kleenestar.core.EditorAddons;

        this._id = id;
        this._display = display;
        this._value = "";
        this._input = null;

        this._palette = el("div", { class: "ks-math-palette" });
        this._tools = el("div", { class: "ks-math-tools", role: "toolbar", "aria-label": this._t("matrix.tools") });
        this._stage = el("div", { class: "ks-math-stage" }, kleenestar.core.EditorAddons.note(this._t("loading")));
        this._message = el("div", { class: "ks-math-message", role: "status" });
        this._hints = this._help([["/", "hint.fraction"], ["^", "hint.power"], ["_", "hint.index"], ["sqrt", "hint.names"], ["\\", "hint.command"], ["Enter", "hint.save"]]);
        this._source = el("textarea", { class: "form-control ks-math-latex", rows: "4", spellcheck: "false", autocapitalize: "off", autocomplete: "off", "aria-label": this._t("source") });
        this._preview = el("div", { class: "ks-math-preview" });
        // there is one field at a time
        this._formula = el("div", { id: id + "-formula", class: "wx-tab-view ks-math-pane", "data-label": this._t("formula") }, this._palette, this._tools, this._stage, this._hints);
        this._latex = el("div", { id: id + "-source", class: "wx-tab-view ks-math-pane", "data-label": this._t("source") }, this._source, this._preview,
            this._help([[this._t("key.save"), "hint.save"]]));

        const { TabCtrl, Controller, Event: { SELECTED_TAB_EVENT }, LocalStorage } = webexpress.webui;
        const { TAB_KEY } = kleenestar.math.FormulaField;
        const tabs = el("div", { class: "ks-math-views", "data-layout": "underline" }, this._formula, this._latex);

        this._element = el("div", { class: "ks-math-field" }, tabs, this._message);

        this._tools.hidden = true;
        this._pane = this._formula;
        this._tabs = new TabCtrl(tabs);
        // it goes with the content of the dialog
        Controller.instanceMap.set(tabs, this._tabs);
        tabs.addEventListener(SELECTED_TAB_EVENT, (event) => this._show(event.detail.tabId));
        // the arrow keys walk the tabs; who clicks one wants to write
        tabs.addEventListener("click", (event) => event.target.closest(".nav-link") && this._focus());

        if (LocalStorage.getItem(TAB_KEY) === "source") {
            this._tabs.selectTab(this._latex.id);
        }

        this._source.addEventListener("input", () => this._typed());
        // before the editing field sees a key, which has other plans with some of them
        this._element.addEventListener("keydown", (event) => this._keydown(event), true);

        Object.defineProperty(this._element, "value", {
            get: () => {
                this._complete();

                return this._value.trim();
            },
            set: (value) => {
                this._value = String(value ?? "");
                this._source.value = this._value;
                this._input?.setValue(this._value, { silenceNotifications: true });
                this._check();
            }
        });

        this._load();
    }

    /**
     * Returns a text of the field.
     * @param {string} key - The key below field.
     * @returns {string} The text.
     */
    _t(key) {
        return webexpress.webui.I18N.translate("kleenestar.math:field." + key);
    }

    /**
     * Brings the palette into the tab that was opened, and remembers it for the next formula.
     * @param {string} tabId - The id of the tab.
     */
    _show(tabId) {
        this._pane = tabId === this._latex.id ? this._latex : this._formula;
        this._pane.prepend(this._palette);

        // not when there was no choice
        if (!this._isFallback) {
            webexpress.webui.LocalStorage.setItem(kleenestar.math.FormulaField.TAB_KEY, this._pane === this._latex ? "source" : "formula");
        }
    }

    /**
     * Puts the caret where one writes in the open tab, once it can be seen.
     */
    _focus() {
        window.requestAnimationFrame(() => (this._pane === this._latex ? this._source : this._input)?.focus());
    }

    /**
     * Starts with the formula. The dialog has given the focus to the first field it found, the search of the
     * palette, which is kept only by somebody who types there already.
     */
    _begin() {
        if (!this._palette.querySelector(".ks-math-search")?.value) {
            this._focus();
        }
    }

    /**
     * Builds the line that says which keys help.
     * @param {Array<Array<string>>} hints - The keys with the key of their text.
     * @returns {HTMLElement} The line.
     */
    _help(hints) {
        const { el } = kleenestar.core.EditorAddons;

        return el("div", { class: "ks-math-hints form-text" }, ...hints.map(([key, text]) => el("span", {}, el("kbd", {}, key), " " + this._t(text))));
    }

    /**
     * Loads the libraries and shows what came.
     */
    async _load() {
        const { Library } = kleenestar.math;

        try {
            await Library.loadViewer();
        } catch {
            // the palette shows the commands then
        }

        this._palette.replaceChildren(...new kleenestar.math.PaletteView((entry) => this._insert(entry.insert)).elements);
        this._check();

        try {
            this._mount(new (await Library.loadEditor())());
        } catch {
            this._fallback();
        }
    }

    /**
     * Puts the editing field into its place.
     * @param {HTMLElement} input - The editing field.
     */
    _mount(input) {
        input.id = this._id;
        input.className = "ks-math-input";
        input.setAttribute("aria-label", this._t("formula"));
        input.setAttribute("placeholder", `\\text{${this._t("placeholder")}}`);

        // its windows would open behind the dialog, and the palette offers the same
        input.popoverPolicy = "off";
        input.environmentPopoverPolicy = "off";
        input.mathVirtualKeyboardPolicy = "auto";

        input.addEventListener("mount", () => {
            // Escape closes the dialog, as it does everywhere else in it
            input.keybindings = input.keybindings.filter((x) => x.key !== "[Escape]" || x.ifMode === "latex");
        });
        input.addEventListener("input", () => this._written());
        input.addEventListener("selection-change", () => this._showTools());

        input.value = this._value;
        this._input = input;
        this._stage.replaceChildren(input);

        // the keyboard of a touch screen lies within the dialog, or it could not be reached
        if (window.mathVirtualKeyboard) {
            window.mathVirtualKeyboard.container = this._element.closest("dialog") ?? document.body;
        }

        this._begin();
    }

    /**
     * Leaves the LaTeX as the only way to write.
     */
    _fallback() {
        this._isFallback = true;
        this._stage.replaceChildren(kleenestar.core.EditorAddons.note(this._t("fallback")));
        this._hints.replaceChildren();
        this._tabs.selectTab(this._latex.id);
        this._begin();
    }

    /**
     * Takes over what was written in the editing field.
     */
    _written() {
        this._value = kleenestar.math.FormulaField.portable(this._input.value);
        this._source.value = this._value;
        this._check();
        this._showTools();
    }

    /**
     * Takes over what was typed as LaTeX. It is stored as it was typed.
     */
    _typed() {
        this._value = this._source.value;
        this._input?.setValue(this._value, { silenceNotifications: true });
        this._check();
    }

    /**
     * Ends a command that is still being typed after a backslash.
     */
    _complete() {
        if (this._input?.mode === "latex") {
            this._input.executeCommand(["complete", "accept-all"]);
            this._written();
        }
    }

    /**
     * Says what is wrong with the formula, or that there are places to fill in.
     */
    _check() {
        const { Library } = kleenestar.math;
        const latex = this._value.trim();
        let message = "";
        let html = "";

        this._message.classList.toggle("ks-math-faulty", false);

        if (latex && Library.isReady) {
            try {
                html = Library.draw(latex, this._display);
                message = /\\placeholder\b/.test(latex) ? this._t("open") : "";
            } catch (error) {
                const part = Number.isInteger(error.position) ? latex.slice(error.position, error.position + Math.max(1, Math.min(error.length || 1, 30))) : "";

                message = part ? this._t("faulty.part").replace("{0}", () => part) : this._t("faulty");
                this._message.classList.toggle("ks-math-faulty", true);
            }
        }

        this._message.textContent = message;

        // while something is typed the formula is incomplete most of the time; the last one stays then
        if (html || !latex) {
            this._preview.innerHTML = html;
        }

        this._preview.classList.toggle("ks-math-outdated", !!latex && !html);
    }

    /**
     * Inserts something where the caret of the open tab is.
     * @param {string} latex - What is inserted.
     */
    _insert(latex) {
        if (this._pane === this._formula && this._input) {
            this._complete();
            this._input.insert(latex, { format: "latex", insertionMode: "replaceSelection", selectionMode: "placeholder", scrollIntoView: true });
            this._input.focus();
            this._written();
            return;
        }

        const { selectionStart: start, selectionEnd: end, value } = this._source;
        const text = latex.replace("#@", () => value.slice(start, end));
        const place = text.search(/#[@?]/);
        // a command must not run into the letter behind it
        const plain = text.replace(/#[@?]/g, "") + (/\\[a-zA-Z]+$/.test(text) ? " " : "");

        this._source.setRangeText(plain, start, end, "end");

        if (place >= 0) {
            this._source.setSelectionRange(start + place, start + place);
        }

        this._source.focus();
        this._typed();
    }

    /**
     * Returns the matrix, case distinction or group of equations the caret is in. The editing field does not
     * say so itself; its version is fixed, and a test watches that this way to it stays.
     * @returns {string|null} The name of its environment.
     */
    _environment() {
        return this._input?._mathfield?.model?.parentEnvironment?.environmentName ?? null;
    }

    /**
     * Shows the tools of the matrix while the caret is in one.
     */
    _showTools() {
        const { el } = kleenestar.core.EditorAddons;
        const { BRACKETS } = kleenestar.math.Palette;
        const environment = this._environment();

        if (environment === this._shown) {
            return;
        }

        this._shown = environment;
        this._tools.hidden = !environment;

        if (!environment) {
            this._tools.replaceChildren();
            return;
        }

        const run = (command) => {
            this._input.executeCommand(command);
            this._input.focus();
            this._written();
        };
        const button = (label, action, attributes, content) => {
            const node = el("button", { type: "button", class: "btn btn-sm ks-math-tool", title: label, "aria-label": label, ...attributes }, content);

            // the caret stays where it is
            node.addEventListener("mousedown", (event) => event.preventDefault());
            node.addEventListener("click", action);

            return node;
        };
        const commands = kleenestar.math.FormulaField.MATRIX_COMMANDS.map(([command, text, icon]) =>
            button(this._t(text), () => run(command), {}, el("i", { class: webexpress.webui.IconSet.resolve(icon), "aria-hidden": "true" })));
        const brackets = BRACKETS.some(([name]) => name === environment) ? BRACKETS.map(([name, text, show]) => {
            const node = button(this._t(text), () => run(["setEnvironment", name]), { "aria-pressed": name === environment });

            kleenestar.math.PaletteView.show(node, show);

            return node;
        }) : [];

        this._tools.replaceChildren(el("span", { class: "ks-math-group" }, ...commands.slice(0, 3)), el("span", { class: "ks-math-group" }, ...commands.slice(3)),
            ...(brackets.length ? [el("span", { class: "ks-math-group" }, ...brackets)] : []), el("span", { class: "form-text" }, this._t("matrix.hint")));
    }

    /**
     * Takes the keys that belong to the dialog: Enter takes the formula over, within a matrix it adds a row.
     * With Ctrl it always takes it over.
     * @param {KeyboardEvent} event - The key.
     */
    _keydown(event) {
        const isForced = event.ctrlKey || event.metaKey;

        if (event.key !== "Enter" || event.isComposing || event.shiftKey || event.altKey || !(isForced || this._input && event.target === this._input)) {
            return;
        }

        // the command after a backslash ends with Enter
        if (!isForced && this._input.mode === "latex") {
            return;
        }

        event.preventDefault();
        event.stopPropagation();

        if (!isForced && this._environment()) {
            this._input.executeCommand("addRowAfter");
            this._written();
        } else if (this._element.value) {
            this._element.closest(".wx-prop-modal")?.querySelector(".save-prop")?.click();
        }
    }
};

/**
 * The palette: the groups as tabs, a search over all of them, and for matrices the choice of their size.
 */
kleenestar.math.PaletteView = class {
    /**
     * The largest matrix that can be picked; rows and columns can be added to it.
     */
    static ROWS = 6;
    static COLUMNS = 8;

    static _count = 0;

    /**
     * Shows a formula on a button, or its LaTeX while it cannot be drawn.
     * @param {HTMLElement} node - The button.
     * @param {string} latex - The formula.
     */
    static show(node, latex) {
        try {
            node.innerHTML = kleenestar.math.Library.draw(latex, false);
        } catch {
            node.textContent = latex;
        }
    }

    /**
     * Constructor
     * @param {function(object)} pick - Inserts an entry.
     */
    constructor(pick) {
        const { el } = kleenestar.core.EditorAddons;
        const { GROUPS } = kleenestar.math.Palette;
        const id = "ks-math-palette-" + ++kleenestar.math.PaletteView._count;

        this._pick = pick;
        this._bracket = "pmatrix";
        this._panel = el("div", { class: "ks-math-panel", id: id + "-panel", role: "tabpanel" });
        this._search = el("input", { type: "search", class: "form-control form-control-sm ks-math-search", placeholder: this._t("search"), "aria-label": this._t("search"), "aria-controls": this._panel.id });
        this._tabs = GROUPS.map((group) => {
            const sample = el("span", { class: "ks-math-sample", "aria-hidden": "true" });
            const tab = el("button", { type: "button", class: "ks-math-tab", role: "tab", id: id + "-" + group.id, "aria-controls": this._panel.id }, sample,
                el("span", {}, webexpress.webui.I18N.translate("kleenestar.math:group." + group.id)));

            kleenestar.math.PaletteView.show(sample, group.sample);
            tab.addEventListener("click", () => this._open(group));

            return tab;
        });

        const list = el("div", { class: "ks-math-tabs", role: "tablist", "aria-label": this._t("groups") }, ...this._tabs);

        this._rove(list, () => this._tabs);
        this._rove(this._panel, () => [...this._panel.querySelectorAll(".ks-math-key")]);
        this._search.addEventListener("input", () => this._find());
        this._search.addEventListener("keydown", (event) => this._searched(event));

        /**
         * The parts of the palette.
         */
        this.elements = [el("div", { class: "ks-math-head" }, list, this._search), this._panel];
        this._open(GROUPS[0]);
    }

    /**
     * Returns a text of the palette.
     * @param {string} key - The key below palette.
     * @returns {string} The text.
     */
    _t(key) {
        return webexpress.webui.I18N.translate("kleenestar.math:palette." + key);
    }

    /**
     * Shows a group.
     * @param {object} group - The group.
     */
    _open(group) {
        const { GROUPS, entries } = kleenestar.math.Palette;

        this._group = group;
        this._search.value = "";
        this._tabs.forEach((tab, i) => {
            const isOpen = GROUPS[i] === group;

            tab.setAttribute("aria-selected", isOpen);
            tab.setAttribute("tabindex", isOpen ? "0" : "-1");
        });
        this._panel.setAttribute("aria-labelledby", this._tabs[GROUPS.indexOf(group)].id);
        this._panel.replaceChildren(...(group.id === "matrix" ? [this._sizes()] : []), this._keys(entries(group)));
    }

    /**
     * Builds the buttons of entries.
     * @param {Array<object>} entries - The entries.
     * @returns {HTMLElement} The element holding them.
     */
    _keys(entries) {
        const { el } = kleenestar.core.EditorAddons;

        return el("div", { class: "ks-math-keys" }, ...entries.map((entry, i) => {
            // who reads the command often enough will type it one day
            const command = entry.insert.replace(/#[@?]/g, "");
            const key = el("button", { type: "button", class: "ks-math-key" + (entry.isWide ? " ks-math-wide" : ""), title: entry.isWide ? entry.name : `${entry.name}  ${command}`, "aria-label": entry.name, tabindex: i ? "-1" : "0" });

            if (entry.isWide) {
                const formula = el("span", {});

                kleenestar.math.PaletteView.show(formula, entry.show);
                key.replaceChildren(el("span", { class: "ks-math-name" }, entry.name), formula);
            } else {
                kleenestar.math.PaletteView.show(key, entry.show);
            }

            this._keepCaret(key);
            key.addEventListener("click", () => this._pick(entry));

            return key;
        }));
    }

    /**
     * Leaves the caret in the formula while something is clicked beside it.
     * @param {HTMLElement} node - What is clicked.
     */
    _keepCaret(node) {
        node.addEventListener("mousedown", (event) => event.preventDefault());
    }

    /**
     * Shows what the search finds, or the group that was open before it.
     */
    _find() {
        const term = this._search.value.trim();

        if (!term) {
            this._open(this._group);
            return;
        }

        this._found = kleenestar.math.Palette.find(term);
        this._tabs.forEach((tab) => tab.setAttribute("aria-selected", false));
        this._panel.replaceChildren(this._found.length ? this._keys(this._found) : kleenestar.core.EditorAddons.note(this._t("nothing")));
    }

    /**
     * Inserts the first hit with Enter, and ends the search with Escape.
     * @param {KeyboardEvent} event - The key.
     */
    _searched(event) {
        if (event.key === "Enter" && !event.ctrlKey && !event.metaKey) {
            event.preventDefault();

            if (this._search.value.trim() && this._found?.length) {
                const entry = this._found[0];

                this._open(this._group);
                this._pick(entry);
            }
        } else if (event.key === "Escape" && this._search.value) {
            // the dialog stays open
            event.preventDefault();
            event.stopPropagation();
            this._open(this._group);
        }
    }

    /**
     * Leads through buttons with the arrow keys; only one of them is a stop of the tab key.
     * @param {HTMLElement} container - The element holding them.
     * @param {function(): Array<HTMLElement>} buttons - Returns the buttons.
     */
    _rove(container, buttons) {
        container.addEventListener("keydown", (event) => {
            const all = buttons();
            const from = all.indexOf(event.target);
            const step = kleenestar.math.FormulaField.STEPS[event.key];
            const to = event.key === "Home" ? 0 : event.key === "End" ? all.length - 1 : step ? (from + step + all.length) % all.length : -1;

            if (from < 0 || to < 0) {
                return;
            }

            event.preventDefault();
            all[from].setAttribute("tabindex", "-1");
            all[to].setAttribute("tabindex", "0");
            all[to].focus();
        });
    }

    /**
     * Builds the choice of the size and the brackets of a new matrix.
     * @returns {HTMLElement} The element.
     */
    _sizes() {
        const { el } = kleenestar.core.EditorAddons;
        const { BRACKETS, matrix } = kleenestar.math.Palette;
        const { ROWS, COLUMNS, show } = kleenestar.math.PaletteView;
        const size = el("output", { class: "wx-editor-table-size-display ks-math-size" });
        const cells = Array.from({ length: ROWS * COLUMNS }, () => el("div", { class: "wx-editor-insertable-cell" }));
        const grid = el("div", { class: "wx-editor-insertable-grid ks-math-grid", tabindex: "0", role: "group", "aria-label": this._t("size") }, ...cells);
        let [rows, columns] = [2, 2];

        const mark = (row, column) => {
            [rows, columns] = [Math.min(Math.max(row, 1), ROWS), Math.min(Math.max(column, 1), COLUMNS)];
            cells.forEach((cell, i) => cell.classList.toggle("selected", Math.floor(i / COLUMNS) < rows && i % COLUMNS < columns));
            size.textContent = `${rows} × ${columns}`;
        };
        const place = (event) => {
            const i = cells.indexOf(event.target);

            if (i >= 0) {
                mark(Math.floor(i / COLUMNS) + 1, i % COLUMNS + 1);
            }

            return i >= 0;
        };
        const insert = () => this._pick({ insert: matrix(this._bracket, rows, columns) });

        this._keepCaret(grid);
        grid.addEventListener("mouseover", place);
        grid.addEventListener("click", (event) => place(event) && insert());
        grid.addEventListener("keydown", (event) => {
            const [down, right] = { ArrowUp: [-1, 0], ArrowDown: [1, 0], ArrowLeft: [0, -1], ArrowRight: [0, 1] }[event.key] ?? [0, 0];

            if (down || right) {
                mark(rows + down, columns + right);
            } else if (event.key === "Enter" && !event.ctrlKey && !event.metaKey || event.key === " ") {
                insert();
            } else {
                return;
            }

            event.preventDefault();
        });

        const brackets = BRACKETS.map(([name, text, formula]) => {
            const label = webexpress.webui.I18N.translate("kleenestar.math:field." + text);
            const node = el("button", { type: "button", class: "btn btn-sm ks-math-tool", title: label, "aria-label": label, "aria-pressed": name === this._bracket });

            show(node, formula);
            this._keepCaret(node);
            node.addEventListener("click", () => {
                this._bracket = name;
                brackets.forEach((other) => other.setAttribute("aria-pressed", other === node));
            });

            return node;
        });

        mark(rows, columns);

        return el("div", { class: "ks-math-matrix" }, el("div", {}, grid, size), el("div", { class: "ks-math-brackets", role: "group", "aria-label": this._t("brackets") }, ...brackets));
    }
};

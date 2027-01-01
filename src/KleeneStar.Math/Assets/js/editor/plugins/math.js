var kleenestar = kleenestar || {};
kleenestar.math = kleenestar.math || {};

/**
 * What the editor does with formulas beside the library of add-ons, which offers them: a double click opens
 * one again, and LaTeX between dollars, typed or pasted, becomes one.
 */
kleenestar.math.Writing = class {
    static BLOCK = "ks-math";
    static INLINE = "ks-math-inline";

    /**
     * The longest formula that is taken from the clipboard; the editor keeps no longer settings.
     */
    static LIMIT = 10000;

    /**
     * Returns the block the caret is in, when it may hold a formula.
     * @param {object} editor - The editor.
     * @returns {object|null} The block ({ node, start, end }); null within code.
     */
    static _block(editor) {
        const Model = webexpress.webui.EditorModel;
        const block = Model.block(editor._state.doc, editor.selection.focus);

        return !block || block.node.type === "pre" || editor._codeSelection() || Model.activeMarks(editor._state).code ? null : block;
    }

    /**
     * Returns the text of a part of a block.
     * @param {object} block - The block.
     * @param {number} from - The start within the document.
     * @param {number} to - The end.
     * @returns {string} The text; something else than text is a character of its own.
     */
    static _text(block, from, to) {
        return webexpress.webui.EditorModel.slice(block.node.children, from - block.start, to - block.start).map((x) => x.text || "\ufffc").join("");
    }

    /**
     * Returns whether there is nothing in the line of the caret.
     * @param {object} editor - The editor.
     * @returns {boolean} True for an empty line.
     */
    static _isEmptyLine(editor) {
        const block = this._block(editor);

        return !!block && !block.node.children.some((x) => x.type !== "text" || x.text.trim());
    }

    /**
     * Returns whether something between two dollars is a formula and not an amount: a single letter, or
     * something with a sign that hardly occurs in a text.
     * @param {string} text - What is between them.
     * @returns {boolean} True for a formula.
     */
    static isFormula(text) {
        return /^\p{L}$/u.test(text) || /[\\^_={}<>+*]/.test(text);
    }

    /**
     * Reads a text that is a formula and nothing else, in one of the ways LaTeX knows.
     * @param {string} text - The text.
     * @returns {object|null} The formula ({ latex, isBlock }); null for any other text.
     */
    static read(text) {
        const source = String(text ?? "").trim();
        const found = source.match(/^\$\$([^$]+)\$\$$/) ?? source.match(/^\\\[((?:(?!\\\])[^])+)\\\]$/);
        const inline = source.match(/^\$([^$\s](?:[^$]*[^$\s\\])?)\$$/) ?? source.match(/^\\\(((?:(?!\\\))[^])+)\\\)$/);
        const environment = source.match(/^\\begin\{([a-zA-Z]+\*?)\}[^]*\\end\{\1\}$/);
        const latex = (found?.[1] ?? inline?.[1] ?? environment?.[0])?.trim();

        if (!latex || latex.length > this.LIMIT || source.startsWith("$") && inline && !this.isFormula(latex)) {
            return null;
        }

        // these number their lines and need a page of their own; within a formula they go by another name
        const portable = latex.replace(/\\(begin|end)\{(align|gather)\*?\}/g, "\\$1{$2ed}").replace(/\\(?:begin|end)\{(?:equation|displaymath)\*?\}/g, "").trim();

        return portable ? { latex: portable, isBlock: !inline } : null;
    }

    /**
     * Puts a formula into the text.
     * @param {object} editor - The editor.
     * @param {object} formula - The formula ({ latex, isBlock }).
     * @param {object} selection - What it replaces.
     * @param {string} source - Where it comes from, for the editor.
     */
    static insert(editor, { latex, isBlock }, selection, source) {
        const data = isBlock ? { latex, align: "center", size: "100", tag: "" } : { latex };
        const node = webexpress.webui.EditorModel.node("addon", [], { name: isBlock ? this.BLOCK : this.INLINE, data, inline: !isBlock, container: false });

        editor.dispatch({ type: "insertNodes", nodes: [node], selection, source });
    }

    /**
     * Turns $x^2$ into a formula when its second dollar is typed, and $$x^2$$ into one with a line of its
     * own. Undoing brings back what was typed.
     * @param {object} editor - The editor.
     */
    static typed(editor) {
        const { anchor, focus } = editor.selection;
        const block = anchor === focus ? this._block(editor) : null;
        const before = block ? this._text(block, block.start, focus) : "";
        const whole = before.match(/^\s*(\$\$[^$\ufffc]+\$\$)$/);
        const part = before.match(/(?:^|[^\\$\p{L}\p{N}])(\$[^$\ufffc]+\$)$/u);
        const token = whole?.[1] ?? part?.[1];
        const formula = token ? this.read(token) : null;

        if (formula) {
            const isAlone = this._text(block, focus, block.end - 1).trim() === "";

            this.insert(editor, { latex: formula.latex, isBlock: formula.isBlock && isAlone }, { anchor: focus - token.length, focus }, "shortcut");
        }
    }
};

webexpress.webui.EditorPlugins.register("ks-math", 4100, {
    /**
     * Opens a formula with a double click, as the pen of its frame does.
     * @param {object} editor - The editor.
     */
    init: function (editor) {
        const { BLOCK, INLINE } = kleenestar.math.Writing;

        editor.listen(editor.getEditorElement(), "dblclick", (event) => {
            const frame = event.target.closest?.(`[data-addon-id="${BLOCK}"],[data-addon-id="${INLINE}"]`);

            if (frame && !editor.disabled && editor._addonPlugin && editor.getEditorElement().contains(frame)) {
                event.preventDefault();
                editor._addonPlugin._openContentForNode(editor, frame);
            }
        });
    },

    /**
     * Watches for the dollar that ends a formula.
     * @param {object} editor - The editor.
     * @param {object} action - What was done to the text.
     */
    onTransaction: function (editor, action) {
        if (action.type === "insertText" && action.source !== "shortcut" && action.text === "$") {
            kleenestar.math.Writing.typed(editor);
        }
    },

    /**
     * Takes a formula from the clipboard.
     * @param {object} editor - The editor.
     * @param {DataTransfer} transfer - What is pasted or dropped.
     * @returns {boolean} True when it was a formula.
     */
    onTransfer: function (editor, transfer) {
        const { Writing } = kleenestar.math;
        const { anchor, focus } = editor.selection;
        const formula = anchor === focus && Writing._block(editor) ? Writing.read(transfer.getData("text/plain")) : null;

        if (!formula) {
            return false;
        }

        // one with a line of its own does not tear a sentence apart
        Writing.insert(editor, { latex: formula.latex, isBlock: formula.isBlock && Writing._isEmptyLine(editor) }, editor.selection, "paste");

        return true;
    }
});

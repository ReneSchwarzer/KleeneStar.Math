var kleenestar = kleenestar || {};
kleenestar.math = kleenestar.math || {};

/**
 * The formula libraries the plugin brings along. Both are loaded from this installation and only when they
 * are needed: KaTeX, which shows a formula, by a page that holds one, and MathLive, which writes one, by the
 * dialog of a formula.
 */
kleenestar.math.Library = class {
    /**
     * The meta element naming the folder of the files.
     */
    static META_NAME = "kleenestar.math.assets";

    /**
     * What KaTeX does not know of what MathLive writes or reads.
     */
    static MACROS = {
        "\\differentialD": "\\mathrm{d}",
        "\\capitalDifferentialD": "\\mathrm{D}",
        "\\exponentialE": "\\mathrm{e}",
        "\\imaginaryI": "\\mathrm{i}",
        "\\imaginaryJ": "\\mathrm{j}",
        // an empty place within a text as well, where the sign itself is unknown
        "\\placeholder": "\\textcolor{gray}{\\TextOrMath{$\\square$}{\\square}}",
        "\\mleft": "\\left",
        "\\mright": "\\right",
        "\\doubleprime": "{\\prime\\prime}",
        "\\questeq": "\\stackrel{?}{=}",
        "\\Q": "\\mathbb{Q}",
        "\\C": "\\mathbb{C}"
    };

    /**
     * The drawn formulas that are kept. The editor draws an add-on anew with every change of its text.
     */
    static LIMIT = 300;

    static _loads = new Map();
    static _drawn = new Map();

    /**
     * Returns whether a formula can be drawn without waiting.
     * @returns {boolean} True when KaTeX is loaded.
     */
    static get isReady() {
        return !!window.katex;
    }

    /**
     * Loads what shows a formula.
     * @returns {Promise} Settled when a formula can be drawn.
     */
    static async loadViewer() {
        // the fonts of the style sheet are those of the editing field as well
        this._load("katex/katex.min.css", (address) => kleenestar.core.EditorAddons.el("link", { rel: "stylesheet", href: address })).catch(() => { });

        await (window.katex ?? this._load("katex/katex.min.js", (address) => kleenestar.core.EditorAddons.el("script", { src: address })));
    }

    /**
     * Loads what writes a formula.
     * @returns {Promise<Function>} The class of the editing field.
     */
    static async loadEditor() {
        await Promise.all([this.loadViewer(), this._load("mathlive/mathlive.min.js", (address) => kleenestar.core.EditorAddons.el("script", { src: address }))]);

        const type = window.MathLive.MathfieldElement;
        const language = (document.documentElement.lang || "en").slice(0, 2);

        // the style sheet of KaTeX brings the same fonts, and nobody expects a page to click
        type.fontsDirectory = null;
        type.soundsDirectory = null;
        type.locale = language;
        type.decimalSeparator = (1.5).toLocaleString(language).includes(",") ? "," : ".";

        return type;
    }

    /**
     * Loads a file once. One that could not be loaded is asked for again the next time.
     * @param {string} path - The path of the file.
     * @param {function(string): HTMLElement} create - Builds the element that loads it from its address.
     * @returns {Promise} Settled when it is there.
     */
    static _load(path, create) {
        if (!this._loads.has(path)) {
            this._loads.set(path, new Promise((resolve, reject) => {
                const folder = kleenestar.core.EditorAddons.endpoint(this.META_NAME);
                const element = folder ? create(folder.replace(/\/*$/, "/") + path) : null;
                const fail = () => {
                    this._loads.delete(path);
                    element?.remove();
                    reject(new Error(path + " could not be loaded"));
                };

                if (!element) {
                    fail();
                    return;
                }

                element.addEventListener("load", () => resolve());
                element.addEventListener("error", fail);
                document.querySelector("head").appendChild(element);
            }));
        }

        return this._loads.get(path);
    }

    /**
     * Draws a formula. What KaTeX returns holds no markup of the author: links, styles and classes of a
     * formula are refused.
     * @param {string} latex - The formula.
     * @param {boolean} display - Whether it has a line of its own.
     * @returns {string} The markup.
     * @throws {Error} When it cannot be shown; "position" and "length" tell which part of it.
     */
    static draw(latex, display) {
        const key = (display ? "1" : "0") + latex;
        const known = this._drawn.get(key);

        if (known !== undefined) {
            return known;
        }

        const html = window.katex.renderToString(latex, {
            displayMode: display,
            throwOnError: true,
            trust: false,
            strict: "ignore",
            // a formula does not leave the page or keep the browser busy
            maxSize: 40,
            maxExpand: 1000,
            macros: { ...this.MACROS }
        });

        if (this._drawn.size >= this.LIMIT) {
            this._drawn.delete(this._drawn.keys().next().value);
        }

        this._drawn.set(key, html);

        return html;
    }
};

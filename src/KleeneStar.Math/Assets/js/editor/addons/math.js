var kleenestar = kleenestar || {};
kleenestar.math = kleenestar.math || {};

/**
 * Registers the add-ons of a formula: ks-math has a line of its own, and may have a number beside it,
 * ks-math-inline stands within the text. The document stores the LaTeX, so a formula can be read and
 * taken elsewhere without this plugin: the core shows its settings latex, tag and align then
 * (kleenestar.editoraddons.md). It is drawn anew wherever it is shown.
 */
(function () {
    const t = (key) => webexpress.webui.I18N.translate("kleenestar.math:" + key);

    /**
     * The sizes of a formula in percent of the text, as FormulaPdfAddon knows them.
     */
    const SIZE = { min: 50, max: 300, step: 10, usual: 100 };

    /**
     * Returns the size of a formula.
     * @param {string} size - The size a document names.
     * @returns {number} The size in percent, the usual one for anything the slider does not offer.
     */
    const percent = (size) => {
        const value = /^\d{2,3}$/.test(String(size ?? "")) ? Number(size) : SIZE.usual;

        return value >= SIZE.min && value <= SIZE.max ? value : SIZE.usual;
    };

    /**
     * Builds what an add-on shows. Until it is drawn that is its LaTeX.
     * @param {string} tag - The element.
     * @param {object} data - The settings.
     * @param {object} attributes - The attributes of the element.
     * @param {...(Node|null)} children - What follows the formula.
     * @returns {HTMLElement} The element.
     */
    const build = (tag, data, attributes, ...children) => {
        const { el, note } = kleenestar.core.EditorAddons;
        const latex = String(data?.latex ?? "").trim();

        return latex
            ? el(tag, { class: "ks-math wx-kleenestar-addon-math", ...attributes, "data-latex": latex }, el("span", { class: "ks-math-body" }, el("code", {}, latex)), ...children)
            : el(tag, { class: "ks-math" }, note(t("addon.none")));
    };

    webexpress.webui.EditorAddOns.register("ks-math", {
        label: t("addon.label"),
        description: t("addon.description"),
        icon: "square-root-variable",
        type: "block",
        category: kleenestar.core.EditorAddons.category,
        properties: [
            // the pen of the frame opens the formula alone, whose tabs name it; the rest is behind the gear
            { name: "latex", default: "", content: true, create: (id) => kleenestar.math.FormulaField.create(id, true) },
            {
                name: "align", label: t("addon.align"), type: "select", default: "center", options: [
                    { value: "left", label: t("addon.align.left") },
                    { value: "center", label: t("addon.align.center") },
                    { value: "right", label: t("addon.align.right") }
                ]
            },
            { name: "size", label: t("addon.size"), type: "range", min: SIZE.min, max: SIZE.max, step: SIZE.step, unit: " %", default: String(SIZE.usual) },
            { name: "tag", label: t("addon.tag"), type: "text", default: "" }
        ],
        build: (data) => {
            const number = String(data?.tag ?? "").trim();
            const size = percent(data?.size);
            const element = build("div", data, { "data-display": "1", "data-align": ["left", "right"].includes(data?.align) ? data.align : "center" },
                number ? kleenestar.core.EditorAddons.el("span", { class: "ks-math-tag" }, `(${number})`) : null);

            // the number beside the formula keeps the size of the text
            if (size !== SIZE.usual && element.querySelector(".ks-math-body")) {
                element.querySelector(".ks-math-body").style.fontSize = size + "%";
            }

            return element;
        }
    });

    webexpress.webui.EditorAddOns.register("ks-math-inline", {
        label: t("addon.inline.label"),
        description: t("addon.inline.description"),
        icon: "square-root-variable",
        type: "inline",
        category: kleenestar.core.EditorAddons.category,
        properties: [
            { name: "latex", default: "", content: true, create: (id) => kleenestar.math.FormulaField.create(id, false) }
        ],
        build: (data) => build("span", data, {})
    });
})();

/**
 * A formula in a text: draws it as soon as it can be drawn. One that cannot is shown as it was written.
 */
kleenestar.math.FormulaAddonCtrl = class extends webexpress.webui.Ctrl {
    /**
     * Constructor
     * @param {HTMLElement} element - The DOM element associated with the instance.
     */
    constructor(element) {
        super(element);

        if (kleenestar.math.Library.isReady) {
            this._draw(element);
        } else {
            kleenestar.math.Library.loadViewer().then(() => this._draw(element), () => { });
        }
    }

    /**
     * Draws the formula.
     * @param {HTMLElement} element - The element of the add-on.
     */
    _draw(element) {
        const body = element.querySelector(".ks-math-body");

        try {
            body.innerHTML = kleenestar.math.Library.draw(element.dataset.latex, element.dataset.display === "1");
        } catch {
            element.classList.add("ks-math-faulty");
            element.setAttribute("title", webexpress.webui.I18N.translate("kleenestar.math:addon.faulty"));
        }
    }
};

// register the class in the controller
webexpress.webui.Controller.registerClass("wx-kleenestar-addon-math", kleenestar.math.FormulaAddonCtrl);

var kleenestar = kleenestar || {};
kleenestar.math = kleenestar.math || {};

/**
 * What the dialog of a formula offers to insert, by group. An entry has the name of its text below "name.",
 * what it inserts, and what its button shows when that is something else. In what is inserted, #@ stands for
 * the selected part and #? for a place to fill in.
 */
kleenestar.math.Palette = class {
    /**
     * The groups in their order.
     */
    static GROUPS = [
        {
            id: "structure", sample: "\\frac{a}{b}", entries: [
                ["fraction", "\\frac{#@}{#?}", "\\frac{a}{b}"],
                ["power", "#@^{#?}", "x^{n}"],
                ["index", "#@_{#?}", "x_{i}"],
                ["power.index", "#@_{#?}^{#?}", "x_{i}^{n}"],
                ["sqrt", "\\sqrt{#@}", "\\sqrt{x}"],
                ["root", "\\sqrt[#?]{#@}", "\\sqrt[n]{x}"],
                ["sum", "\\sum_{#?}^{#?}#?", "\\sum_{i=1}^{n}"],
                ["product", "\\prod_{#?}^{#?}#?", "\\prod_{i=1}^{n}"],
                ["integral", "\\int #?\\,\\mathrm{d}#?", "\\int f\\,\\mathrm{d}x"],
                ["integral.definite", "\\int_{#?}^{#?}#?\\,\\mathrm{d}#?", "\\int_{a}^{b}"],
                ["integral.double", "\\iint_{#?}#?", "\\iint"],
                ["integral.triple", "\\iiint_{#?}#?", "\\iiint"],
                ["integral.contour", "\\oint_{#?}#?", "\\oint"],
                ["derivative", "\\frac{\\mathrm{d}#?}{\\mathrm{d}#?}", "\\frac{\\mathrm{d}f}{\\mathrm{d}x}"],
                ["derivative.partial", "\\frac{\\partial #?}{\\partial #?}", "\\frac{\\partial f}{\\partial x}"],
                ["limit", "\\lim_{#?\\to #?}#?", "\\lim_{x\\to 0}"],
                ["binomial", "\\binom{#?}{#?}", "\\binom{n}{k}"],
                ["parentheses", "\\left(#@\\right)", "(x)"],
                ["brackets", "\\left[#@\\right]", "[x]"],
                ["braces", "\\left\\{#@\\right\\}", "\\{x\\}"],
                ["absolute", "\\left|#@\\right|", "|x|"],
                ["norm", "\\left\\|#@\\right\\|", "\\|x\\|"],
                ["floor", "\\left\\lfloor #@\\right\\rfloor", "\\lfloor x\\rfloor"],
                ["ceiling", "\\left\\lceil #@\\right\\rceil", "\\lceil x\\rceil"],
                ["scalar", "\\left\\langle #?,#?\\right\\rangle", "\\langle x,y\\rangle"],
                ["brace.over", "\\overbrace{#@}^{#?}", "\\overbrace{x}^{n}"],
                ["brace.under", "\\underbrace{#@}_{#?}", "\\underbrace{x}_{n}"],
                ["text", "\\text{#?}", "\\text{abc}"],
                ["boxed", "\\boxed{#@}", "\\boxed{x}"],
                ["cancel", "\\cancel{#@}", "\\cancel{x}"]
            ]
        },
        {
            id: "matrix", sample: "\\left[\\begin{smallmatrix}a&b\\\\c&d\\end{smallmatrix}\\right]", entries: [
                ["matrix.identity", "\\begin{pmatrix}1&0&0\\\\0&1&0\\\\0&0&1\\end{pmatrix}"],
                ["matrix.diagonal", "\\begin{pmatrix}#?&&0\\\\&\\ddots&\\\\0&&#?\\end{pmatrix}", "\\begin{pmatrix}a&&0\\\\&\\ddots&\\\\0&&z\\end{pmatrix}"],
                ["matrix.general", "\\begin{pmatrix}a_{11}&\\cdots&a_{1n}\\\\\\vdots&\\ddots&\\vdots\\\\a_{m1}&\\cdots&a_{mn}\\end{pmatrix}"],
                ["matrix.augmented", "\\left[\\begin{array}{cc|c}#?&#?&#?\\\\#?&#?&#?\\end{array}\\right]", "\\left[\\begin{array}{cc|c}a&b&x\\\\c&d&y\\end{array}\\right]"],
                ["vector.column", "\\begin{pmatrix}#?\\\\#?\\\\#?\\end{pmatrix}", "\\begin{pmatrix}x\\\\y\\\\z\\end{pmatrix}"],
                ["vector.row", "\\begin{pmatrix}#?&#?&#?\\end{pmatrix}", "\\begin{pmatrix}x&y&z\\end{pmatrix}"],
                ["cases", "\\begin{cases}#?&#?\\\\#?&#?\\end{cases}", "\\begin{cases}a&x>0\\\\b&x\\le 0\\end{cases}"],
                ["equations", "\\begin{aligned}#?&=#?\\\\#?&=#?\\end{aligned}", "\\begin{aligned}a&=b\\\\c&=d\\end{aligned}"],
                ["transpose", "#@^{\\mathsf{T}}", "A^{\\mathsf{T}}"],
                ["inverse", "#@^{-1}", "A^{-1}"]
            ]
        },
        {
            id: "greek", sample: "\\alpha\\beta", entries: [
                ..."alpha beta gamma delta epsilon varepsilon zeta eta theta vartheta iota kappa lambda mu nu xi pi varpi rho varrho sigma varsigma tau upsilon phi varphi chi psi omega Gamma Delta Theta Lambda Xi Pi Sigma Upsilon Phi Psi Omega"
                    .split(" ").map((x) => [null, "\\" + x])
            ]
        },
        {
            id: "operator", sample: "\\pm\\cdot", entries: [
                ["plus", "+"], ["minus", "-"], ["plusminus", "\\pm"], ["minusplus", "\\mp"], ["times", "\\times"], ["dot", "\\cdot"], ["divided", "\\div"], ["slash", "/"],
                ["star", "\\ast"], ["compose", "\\circ"], ["bullet", "\\bullet"], ["direct.sum", "\\oplus"], ["tensor", "\\otimes"], ["circled.dot", "\\odot"], ["circled.minus", "\\ominus"],
                ["infinity", "\\infty"], ["partial", "\\partial"], ["nabla", "\\nabla"], ["laplace", "\\Delta"], ["sum.sign", "\\sum"], ["product.sign", "\\prod"], ["coproduct", "\\coprod"], ["integral.sign", "\\int"],
                ["union.big", "\\bigcup"], ["intersection.big", "\\bigcap"], ["direct.sum.big", "\\bigoplus"], ["factorial", "!"], ["prime", "'"], ["degree", "^{\\circ}", "{}^{\\circ}"], ["percent", "\\%"],
                ["dots.low", "\\ldots"], ["dots.middle", "\\cdots"], ["dots.vertical", "\\vdots"], ["dots.diagonal", "\\ddots"],
                ["angle", "\\angle"], ["angle.measured", "\\measuredangle"], ["triangle", "\\triangle"], ["hbar", "\\hbar"], ["ell", "\\ell"], ["real.part", "\\Re"], ["imaginary.part", "\\Im"], ["aleph", "\\aleph"], ["dagger", "\\dagger"]
            ]
        },
        {
            id: "relation", sample: "\\le\\approx", entries: [
                ["equal", "="], ["unequal", "\\ne"], ["less", "<"], ["greater", ">"], ["less.equal", "\\le"], ["greater.equal", "\\ge"], ["less.much", "\\ll"], ["greater.much", "\\gg"],
                ["approximately", "\\approx"], ["identical", "\\equiv"], ["congruent", "\\cong"], ["similar", "\\sim"], ["similar.equal", "\\simeq"], ["proportional", "\\propto"],
                ["defined", "\\coloneqq"], ["corresponds", "\\triangleq"], ["precedes", "\\prec"], ["succeeds", "\\succ"], ["precedes.equal", "\\preceq"], ["succeeds.equal", "\\succeq"],
                ["orthogonal", "\\perp"], ["parallel", "\\parallel"], ["divides", "\\mid"], ["divides.not", "\\nmid"], ["provable", "\\vdash"], ["models", "\\models"],
                ["over", "\\overset{#?}{#@}", "\\overset{!}{=}"], ["under", "\\underset{#?}{#@}", "\\underset{x}{=}"]
            ]
        },
        {
            id: "arrow", sample: "\\rightarrow", entries: [
                ["arrow.right", "\\rightarrow"], ["arrow.left", "\\leftarrow"], ["arrow.both", "\\leftrightarrow"], ["arrow.up", "\\uparrow"], ["arrow.down", "\\downarrow"], ["arrow.updown", "\\updownarrow"],
                ["follows", "\\Rightarrow"], ["follows.reverse", "\\Leftarrow"], ["equivalent", "\\Leftrightarrow"], ["implies", "\\implies"], ["iff", "\\iff"],
                ["mapsto", "\\mapsto"], ["arrow.long", "\\longrightarrow"], ["arrow.long.left", "\\longleftarrow"], ["arrow.long.both", "\\longleftrightarrow"],
                ["arrow.labelled", "\\xrightarrow{#?}", "\\xrightarrow{f}"], ["arrow.northeast", "\\nearrow"], ["arrow.southeast", "\\searrow"], ["arrow.southwest", "\\swarrow"], ["arrow.northwest", "\\nwarrow"],
                ["injective", "\\hookrightarrow"], ["surjective", "\\twoheadrightarrow"], ["equilibrium", "\\rightleftharpoons"], ["harpoon", "\\rightharpoonup"]
            ]
        },
        {
            id: "set", sample: "\\in\\mathbb{R}", entries: [
                ["element", "\\in"], ["element.not", "\\notin"], ["contains", "\\ni"], ["subset", "\\subset"], ["subset.equal", "\\subseteq"], ["subset.not", "\\not\\subset"], ["superset", "\\supset"], ["superset.equal", "\\supseteq"],
                ["union", "\\cup"], ["intersection", "\\cap"], ["without", "\\setminus"], ["empty", "\\emptyset"],
                ["natural", "\\mathbb{N}"], ["integers", "\\mathbb{Z}"], ["rational", "\\mathbb{Q}"], ["reals", "\\mathbb{R}"], ["complex", "\\mathbb{C}"], ["primes", "\\mathbb{P}"],
                ["builder", "\\left\\{#?\\mid #?\\right\\}", "\\{x\\mid\\dots\\}"],
                ["forall", "\\forall"], ["exists", "\\exists"], ["exists.not", "\\nexists"], ["not", "\\neg"], ["and", "\\land"], ["or", "\\lor"], ["xor", "\\veebar"],
                ["true", "\\top"], ["false", "\\bot"], ["therefore", "\\therefore"], ["because", "\\because"]
            ]
        },
        {
            id: "function", sample: "\\sin", entries: [
                ["sine", "\\sin"], ["cosine", "\\cos"], ["tangent", "\\tan"], ["cotangent", "\\cot"], ["secant", "\\sec"], ["cosecant", "\\csc"],
                ["arcsine", "\\arcsin"], ["arccosine", "\\arccos"], ["arctangent", "\\arctan"], ["sine.hyperbolic", "\\sinh"], ["cosine.hyperbolic", "\\cosh"], ["tangent.hyperbolic", "\\tanh"],
                ["ln", "\\ln"], ["log", "\\log"], ["log.base", "\\log_{#?}", "\\log_{b}"], ["exp", "\\exp"], ["e.power", "\\mathrm{e}^{#?}", "\\mathrm{e}^{x}"],
                ["lim", "\\lim"], ["limsup", "\\limsup"], ["liminf", "\\liminf"], ["max", "\\max"], ["min", "\\min"], ["sup", "\\sup"], ["inf", "\\inf"],
                ["arg", "\\arg"], ["det", "\\det"], ["dim", "\\dim"], ["ker", "\\ker"], ["gcd", "\\gcd"], ["mod", "\\bmod"], ["pmod", "\\pmod{#?}", "\\pmod{n}"],
                ["own", "\\operatorname{#?}", "\\operatorname{name}"]
            ]
        },
        {
            id: "accent", sample: "\\vec{x}", entries: [
                ["vec", "\\vec{#@}", "\\vec{x}"], ["hat", "\\hat{#@}", "\\hat{x}"], ["bar", "\\bar{#@}", "\\bar{x}"], ["tilde", "\\tilde{#@}", "\\tilde{x}"], ["dot.over", "\\dot{#@}", "\\dot{x}"], ["dots.over", "\\ddot{#@}", "\\ddot{x}"],
                ["check", "\\check{#@}", "\\check{x}"], ["hat.wide", "\\widehat{#@}", "\\widehat{xyz}"], ["tilde.wide", "\\widetilde{#@}", "\\widetilde{xyz}"],
                ["line.over", "\\overline{#@}", "\\overline{xyz}"], ["line.under", "\\underline{#@}", "\\underline{xyz}"], ["arrow.over", "\\overrightarrow{#@}", "\\overrightarrow{AB}"],
                ["upright", "\\mathrm{#@}", "\\mathrm{Abc}"], ["bold", "\\mathbf{#@}", "\\mathbf{Abc}"], ["blackboard", "\\mathbb{#@}", "\\mathbb{ABC}"], ["calligraphic", "\\mathcal{#@}", "\\mathcal{ABC}"],
                ["script", "\\mathscr{#@}", "\\mathscr{ABC}"], ["fraktur", "\\mathfrak{#@}", "\\mathfrak{Abc}"], ["sans", "\\mathsf{#@}", "\\mathsf{Abc}"], ["typewriter", "\\mathtt{#@}", "\\mathtt{Abc}"]
            ]
        },
        {
            id: "example", sample: "a^2+b^2", isWide: true, entries: [
                ["example.quadratic", "x_{1,2}=\\frac{-b\\pm\\sqrt{b^2-4ac}}{2a}"],
                ["example.pythagoras", "a^2+b^2=c^2"],
                ["example.binomial", "(a+b)^n=\\sum_{k=0}^{n}\\binom{n}{k}a^{n-k}b^k"],
                ["example.euler", "\\mathrm{e}^{\\mathrm{i}\\pi}+1=0"],
                ["example.derivative", "f'(x)=\\lim_{h\\to 0}\\frac{f(x+h)-f(x)}{h}"],
                ["example.taylor", "f(x)=\\sum_{n=0}^{\\infty}\\frac{f^{(n)}(a)}{n!}(x-a)^n"],
                ["example.gauss", "\\int_{-\\infty}^{\\infty}\\mathrm{e}^{-x^2}\\,\\mathrm{d}x=\\sqrt{\\pi}"],
                ["example.normal", "f(x)=\\frac{1}{\\sigma\\sqrt{2\\pi}}\\,\\mathrm{e}^{-\\frac{1}{2}\\left(\\frac{x-\\mu}{\\sigma}\\right)^2}"],
                ["example.mean", "\\bar{x}=\\frac{1}{n}\\sum_{i=1}^{n}x_i"],
                ["example.deviation", "s=\\sqrt{\\frac{1}{n-1}\\sum_{i=1}^{n}\\left(x_i-\\bar{x}\\right)^2}"],
                ["example.bayes", "P(A\\mid B)=\\frac{P(B\\mid A)\\,P(A)}{P(B)}"],
                ["example.system", "\\begin{pmatrix}a_{11}&a_{12}\\\\a_{21}&a_{22}\\end{pmatrix}\\begin{pmatrix}x_1\\\\x_2\\end{pmatrix}=\\begin{pmatrix}b_1\\\\b_2\\end{pmatrix}"],
                ["example.determinant", "\\begin{vmatrix}a&b\\\\c&d\\end{vmatrix}=ad-bc"],
                ["example.interest", "K_n=K_0\\left(1+\\frac{p}{100}\\right)^n"],
                ["example.energy", "E=mc^2"],
                ["example.fourier", "\\hat{f}(\\xi)=\\int_{-\\infty}^{\\infty}f(x)\\,\\mathrm{e}^{-2\\pi\\mathrm{i}x\\xi}\\,\\mathrm{d}x"]
            ]
        }
    ];

    /**
     * The brackets a matrix can have, by the name of their environment.
     */
    static BRACKETS = [
        ["pmatrix", "bracket.round", "(\\;)"], ["bmatrix", "bracket.square", "[\\;]"], ["Bmatrix", "bracket.curly", "\\{\\;\\}"],
        ["vmatrix", "bracket.bar", "|\\;|"], ["Vmatrix", "bracket.bars", "\\|\\;\\|"], ["matrix", "bracket.none", "\\cdot\\;\\cdot"]
    ];

    /**
     * Returns the entries of a group with everything a button needs.
     * @param {object} group - The group.
     * @returns {Array<object>} The entries ({ name, insert, show, isWide }).
     */
    static entries(group) {
        return group.entries.map(([key, insert, show]) => ({
            // a Greek letter goes by the name of its command
            name: key ? webexpress.webui.I18N.translate("kleenestar.math:name." + key) : insert.slice(1),
            insert,
            show: show ?? insert,
            isWide: !!group.isWide
        }));
    }

    /**
     * Finds entries by their name or command. Names beginning with the term come first.
     * @param {string} term - What is looked for.
     * @returns {Array<object>} The entries.
     */
    static find(term) {
        const plain = (text) => text.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase();
        const words = plain(term).split(/\s+/).filter(Boolean);
        const command = "\\" + words.join("").replace(/^\\/, "");
        const rank = (entry) => {
            const name = plain(entry.name);

            return name === words.join(" ") || entry.insert.toLowerCase() === command ? 0 : name.startsWith(words[0]) ? 1 : 2;
        };

        return words.length === 0 ? [] : this.GROUPS.flatMap((group) => this.entries(group))
            .filter((entry) => words.every((word) => plain(entry.name).includes(word) || entry.insert.toLowerCase().includes(word)))
            .map((entry, position) => ({ entry, position, rank: rank(entry) }))
            .sort((a, b) => a.rank - b.rank || a.position - b.position)
            .map((x) => x.entry);
    }

    /**
     * Writes an empty matrix.
     * @param {string} environment - The environment, which decides on the brackets.
     * @param {number} rows - The number of rows.
     * @param {number} columns - The number of columns.
     * @returns {string} What is inserted.
     */
    static matrix(environment, rows, columns) {
        const row = Array(columns).fill("#?").join("&");

        return `\\begin{${environment}}${Array(rows).fill(row).join("\\\\")}\\end{${environment}}`;
    }
};

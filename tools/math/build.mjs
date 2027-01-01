/**
 * Assembles the formula libraries of KleeneStar.Math from the published packages of KaTeX and MathLive.
 *
 *   npm pack katex@0.19.8 mathlive@0.112.1        (and unpack both)
 *   node tools/math/build.mjs <folder of katex> <folder of mathlive>
 *
 * The result is committed, so building the plugin needs neither Node.js nor a network:
 *
 *   Assets/katex     shows a formula: script, style sheet and the fonts of the browser
 *   Assets/mathlive  writes a formula: the editing field
 *   Fonts            draws a formula for the PDF: the same fonts, which symbol a command stands for and
 *                    the measures of TeX
 *
 * Another version than the ones named here is refused, and so is another license. For a new version,
 * change VERSIONS and NOTICE.txt and run the tests.
 */
import { copyFileSync, mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const VERSIONS = { katex: "0.19.8", mathlive: "0.112.1" };

/** The fonts the PDF is drawn from. */
const PRINTED = ["AMS-Regular", "Caligraphic-Regular", "Fraktur-Regular", "Main-Bold", "Main-Italic", "Main-Regular", "Math-BoldItalic", "Math-Italic",
    "SansSerif-Regular", "Script-Regular", "Size1-Regular", "Size2-Regular", "Size3-Regular", "Size4-Regular", "Typewriter-Regular"];

const here = dirname(fileURLToPath(import.meta.url));
const project = join(here, "../../src/KleeneStar.Math");
const [katex, mathlive] = process.argv.slice(2);

if (!katex || !mathlive) {
    console.error("node tools/math/build.mjs <folder of katex> <folder of mathlive>");
    process.exit(1);
}

for (const [folder, name] of [[katex, "katex"], [mathlive, "mathlive"]]) {
    const { name: found, version, license } = JSON.parse(readFileSync(join(folder, "package.json"), "utf8"));

    if (found !== name || version !== VERSIONS[name] || license !== "MIT") {
        throw new Error(`${folder}: expected ${name} ${VERSIONS[name]} under MIT, found ${found} ${version} under ${license}`);
    }
}

const empty = (folder) => {
    rmSync(folder, { recursive: true, force: true });
    mkdirSync(folder, { recursive: true });

    return folder;
};

// the browser: what shows a formula
const shown = empty(join(project, "Assets/katex"));
const style = readFileSync(join(katex, "dist/katex.min.css"), "utf8")
    // every browser that knows dialogs knows WOFF2
    .replace(/,url\([^)]+\.(?:woff|ttf)\) format\("(?:woff|truetype)"\)/g, "");
const named = [...style.matchAll(/url\(fonts\/([^)]+)\)/g)].map((x) => x[1]);

if (named.length !== 20 || named.some((x) => !x.endsWith(".woff2"))) {
    throw new Error("the style sheet of KaTeX names other fonts than expected: " + named.join(", "));
}

mkdirSync(join(shown, "fonts"));
named.forEach((x) => copyFileSync(join(katex, "dist/fonts", x), join(shown, "fonts", x)));
writeFileSync(join(shown, "katex.min.css"), style);
copyFileSync(join(katex, "dist/katex.min.js"), join(shown, "katex.min.js"));
copyFileSync(join(katex, "LICENSE"), join(shown, "LICENSE.txt"));
copyFileSync(join(here, "OFL.txt"), join(shown, "OFL.txt"));

// the browser: what writes one. Its fonts are those of KaTeX under the same names
const written = empty(join(project, "Assets/mathlive"));

copyFileSync(join(mathlive, "mathlive.min.js"), join(written, "mathlive.min.js"));
copyFileSync(join(mathlive, "LICENSE.txt"), join(written, "LICENSE.txt"));

// the server: what draws one for the PDF
const printed = empty(join(project, "Fonts"));

PRINTED.forEach((x) => copyFileSync(join(katex, "dist/fonts", `KaTeX_${x}.ttf`), join(printed, `KaTeX_${x}.ttf`)));

/**
 * Reads the symbols: what a command or a character stands for. A line is its mode, its font, its kind, the code
 * point in the font and the commands or characters that mean it.
 */
const source = readFileSync(join(katex, "src/symbols.ts"), "utf8");
const symbols = new Map();
const text = (literal) => JSON.parse(literal.replace(/\\u\{([0-9a-f]+)\}/gi, (_, x) => String.fromCodePoint(parseInt(x, 16))));

for (const [, mode, font, kind, code, name, typed] of source.matchAll(/^defineSymbol\((math|text), (main|ams), (\w+), ("(?:[^"\\]|\\.)+"), ("(?:[^"\\]|\\.)+")(, true)?\);/gm)) {
    const sign = text(code), key = [mode, font, kind, sign.codePointAt(0).toString(16)].join(" ");

    if ([...sign].length !== 1) {
        continue;
    }

    const names = symbols.get(key) ?? symbols.set(key, new Set()).get(key);

    names.add(text(name));

    if (typed) {
        names.add(sign);
    }
}

if (symbols.size < 300) {
    throw new Error("the symbols of KaTeX could not be read");
}

writeFileSync(join(printed, "symbols.txt"), [...symbols].map(([key, names]) => key + " " + [...names].join(" ")).join("\n") + "\n");

/** Reads the measures of TeX. A line is the font, the code point, depth, height, italic correction, skew and width. */
const { default: metrics } = await import("data:text/javascript;base64," + readFileSync(join(katex, "src/fontMetricsData.js")).toString("base64"));
const measures = PRINTED.flatMap((font) => Object.entries(metrics[font]).map(([code, values]) => [font, Number(code).toString(16), ...values].join(" ")));

writeFileSync(join(printed, "metrics.txt"), measures.join("\n") + "\n");

// the licenses
copyFileSync(join(here, "NOTICE.txt"), join(project, "Assets/NOTICE.txt"));

const licenses = join(here, "../../licenses");

writeFileSync(join(licenses, "katex.lic"), readFileSync(join(katex, "LICENSE")));
writeFileSync(join(licenses, "katex-fonts.lic"), readFileSync(join(here, "OFL.txt")));
writeFileSync(join(licenses, "mathlive.lic"), readFileSync(join(mathlive, "LICENSE.txt")));
writeFileSync(join(licenses, "KleeneStar.Math.lic"), readFileSync(join(here, "../../LICENSE")));

console.log(`${named.length} fonts for the browser, ${readdirSync(printed).length - 2} for the PDF, ${symbols.size} symbols, ${measures.length} measures`);

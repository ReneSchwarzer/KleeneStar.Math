![KleeneStar](https://raw.githubusercontent.com/kleenestar-project/.github/main/docs/assets/img/banner.png)

# KleeneStar.Math - Formulas in Texts

**KleeneStar.Math** is an optional plugin that writes and shows mathematical formulas in the texts of **KleeneStar**: fractions, roots, integrals, matrices, systems of equations. It is not part of the KleeneStar host: an installation that wants it installs the package.

## What It Offers

- **Two editor add-ons** - *Formula* (`ks-math`) with a line of its own, an alignment, a size and a number, and *Formula in the text* (`ks-math-inline`) within a sentence.
- **Written as it looks** - a formula is edited in its final form. A palette with more than 250 symbols, structures and ready examples can be searched by name or command; `/` makes a fraction, `^` a power, `sqrt` a root.
- **Matrices by picking their size** - brackets, rows and columns are changed with a click while the caret is in the matrix.
- **LaTeX for those who know it** - in a tab of its own, in step with the formula and with a preview. In the text `$x^2$` becomes a formula as soon as it is typed, and a formula copied as LaTeX is pasted as one.
- **On paper as well** - the PDF shows the formulas, drawn without a browser or another program. Formulas in the text are written as text there and need a current WebExpress.WebUI, see the limits in the concept.
- **In the customer portal too** - descriptions and comments of requests show formulas, and a customer can write them.
- **Works without the internet** - everything is part of the package. Nothing is loaded from another host.

## Installing

A Release build writes the package described by `KleeneStar.Math.spec`. The repository is cloned beside the workspace folder `KleeneStar`, which holds the repositories of the host (its `install.sh` and `install.ps1` create it); the project references name that folder:

```
git clone -b develop https://github.com/ReneSchwarzer/KleeneStar.Math.git
dotnet build KleeneStar/KleeneStar/src/KleeneStar -c Release
dotnet build KleeneStar.Math/src/KleeneStar.Math -c Release
```

Copy `KleeneStar.Math/pkg/Release/KleeneStar.Math.<version>.wxp` into the `packages` folder of the server. There is nothing to configure. The host and the package have to come from the same state of the sources. The first build provides the packager, which is part of every WebExpress host; packing runs on Windows.

Without the package, removed or not active, the texts show their formulas as LaTeX, on the page and in the PDF. They are drawn again as soon as the plugin is back.

## For Developers

| Path                                | Content
|-------------------------------------|--------------------------------------------------------------
| `KleeneStar.Math.spec`              | The WebExpress package
| `licenses`                          | The licenses the package carries
| `tools/math`                        | Takes the libraries and fonts over from their npm packages
| `src/KleeneStar.Math/Assets/katex`  | KaTeX, which shows a formula, committed
| `src/KleeneStar.Math/Assets/mathlive`| MathLive, which writes one, committed
| `src/KleeneStar.Math/Assets/js`     | The add-ons, the field of their settings, the palette and what the editor does with formulas
| `src/KleeneStar.Math/WebFormula`    | Reads, sets and draws a formula for the PDF
| `src/KleeneStar.Math/WebReport`     | The formula in the PDF
| `src/KleeneStar.Math.Test`          | Tests

```
dotnet build KleeneStar.Math/src/KleeneStar.Math.slnx
KleeneStar.Math/src/KleeneStar.Math.Test/bin/Debug/net11.0/KleeneStar.Math.Test.exe
node --test KleeneStar.Math/src/KleeneStar.Math.Test/Assets/editor.addon.math.test.mjs
```

The concept is in [docs/kleenestar.math.md](docs/kleenestar.math.md).

## Legal & Licensing

**KleeneStar.Math** is released under the `MIT License`. It brings along [KaTeX](https://katex.org) and [MathLive](https://mathlive.io), both under the `MIT License`, and the fonts of KaTeX under the `SIL Open Font License 1.1`; `src/KleeneStar.Math/Assets/NOTICE.txt` lists them. This project is not affiliated with either.

# AI transparency notice

Parts of this software, its documentation, and its assets were created with the assistance of AI-based tools, including large language models. AI-assisted contributions are reviewed by the project maintainer before they are included.

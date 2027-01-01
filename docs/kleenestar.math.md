![KleeneStar](https://raw.githubusercontent.com/kleenestar-project/.github/main/docs/assets/img/banner.png)

# KleeneStar Formulas

**KleeneStar.Math** (plugin id `kleenestar.math`) adds two editor add-ons to the texts of KleeneStar: *Formula* (`ks-math`), a block with a line of its own, and *Formula in the text* (`ks-math-inline`).

The plugin is optional. The KleeneStar host does not reference it, and neither the solution, the container image nor the install scripts of KleeneStar know it; it is installed as the package `KleeneStar.Math.spec` describes. It depends on the core only and changes nothing in it. It serves the customer portal too, if that is active.

## A formula is its LaTeX

The document stores what the author wrote, as settings of the add-on, and nothing drawn. A formula can therefore be read without the plugin, compared between versions, copied to another program and drawn by a later version of the plugin.

|Setting|Add-on   |Meaning
|-------|---------|------------------------------------------------------
|`latex`|both     |The formula, without the dollars around it
|`align`|`ks-math`|`left`, `center` or `right`
|`size` |`ks-math`|The size in percent of the text, from 50 to 300 in steps of ten; 100 is the usual one
|`tag`  |`ks-math`|The number beside the formula, without its brackets; blank for none

The LaTeX stays as it was typed. What the editing field writes is brought to commands other programs know as well (`\differentialD` becomes `\mathrm{d}`).

|Who                |Draws it with
|-------------------|------------------------------------------------------
|The page, the editor|KaTeX, loaded by pages that show a formula
|The dialog         |MathLive, loaded with the first dialog; its formula can be edited
|The PDF            |`WebFormula`, a renderer of the plugin for the server

A formula that cannot be drawn is shown as its LaTeX, underlined on the page, as code in the PDF.

## Ways to a formula

- the library of add-ons behind the *+* of the toolbar, which is the only place that offers them
- typing `$x^2$`, or `$$x^2$$` in a line of its own; undoing brings the typed text back
- pasting LaTeX that is a formula and nothing else: `$…$`, `$$…$$`, `\(…\)`, `\[…\]` or an environment
- the pen in the frame of a formula, or a double click on it, opens it again; the gear holds alignment, size and number

Between two dollars only what looks like a formula is taken for one: a single letter, or something with one of ``\ ^ _ = { } < > + *``. *5$ and 7$* stays a text, and nothing is converted within code.

## The dialog

Two tabs show the same formula at any time: *Formula* as it looks, *LaTeX* as it is stored, with a preview. The palette serves the tab that is open, and the browser remembers which one that was.

The palette holds the groups *Structures*, *Matrices*, *Greek*, *Operators*, *Relations*, *Arrows*, *Sets and logic*, *Functions*, *Accents and fonts* and *Examples*. The search goes over all of them by name and command; Enter inserts the first hit. Every button names its command, so the palette teaches what can be typed.

In a matrix, a case distinction or a group of equations a second toolbar adds and deletes rows and columns and changes the brackets.

|Key                 |Effect
|--------------------|-------------------------------------------------------
|`/` `^` `_`         |Fraction, superscript, subscript
|`sqrt`, `sum`, `alpha`, …|The structure or sign of that name
|`\`                 |A LaTeX command, ended with Enter
|Tab, arrow keys     |The next place to fill in
|Enter               |Takes the formula over; adds a row within a matrix
|Ctrl+Enter          |Takes the formula over, wherever the caret is
|Escape              |Closes the dialog; ends the search first

What is typed as LaTeX shows in the preview at once. A mistake is named with the place it begins at, while the last formula that could be drawn stays, faded. If the editing field cannot be loaded, the tab of the LaTeX remains.

A formula in the text follows the size of its text and has no options, so its frame shows the pen only.

|Part                          |Task
|------------------------------|---------------------------------------------
|`kleenestar.math.library.js`  |Loads KaTeX and MathLive, draws a formula
|`kleenestar.math.palette.js`  |The groups and their entries, the search
|`kleenestar.math.field.js`    |The field of the dialog and the palette as it is seen
|`editor/addons/math.js`       |Registers the add-ons; the controller that draws them
|`editor/plugins/math.js`      |The dollars, the clipboard, the double click
|`MathAddonMetaFragment`       |Names the folder of the libraries in a `<meta>` element
|`FormulaPdfAddon`, `InlineFormulaPdfAddon`|The formula in the PDF

An entry of the palette is a line in `GROUPS` and its name in both languages (`name.…`). The tests draw every entry with KaTeX and with the renderer of the PDF.

## In the PDF

The server has no browser. `WebFormula` reads the LaTeX (`FormulaParser`), sets it by the rules of TeX with the measures of KaTeX (`FormulaLayout`) and draws the outlines of the same fonts (`FormulaPicture`) as a picture with 288 dots per inch, without a package or a program of the system. A formula wider than the line is set smaller.

Within a text the PDF of the framework holds no picture. A formula there is written as text, with its variables italic and its powers raised; a fraction becomes *a/b*. A large one belongs in a line of its own.

A formula comes from whoever may write a text, so its depth, its parts and the pixels of its picture are limited.

## Safe and offline

KaTeX is called without trust: a formula brings no address, no picture, no style and no attribute of its own, and a definition is known to its own formula only. Nothing is loaded from another host; fonts and libraries come from the installation. MathLive speaks no formula aloud and plays no sounds.

## The libraries

`tools/math/build.mjs` takes KaTeX, MathLive and the fonts over from their npm packages. The result is committed, so building the plugin needs neither Node.js nor a network.

```
npm pack katex@0.19.8 mathlive@0.112.1
node tools/math/build.mjs <unpacked katex> <unpacked mathlive>
```

The script refuses another version than it was written for and a license other than MIT. For a new version change the numbers in it and run the tests: the toolbar of the matrix asks MathLive for the environment of the caret in a way that is not part of its interface.

## Limits

- Chemical formulas (`\ce`) and commands of LaTeX packages KaTeX does not know are not supported.
- **A formula in the text needs a WebExpress.WebUI whose `EditorState` hands add-ons within a line to the PDF plugins.** An older build hands over blocks only, and the PDF leaves the formula out without a notice.
- In the PDF it is text, see above. Signs the fonts of the PDF lack are written by their name, such as *alpha*.
- Mails and plain text, such as the cards and lists of KleeneStar and its portal, show no formula, and the search does not find one.
- Without the plugin - removed or not active - a text keeps its formulas, and the core shows their LaTeX in their place, on the page, in the editor, in the portal and in the PDF (`kleenestar.editoraddons.md`, *Without its plugin*). They cannot be edited then. An older core shows nothing.

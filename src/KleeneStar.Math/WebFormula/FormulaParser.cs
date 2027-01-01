using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// A formula that cannot be drawn: it is not complete, or uses something only the browser knows.
    /// </summary>
    /// <param name="message">What is wrong, for a developer.</param>
    internal sealed class FormulaException(string message) : Exception(message);

    /// <summary>
    /// Reads a formula written in LaTeX into its parts.
    /// </summary>
    /// <remarks>
    /// The browser shows a formula with KaTeX; this is for paper. It knows what the formula editor writes and
    /// what is common beyond it, the same commands under the same names. Whatever it does not know ends in a
    /// <see cref="FormulaException"/>, and the formula is printed as it was written: a formula with a part
    /// missing would be a wrong one.
    /// </remarks>
    internal sealed class FormulaParser
    {
        /// <summary>
        /// How deep parts may stand within each other, and how many there may be. A formula somebody would
        /// write stays far below.
        /// </summary>
        private const int MaxDepth = 60;
        private const int MaxParts = 20000;

        private static readonly Dictionary<string, FormulaFace> _faces = new()
        {
            ["mathrm"] = FormulaFace.Roman, ["mathup"] = FormulaFace.Roman, ["mathbf"] = FormulaFace.Bold, ["mathit"] = FormulaFace.Italic, ["mathnormal"] = FormulaFace.Normal,
            ["boldsymbol"] = FormulaFace.BoldSymbol, ["bm"] = FormulaFace.BoldSymbol, ["bold"] = FormulaFace.Bold, ["pmb"] = FormulaFace.BoldSymbol,
            ["mathbb"] = FormulaFace.Blackboard, ["Bbb"] = FormulaFace.Blackboard, ["mathcal"] = FormulaFace.Calligraphic, ["mathfrak"] = FormulaFace.Fraktur,
            ["frak"] = FormulaFace.Fraktur, ["mathscr"] = FormulaFace.Script, ["mathsf"] = FormulaFace.SansSerif, ["mathtt"] = FormulaFace.Typewriter
        };

        private static readonly Dictionary<string, FormulaFace> _textFaces = new()
        {
            ["text"] = FormulaFace.Roman, ["textrm"] = FormulaFace.Roman, ["textnormal"] = FormulaFace.Roman, ["textup"] = FormulaFace.Roman, ["mbox"] = FormulaFace.Roman,
            ["hbox"] = FormulaFace.Roman, ["textbf"] = FormulaFace.Bold, ["textit"] = FormulaFace.Italic, ["emph"] = FormulaFace.Italic,
            ["textsf"] = FormulaFace.SansSerif, ["texttt"] = FormulaFace.Typewriter
        };

        private static readonly Dictionary<string, FormulaFace> _formerFaces = new()
        {
            ["rm"] = FormulaFace.Roman, ["bf"] = FormulaFace.Bold, ["it"] = FormulaFace.Italic, ["sf"] = FormulaFace.SansSerif, ["tt"] = FormulaFace.Typewriter,
            ["cal"] = FormulaFace.Calligraphic
        };

        private static readonly Dictionary<string, FormulaStyle> _styles = new()
        {
            ["displaystyle"] = FormulaStyle.Display, ["textstyle"] = FormulaStyle.Text, ["scriptstyle"] = FormulaStyle.Script, ["scriptscriptstyle"] = FormulaStyle.Tiny
        };

        private static readonly Dictionary<string, double> _spaces = new()
        {
            [","] = 3 / 18d, ["thinspace"] = 3 / 18d, [":"] = 4 / 18d, [">"] = 4 / 18d, ["medspace"] = 4 / 18d, [";"] = 5 / 18d, ["thickspace"] = 5 / 18d,
            ["!"] = -3 / 18d, ["negthinspace"] = -3 / 18d, ["negmedspace"] = -4 / 18d, ["negthickspace"] = -5 / 18d,
            [" "] = 0.25, ["space"] = 0.25, ["nobreakspace"] = 0.25, ["enspace"] = 0.5, ["enskip"] = 0.5, ["quad"] = 1, ["qquad"] = 2
        };

        private static readonly Dictionary<string, (int Code, bool Wide)> _accents = new()
        {
            ["hat"] = (0x2C6, false), ["tilde"] = (0x2DC, false), ["bar"] = (0x2C9, false), ["vec"] = (0x20D7, false), ["dot"] = (0x2D9, false), ["ddot"] = (0xA8, false),
            ["acute"] = (0x2CA, false), ["grave"] = (0x2CB, false), ["check"] = (0x2C7, false), ["breve"] = (0x2D8, false), ["mathring"] = (0x2DA, false),
            ["widehat"] = (0x2C6, true), ["widetilde"] = (0x2DC, true)
        };

        private static readonly Dictionary<string, (FormulaCover Cover, bool Above)> _covers = new()
        {
            ["overline"] = (FormulaCover.Line, true), ["underline"] = (FormulaCover.Line, false), ["overbrace"] = (FormulaCover.Brace, true), ["underbrace"] = (FormulaCover.Brace, false),
            ["overrightarrow"] = (FormulaCover.RightArrow, true), ["overleftarrow"] = (FormulaCover.LeftArrow, true), ["overleftrightarrow"] = (FormulaCover.BothArrow, true),
            ["underrightarrow"] = (FormulaCover.RightArrow, false), ["underleftarrow"] = (FormulaCover.LeftArrow, false), ["underleftrightarrow"] = (FormulaCover.BothArrow, false)
        };

        private static readonly Dictionary<string, int> _arrows = new()
        {
            ["xrightarrow"] = 0x2192, ["xleftarrow"] = 0x2190, ["xleftrightarrow"] = 0x2194, ["xRightarrow"] = 0x21D2, ["xLeftarrow"] = 0x21D0,
            ["xLeftrightarrow"] = 0x21D4, ["xmapsto"] = 0x21A6
        };

        private static readonly Dictionary<string, FormulaKind> _kinds = new()
        {
            ["mathord"] = FormulaKind.Ordinary, ["mathbin"] = FormulaKind.Binary, ["mathrel"] = FormulaKind.Relation, ["mathopen"] = FormulaKind.Opening,
            ["mathclose"] = FormulaKind.Closing, ["mathpunct"] = FormulaKind.Punctuation, ["mathinner"] = FormulaKind.Inner
        };

        private static readonly Dictionary<string, FormulaStrike> _strikes = new()
        {
            ["cancel"] = FormulaStrike.Up, ["bcancel"] = FormulaStrike.Down, ["xcancel"] = FormulaStrike.Cross, ["sout"] = FormulaStrike.Level
        };

        /// <summary>
        /// The brackets that can grow, by the ways to write them. Two arrows and the signs that look alike
        /// stand for the same one.
        /// </summary>
        private static readonly Dictionary<string, string> _brackets = new()
        {
            ["."] = "", ["("] = "(", [")"] = ")", ["["] = "[", ["]"] = "]", ["|"] = "|", ["/"] = "/", ["<"] = "⟨", [">"] = "⟩", ["⟨"] = "⟨", ["⟩"] = "⟩",
            ["⌊"] = "⌊", ["⌋"] = "⌋", ["⌈"] = "⌈", ["⌉"] = "⌉", ["‖"] = "‖", ["∣"] = "|", ["∥"] = "‖",
            ["\\{"] = "{", ["\\}"] = "}", ["\\|"] = "‖", ["\\lbrace"] = "{", ["\\rbrace"] = "}", ["\\lbrack"] = "[", ["\\rbrack"] = "]", ["\\lparen"] = "(", ["\\rparen"] = ")",
            ["\\langle"] = "⟨", ["\\rangle"] = "⟩", ["\\lang"] = "⟨", ["\\rang"] = "⟩", ["\\lt"] = "⟨", ["\\gt"] = "⟩",
            ["\\lfloor"] = "⌊", ["\\rfloor"] = "⌋", ["\\lceil"] = "⌈", ["\\rceil"] = "⌉", ["\\lgroup"] = "(", ["\\rgroup"] = ")",
            ["\\vert"] = "|", ["\\lvert"] = "|", ["\\rvert"] = "|", ["\\mid"] = "|", ["\\Vert"] = "‖", ["\\lVert"] = "‖", ["\\rVert"] = "‖", ["\\parallel"] = "‖",
            ["\\backslash"] = "\\", ["\\uparrow"] = "↑", ["\\downarrow"] = "↓", ["\\updownarrow"] = "↕", ["\\Uparrow"] = "⇑", ["\\Downarrow"] = "⇓", ["\\Updownarrow"] = "⇕"
        };

        private static readonly Dictionary<string, (string Opening, string Closing, FormulaArrayLayout Layout)> _arrays = new()
        {
            ["matrix"] = ("", "", FormulaArrayLayout.Matrix), ["pmatrix"] = ("(", ")", FormulaArrayLayout.Matrix), ["bmatrix"] = ("[", "]", FormulaArrayLayout.Matrix),
            ["Bmatrix"] = ("{", "}", FormulaArrayLayout.Matrix), ["vmatrix"] = ("|", "|", FormulaArrayLayout.Matrix), ["Vmatrix"] = ("‖", "‖", FormulaArrayLayout.Matrix),
            ["array"] = ("", "", FormulaArrayLayout.Matrix), ["darray"] = ("", "", FormulaArrayLayout.Matrix),
            ["smallmatrix"] = ("", "", FormulaArrayLayout.Small), ["subarray"] = ("", "", FormulaArrayLayout.Small),
            ["cases"] = ("{", "", FormulaArrayLayout.Cases), ["rcases"] = ("", "}", FormulaArrayLayout.Cases),
            ["dcases"] = ("{", "", FormulaArrayLayout.LargeCases), ["drcases"] = ("", "}", FormulaArrayLayout.LargeCases),
            ["aligned"] = ("", "", FormulaArrayLayout.Aligned), ["align"] = ("", "", FormulaArrayLayout.Aligned), ["split"] = ("", "", FormulaArrayLayout.Aligned),
            ["alignat"] = ("", "", FormulaArrayLayout.Aligned), ["alignedat"] = ("", "", FormulaArrayLayout.Aligned), ["eqnarray"] = ("", "", FormulaArrayLayout.Aligned),
            ["gathered"] = ("", "", FormulaArrayLayout.Lines), ["gather"] = ("", "", FormulaArrayLayout.Lines), ["equation"] = ("", "", FormulaArrayLayout.Lines),
            ["lines"] = ("", "", FormulaArrayLayout.Lines), ["multline"] = ("", "", FormulaArrayLayout.Lines)
        };

        private static readonly Dictionary<string, int> _colors = new(StringComparer.OrdinalIgnoreCase)
        {
            ["black"] = 0x000000, ["white"] = 0xFFFFFF, ["red"] = 0xFF0000, ["orange"] = 0xFFA500, ["yellow"] = 0xFFFF00, ["lime"] = 0x00FF00, ["green"] = 0x008000,
            ["teal"] = 0x008080, ["cyan"] = 0x00FFFF, ["blue"] = 0x0000FF, ["navy"] = 0x000080, ["indigo"] = 0x4B0082, ["purple"] = 0x800080, ["magenta"] = 0xFF00FF,
            ["pink"] = 0xFFC0CB, ["brown"] = 0xA52A2A, ["maroon"] = 0x800000, ["olive"] = 0x808000, ["gray"] = 0x808080, ["grey"] = 0x808080, ["darkgray"] = 0xA9A9A9, ["lightgray"] = 0xD3D3D3
        };

        private readonly Totals _totals;
        private readonly int _depth;
        private string _source;
        private int _position;
        private FormulaFace _face;

        /// <summary>
        /// What is counted over a whole formula.
        /// </summary>
        private sealed class Totals
        {
            /// <summary>Gets or sets the number of parts read.</summary>
            public int Parts { get; set; }

            /// <summary>Gets or sets the label the formula carries in itself.</summary>
            public FormulaNode Label { get; set; }
        }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="source">What is read.</param>
        /// <param name="face">The typeface.</param>
        /// <param name="depth">How many parts it stands within.</param>
        /// <param name="totals">What is counted over the whole formula.</param>
        private FormulaParser(string source, FormulaFace face, int depth, Totals totals)
        {
            _source = source;
            _face = face;
            _depth = depth;
            _totals = totals;
        }

        /// <summary>
        /// Reads a formula.
        /// </summary>
        /// <param name="latex">The formula.</param>
        /// <returns>Its parts, and the label it carries in itself; null for none.</returns>
        /// <exception cref="FormulaException">The formula cannot be drawn.</exception>
        public static (FormulaNode Formula, FormulaNode Label) Parse(string latex)
        {
            var totals = new Totals();
            var parser = new FormulaParser(latex ?? string.Empty, FormulaFace.Normal, 0, totals);
            var formula = parser.ReadAll();

            return (formula, totals.Label);
        }

        /// <summary>
        /// Returns a text as it stands, in which no command is looked for.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The part.</returns>
        public static FormulaNode Plain(string text)
        {
            return new FormulaGroup([.. text.EnumerateRunes().Select(x => Rune.IsWhiteSpace(x) ? new FormulaSpace(0.25) : Letter(x.ToString(), FormulaFace.Roman))]);
        }

        /// <summary>
        /// Returns a letter or sign of a text.
        /// </summary>
        /// <param name="character">The character.</param>
        /// <param name="face">The typeface.</param>
        /// <returns>The part.</returns>
        private static FormulaNode Letter(string character, FormulaFace face)
        {
            if (char.IsAscii(character[0]))
            {
                return new FormulaSign(character is "'" ? 0x2019 : character[0], FormulaKind.Ordinary, face);
            }

            return Composed(character, face) ?? (FormulaSymbols.Find(character, true) is FormulaSign sign
                ? sign with { Face = face }
                : new FormulaSign(char.ConvertToUtf32(character, 0), FormulaKind.Ordinary, face));
        }

        /// <summary>
        /// Reads a part that is given as text.
        /// </summary>
        /// <param name="source">The text.</param>
        /// <returns>The part.</returns>
        private FormulaNode ReadPart(string source)
        {
            return new FormulaParser(source, _face, Deeper(), _totals).ReadAll();
        }

        /// <summary>
        /// Returns the depth of what stands within this part.
        /// </summary>
        /// <returns>The depth.</returns>
        private int Deeper()
        {
            return _depth < MaxDepth ? _depth + 1 : throw new FormulaException("nested too deep");
        }

        /// <summary>
        /// Reads everything there is.
        /// </summary>
        /// <returns>The parts.</returns>
        private FormulaGroup ReadAll()
        {
            var group = ReadList();

            return _position >= _source.Length ? group : throw new FormulaException($"unexpected {Peek()} at {_position}");
        }

        /// <summary>
        /// Reads parts up to the end of what they stand in, which is left there.
        /// </summary>
        /// <returns>The parts.</returns>
        private FormulaGroup ReadList()
        {
            var parts = new List<FormulaNode>();
            var face = _face;

            while (Peek() is { } token && token is not ("}" or "&" or "\\\\" or "\\cr" or "\\newline" or "\\end" or "\\right" or "\\middle" or "\\mright"))
            {
                if (++_totals.Parts > MaxParts)
                {
                    throw new FormulaException("too many parts");
                }

                if (ReadWithScripts() is { } part)
                {
                    parts.Add(part);
                }
            }

            // a typeface of former times holds to the end of the group
            _face = face;

            return new FormulaGroup(parts);
        }

        /// <summary>
        /// Reads a part and what stands at its upper and lower corner.
        /// </summary>
        /// <returns>The part; null for something that is not shown.</returns>
        private FormulaNode ReadWithScripts()
        {
            var body = Peek() is "^" or "_" or "'" or "’" or "′" ? null : ReadSingle();
            var start = _position;
            FormulaNode above = null;
            FormulaNode below = null;
            bool? limits = null;
            var primes = new List<FormulaNode>();

            if (body is FormulaSpace or FormulaStyled)
            {
                return body;
            }

            while (true)
            {
                switch (Peek())
                {
                    case "\\limits":
                        Next();
                        limits = true;
                        continue;
                    case "\\nolimits":
                        Next();
                        limits = false;
                        continue;
                    case "'" or "’" or "′":
                        Next();
                        primes.Add(FormulaSymbols.Find("\\prime", false));
                        continue;
                    case "^" when above is null:
                        Next();
                        above = ReadArgument();
                        continue;
                    case "_" when below is null:
                        Next();
                        below = ReadArgument();
                        continue;
                    case "^" or "_":
                        throw new FormulaException("two exponents or two indices");
                }

                break;
            }

            if (primes.Count > 0)
            {
                above = new FormulaGroup(above is null ? primes : [.. primes, above]);
            }

            if (above is null && below is null)
            {
                if (body is null && _position == start && Peek() is "^" or "_")
                {
                    throw new FormulaException("an index of nothing");
                }

                return body;
            }

            return new FormulaScripts(body, above, below, limits);
        }

        /// <summary>
        /// Reads an argument: a group or a single part.
        /// </summary>
        /// <returns>The argument.</returns>
        private FormulaNode ReadArgument()
        {
            return Peek() switch
            {
                null or "}" or "&" or "\\\\" or "^" or "_" or "\\end" or "\\right" => throw new FormulaException("an argument is missing"),
                "{" => ReadGroup(),
                _ => ReadSingle() ?? throw new FormulaException("an argument is missing")
            };
        }

        /// <summary>
        /// Reads an argument in another typeface.
        /// </summary>
        /// <param name="face">The typeface.</param>
        /// <returns>The argument.</returns>
        private FormulaNode ReadArgument(FormulaFace face)
        {
            var former = _face;

            _face = face;

            var argument = ReadArgument();

            _face = former;

            return argument;
        }

        /// <summary>
        /// Reads the parts between two curly brackets.
        /// </summary>
        /// <returns>The parts.</returns>
        private FormulaNode ReadGroup()
        {
            var content = ReadRaw();

            return ReadPart(content);
        }

        /// <summary>
        /// Reads a single part.
        /// </summary>
        /// <returns>The part; null for something that is not shown.</returns>
        private FormulaNode ReadSingle()
        {
            var token = Peek();

            if (token == "{")
            {
                return ReadGroup();
            }

            Next();

            return token.Length > 1 && token[0] == '\\' ? ReadCommand(token[1..]) : ReadCharacter(token);
        }

        /// <summary>
        /// Returns what a character stands for.
        /// </summary>
        /// <param name="character">The character.</param>
        /// <returns>The part.</returns>
        private FormulaNode ReadCharacter(string character)
        {
            var code = char.ConvertToUtf32(character, 0);

            if (character == "~")
            {
                return new FormulaSpace(0.25);
            }

            if (char.IsAsciiLetterOrDigit(character[0]))
            {
                return new FormulaSign(code, FormulaKind.Ordinary, _face);
            }

            return FormulaSymbols.Find(character, false) is { } sign
                ? InFace(sign)
                : Composed(character, _face == FormulaFace.Normal ? FormulaFace.Roman : _face) ?? new FormulaSign(code, FormulaKind.Ordinary, FormulaFace.Roman);
        }

        /// <summary>
        /// Returns a letter that carries an accent as the letter and its accent, since the fonts hold them
        /// one by one.
        /// </summary>
        /// <param name="character">The character.</param>
        /// <param name="face">The typeface.</param>
        /// <returns>The part; null for a character without an accent.</returns>
        private static FormulaNode Composed(string character, FormulaFace face)
        {
            var parts = character.Normalize(NormalizationForm.FormD);
            var accent = parts.Length != 2 ? 0 : parts[1] switch
            {
                '\u0300' => 0x2CB, '\u0301' => 0x2CA, '\u0302' => 0x2C6, '\u0303' => 0x2DC, '\u0304' => 0x2C9, '\u0306' => 0x2D8, '\u0307' => 0x2D9, '\u0308' => 0xA8,
                '\u030A' => 0x2DA, '\u030C' => 0x2C7,
                _ => 0
            };

            return accent == 0 ? null : new FormulaAccent(new FormulaSign(parts[0], FormulaKind.Ordinary, face), accent, false, null);
        }

        /// <summary>
        /// Returns a sign in the typeface that is set.
        /// </summary>
        /// <param name="sign">The sign.</param>
        /// <returns>The sign.</returns>
        private FormulaNode InFace(FormulaNode sign)
        {
            return sign is FormulaSign known && _face != FormulaFace.Normal ? known with { Face = _face } : sign;
        }

        /// <summary>
        /// Reads what a command does.
        /// </summary>
        /// <param name="name">The command without its backslash.</param>
        /// <returns>The part; null for something that is not shown.</returns>
        private FormulaNode ReadCommand(string name)
        {
            if (FormulaSymbols.Macros.TryGetValue(name, out var meaning))
            {
                _source = meaning + _source[_position..];
                _position = 0;
                _totals.Parts++;

                return ReadSingle();
            }

            if (_faces.TryGetValue(name, out var face))
            {
                return ReadArgument(face);
            }

            if (_textFaces.TryGetValue(name, out var textFace))
            {
                return ReadText(ReadRaw(), textFace);
            }

            if (_formerFaces.TryGetValue(name, out var formerFace))
            {
                _face = formerFace;

                return null;
            }

            if (_styles.TryGetValue(name, out var style))
            {
                return new FormulaStyled(style);
            }

            if (_spaces.TryGetValue(name, out var space))
            {
                return new FormulaSpace(space);
            }

            if (_accents.TryGetValue(name, out var accent))
            {
                return new FormulaAccent(ReadArgument(), accent.Code, accent.Wide, name);
            }

            if (_covers.TryGetValue(name, out var cover))
            {
                return new FormulaCovered(ReadArgument(), cover.Cover, cover.Above);
            }

            if (_arrows.TryGetValue(name, out var arrow))
            {
                var below = ReadOptional();

                return new FormulaLongArrow(arrow, ReadArgument(), below is null ? null : ReadPart(below));
            }

            if (_kinds.TryGetValue(name, out var kind))
            {
                return new FormulaOfKind(kind, ReadArgument());
            }

            if (_strikes.TryGetValue(name, out var strike))
            {
                return new FormulaStruck(ReadArgument(), strike);
            }

            if (FormulaSymbols.Functions.TryGetValue(name, out var limits))
            {
                return new FormulaFunction(new FormulaGroup([.. name.Select(x => new FormulaSign(x, FormulaKind.Ordinary, FormulaFace.Roman))]), limits);
            }

            switch (name)
            {
                case "frac" or "cfrac" or "dfrac" or "tfrac":
                    if (name == "cfrac")
                    {
                        ReadOptional();
                    }

                    return new FormulaFraction(ReadArgument(), ReadArgument(), true, name switch { "frac" => null, "tfrac" => FormulaStyle.Text, _ => FormulaStyle.Display }, null, null);
                case "binom" or "dbinom" or "tbinom":
                    return new FormulaFraction(ReadArgument(), ReadArgument(), false, name switch { "binom" => null, "tbinom" => FormulaStyle.Text, _ => FormulaStyle.Display }, "(", ")");
                case "sqrt":
                    var degree = ReadOptional();

                    return new FormulaRoot(ReadArgument(), degree is null ? null : ReadPart(degree));
                case "left" or "mleft":
                    return ReadFence();
                case "begin":
                    return ReadArray(ReadRaw());
                case "substack":
                    return new FormulaParser(ReadRaw(), _face, Deeper(), _totals).ReadRows("subarray", "", null);
                case "operatorname":
                    var isStarred = Peek() == "*" && Next() is not null;

                    return new FormulaFunction(ReadArgument(FormulaFace.Roman), isStarred);
                case "mathop":
                    return new FormulaFunction(ReadArgument(), true);
                case "not":
                    return new FormulaStruck(ReadArgument(), FormulaStrike.Not);
                case "overset" or "stackrel":
                    var above = ReadArgument();
                    var stack = new FormulaStack(ReadArgument(), above, null);

                    return name == "stackrel" ? new FormulaOfKind(FormulaKind.Relation, stack) : stack;
                case "underset":
                    var beneath = ReadArgument();

                    return new FormulaStack(ReadArgument(), null, beneath);
                case "dots":
                    // the dots of a sum stand higher than those of a list
                    var next = Peek() is { } token ? FormulaSymbols.Find(token, false) : null;

                    return next is FormulaSign { Kind: FormulaKind.Binary or FormulaKind.Relation }
                        ? new FormulaOfKind(FormulaKind.Inner, FormulaSymbols.Find("\\@cdots", false))
                        : FormulaSymbols.Find("\\ldots", false);
                case "rule":
                    ReadOptional();

                    return new FormulaRule(ReadSize(ReadRaw()), ReadSize(ReadRaw()));
                case "dddot" or "ddddot":
                    return new FormulaStack(ReadArgument(), new FormulaGroup([.. Enumerable.Repeat(new FormulaSign('.', FormulaKind.Ordinary), name.Length - 2)]), null);
                case "bmod":
                    return new FormulaOfKind(FormulaKind.Binary, Word("mod"));
                case "pmod" or "mod" or "pod":
                    return ReadModulo(name);
                case "boxed" or "fbox":
                    return new FormulaFramed(name == "fbox" ? ReadText(ReadRaw(), FormulaFace.Roman) : ReadArgument());
                case "phantom" or "hphantom" or "vphantom":
                    return new FormulaPhantom(ReadArgument(), false, name != "vphantom", name != "hphantom");
                case "smash":
                    return new FormulaPhantom(ReadArgument(), true, true, false);
                case "mathrlap":
                    return new FormulaPhantom(ReadArgument(), true, false, true);
                case "mathstrut":
                    return new FormulaPhantom(FormulaSymbols.Find("(", false), false, false, true);
                case "textcolor":
                    var color = ReadColor();

                    return new FormulaColored(ReadArgument(), color, false);
                case "color":
                    var following = ReadColor();

                    return new FormulaColored(ReadList(), following, false);
                case "colorbox":
                    var behind = ReadColor();

                    return new FormulaColored(ReadText(ReadRaw(), FormulaFace.Roman), behind, true);
                case "hspace" or "mspace":
                    if (Peek() == "*")
                    {
                        Next();
                    }

                    return new FormulaSpace(ReadSize(ReadRaw()));
                case "kern" or "mkern" or "hskip" or "mskip":
                    return new FormulaSpace(ReadSize(ReadWritten()));
                case "placeholder":
                    ReadOptional();

                    var content = ReadRaw();

                    return new FormulaColored(content.Length == 0 ? FormulaSymbols.Find("\\square", false) : ReadPart(content), 0x808080, false);
                case "tag":
                    var isPlain = Peek() == "*" && Next() is not null;
                    var label = ReadRaw();

                    _totals.Label = ReadText(isPlain ? label : $"({label})", FormulaFace.Roman);

                    return null;
                case "label":
                    ReadRaw();

                    return null;
                case "notag" or "nonumber" or "allowbreak" or "nobreak" or "relax" or "normalsize" or "strut" or "ensuremath":
                    return null;
            }

            if (ReadSized(name) is { } bracket)
            {
                return bracket;
            }

            return FormulaSymbols.Find("\\" + name, false) is { } sign ? InFace(sign) : throw new FormulaException($"unknown command {name}");
        }

        /// <summary>
        /// Reads a bracket of a chosen size, such as <c>\Bigl(</c>.
        /// </summary>
        /// <param name="name">The command.</param>
        /// <returns>The bracket; null for another command.</returns>
        private FormulaBracket ReadSized(string name)
        {
            foreach (var (prefix, size) in new[] { ("bigg", 3), ("Bigg", 4), ("big", 1), ("Big", 2) })
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal) && name[prefix.Length..] is "" or "l" or "r" or "m" && name.Length - prefix.Length is 0 or 1)
                {
                    return new FormulaBracket(ReadBracket(), size, name[prefix.Length..] switch
                    {
                        "l" => FormulaKind.Opening,
                        "r" => FormulaKind.Closing,
                        "m" => FormulaKind.Relation,
                        _ => FormulaKind.Ordinary
                    });
                }
            }

            return null;
        }

        /// <summary>
        /// Reads one of the forms of <c>mod</c> that take what the remainder is of.
        /// </summary>
        /// <param name="name">The command.</param>
        /// <returns>The part.</returns>
        private FormulaGroup ReadModulo(string name)
        {
            var modulus = ReadArgument();
            FormulaNode[] parts = name == "pod" ? [modulus] : [Word("mod"), new FormulaSpace(6 / 18d), modulus];

            return new FormulaGroup(name == "mod"
                ? [new FormulaSpace(0.667), .. parts]
                : [new FormulaSpace(0.444), FormulaSymbols.Find("(", false), .. parts, FormulaSymbols.Find(")", false)]);
        }

        /// <summary>
        /// Returns an upright word.
        /// </summary>
        /// <param name="word">The word.</param>
        /// <returns>The part.</returns>
        private static FormulaGroup Word(string word)
        {
            return new FormulaGroup([.. word.Select(x => new FormulaSign(x, FormulaKind.Ordinary, FormulaFace.Roman))]);
        }

        /// <summary>
        /// Reads parts within brackets that grow with them.
        /// </summary>
        /// <returns>The part.</returns>
        private FormulaFence ReadFence()
        {
            var opening = ReadBracket();
            var parts = new List<FormulaNode>();
            var between = new List<string>();

            while (true)
            {
                parts.Add(new FormulaParser(_source, _face, Deeper(), _totals) { _position = _position }.ReadWithin(this));

                switch (Next())
                {
                    case "\\middle":
                        between.Add(ReadBracket());
                        break;
                    case "\\right" or "\\mright":
                        return new FormulaFence(opening, parts, between, ReadBracket());
                    default:
                        throw new FormulaException("the closing bracket is missing");
                }
            }
        }

        /// <summary>
        /// Reads the parts up to the end of what they stand in, one level deeper than the one who asks.
        /// </summary>
        /// <param name="outer">Who asks, and goes on behind them.</param>
        /// <returns>The parts.</returns>
        private FormulaGroup ReadWithin(FormulaParser outer)
        {
            var list = ReadList();

            (outer._source, outer._position) = (_source, _position);

            return list;
        }

        /// <summary>
        /// Reads which bracket is meant.
        /// </summary>
        /// <returns>The bracket; blank for none.</returns>
        private string ReadBracket()
        {
            return Next() is { } token && _brackets.TryGetValue(token, out var bracket) ? bracket : throw new FormulaException("a bracket is missing");
        }

        /// <summary>
        /// Reads an environment of rows and columns up to its end.
        /// </summary>
        /// <param name="name">The name of the environment.</param>
        /// <returns>The array.</returns>
        private FormulaArray ReadArray(string name)
        {
            var kind = name.TrimEnd('*');
            var columns = ReadOptional() ?? "";

            if (kind is "array" or "darray" or "subarray" or "alignat" or "alignedat")
            {
                columns = ReadRaw();
            }

            return new FormulaParser(_source, _face, Deeper(), _totals) { _position = _position }.ReadRows(kind, kind.StartsWith("align", StringComparison.Ordinal) ? "" : columns, (name, this));
        }

        /// <summary>
        /// Reads rows of cells.
        /// </summary>
        /// <param name="kind">The name of the environment without its star.</param>
        /// <param name="columns">How the columns are aligned, and where a line stands between them.</param>
        /// <param name="outer">The name the environment ends with and who goes on behind it; null to read everything.</param>
        /// <returns>The array.</returns>
        private FormulaArray ReadRows(string kind, string columns, (string Name, FormulaParser Parser)? outer)
        {
            if (!_arrays.TryGetValue(kind, out var array))
            {
                throw new FormulaException($"unknown environment {kind}");
            }

            var rows = new List<IReadOnlyList<FormulaNode>>();
            var gaps = new List<double>();
            var rules = new HashSet<int>();

            while (true)
            {
                while (Peek() is "\\hline" or "\\hdashline")
                {
                    Next();
                    rules.Add(rows.Count);
                }

                var cells = new List<FormulaNode> { ReadList() };

                while (Peek() == "&")
                {
                    Next();
                    cells.Add(ReadList());
                }

                // a line that ends the last row begins none
                if (Peek() is null or "\\end" && rows.Count > 0 && cells is [FormulaGroup { Parts.Count: 0 }])
                {
                    break;
                }

                rows.Add(cells);

                if (Peek() is not ("\\\\" or "\\cr" or "\\newline"))
                {
                    gaps.Add(0);
                    break;
                }

                Next();
                gaps.Add(ReadOptional() is { } gap ? ReadSize(gap) : 0);
            }

            if (outer is { } end)
            {
                if (Next() != "\\end" || ReadRaw() != end.Name)
                {
                    throw new FormulaException($"the end of {end.Name} is missing");
                }

                (end.Parser._source, end.Parser._position) = (_source, _position);
            }
            else if (Peek() is not null)
            {
                throw new FormulaException("unexpected end of a row");
            }

            return new FormulaArray
            (
                rows,
                string.Concat(columns.Where(x => x is 'l' or 'c' or 'r')),
                columns.Select((x, i) => (x, i)).Where(x => x.x == '|').Select(x => columns[..x.i].Count(y => y is 'l' or 'c' or 'r')).ToHashSet(),
                rules,
                gaps,
                array.Opening,
                array.Closing,
                array.Layout
            );
        }

        /// <summary>
        /// Reads text, in which spaces count and letters stand upright. A formula may stand in it between
        /// dollars.
        /// </summary>
        /// <param name="source">The text.</param>
        /// <param name="face">The typeface.</param>
        /// <returns>The part.</returns>
        private FormulaGroup ReadText(string source, FormulaFace face)
        {
            var parts = new List<FormulaNode>();
            var text = new FormulaParser(source, face, Deeper(), _totals);

            while (text._position < text._source.Length)
            {
                if (++_totals.Parts > MaxParts)
                {
                    throw new FormulaException("too many parts");
                }

                if (char.IsWhiteSpace(text._source[text._position]))
                {
                    while (text._position < text._source.Length && char.IsWhiteSpace(text._source[text._position]))
                    {
                        text._position++;
                    }

                    parts.Add(new FormulaSpace(0.25));
                    continue;
                }

                if (text.Peek() == "{")
                {
                    parts.Add(text.ReadText(text.ReadRaw(), face));
                    continue;
                }

                var token = text.Next();

                if (token == "$")
                {
                    var end = text._source.IndexOf('$', text._position);

                    if (end < 0)
                    {
                        throw new FormulaException("the end of the formula in the text is missing");
                    }

                    parts.Add(new FormulaParser(text._source[text._position..end], FormulaFace.Normal, text.Deeper(), _totals).ReadAll());
                    text._position = end + 1;
                }
                else if (token[0] == '\\' && token.Length > 1)
                {
                    parts.Add(_textFaces.TryGetValue(token[1..], out var inner) ? text.ReadText(text.ReadRaw(), inner)
                        : _spaces.TryGetValue(token[1..], out var space) ? new FormulaSpace(space)
                        : FormulaSymbols.Find(token, true) is FormulaSign sign ? sign with { Face = face }
                        : throw new FormulaException($"unknown command {token} in a text"));
                }
                else
                {
                    parts.Add(token == "~" ? new FormulaSpace(0.25) : Letter(token, face));
                }
            }

            return new FormulaGroup(parts);
        }

        /// <summary>
        /// Reads a color: its name, or its red, green and blue as hexadecimal digits.
        /// </summary>
        /// <returns>The color; black for a name nobody knows.</returns>
        private int ReadColor()
        {
            var name = ReadRaw().Trim();

            if (_colors.TryGetValue(name, out var color))
            {
                return color;
            }

            var digits = name.TrimStart('#');

            if (digits.Length == 3)
            {
                digits = string.Concat(digits.SelectMany(x => new[] { x, x }));
            }

            return digits.Length == 6 && int.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color) ? color : 0;
        }

        /// <summary>
        /// Reads a length.
        /// </summary>
        /// <param name="text">The number with its unit.</param>
        /// <returns>The length, in parts of the size of the font, no more than a line is long.</returns>
        private static double ReadSize(string text)
        {
            var size = text.Trim();
            var number = size.TrimEnd([.. "abcdefghijklmnopqrstuvwxyz "]);
            double? unit = size[number.Length..].Trim() switch
            {
                "em" => 1,
                "ex" => 0.431,
                "mu" => 1 / 18d,
                "pt" => 0.1,
                "px" => 0.075,
                "mm" => 0.2845,
                "cm" => 2.845,
                "in" => 7.227,
                _ => null
            };

            return unit is { } value && double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var count) && double.IsFinite(count)
                ? double.Clamp(count * value, -40, 40)
                : throw new FormulaException($"no length: {text}");
        }

        /// <summary>
        /// Reads a length that stands without brackets.
        /// </summary>
        /// <returns>The length as text.</returns>
        private string ReadWritten()
        {
            if (Peek() == "{")
            {
                return ReadRaw();
            }

            var start = _position;

            while (_position < _source.Length && (char.IsAsciiDigit(_source[_position]) || _source[_position] is '-' or '.' or '+' or ' '))
            {
                _position++;
            }

            _position = int.Min(_position + 2, _source.Length);

            return _source[start.._position];
        }

        /// <summary>
        /// Reads the text between two curly brackets as it stands, or a single token.
        /// </summary>
        /// <returns>The text.</returns>
        private string ReadRaw()
        {
            if (Peek() != "{")
            {
                return Next() ?? throw new FormulaException("an argument is missing");
            }

            var start = ++_position;

            for (var level = 1; _position < _source.Length; _position++)
            {
                switch (_source[_position])
                {
                    case '\\':
                        _position++;
                        break;
                    case '{':
                        level++;
                        break;
                    case '}' when --level == 0:
                        return _source[start.._position++];
                }
            }

            throw new FormulaException("a closing bracket is missing");
        }

        /// <summary>
        /// Reads an argument in square brackets.
        /// </summary>
        /// <returns>The text; null when there is none.</returns>
        private string ReadOptional()
        {
            if (Peek() != "[")
            {
                return null;
            }

            var start = _position + 1;

            for (int position = start, level = 0; position < _source.Length; position++)
            {
                switch (_source[position])
                {
                    case '\\':
                        position++;
                        break;
                    case '{':
                        level++;
                        break;
                    case '}':
                        level--;
                        break;
                    case ']' when level == 0:
                        _position = position + 1;

                        return _source[start..position];
                }
            }

            return null;
        }

        /// <summary>
        /// Returns what comes next without taking it: a command with its backslash or a character. Spaces do
        /// not count in a formula.
        /// </summary>
        /// <returns>The token; null at the end.</returns>
        private string Peek()
        {
            while (_position < _source.Length && (char.IsWhiteSpace(_source[_position]) || _source[_position] == '%'))
            {
                if (_source[_position] == '%')
                {
                    while (_position < _source.Length && _source[_position] != '\n')
                    {
                        _position++;
                    }
                }
                else
                {
                    _position++;
                }
            }

            return _position < _source.Length ? _source[_position..End()] : null;
        }

        /// <summary>
        /// Takes what comes next.
        /// </summary>
        /// <returns>The token; null at the end.</returns>
        private string Next()
        {
            var token = Peek();

            _position += token?.Length ?? 0;

            return token;
        }

        /// <summary>
        /// Returns where the token at the current place ends.
        /// </summary>
        /// <returns>The place behind it.</returns>
        /// <exception cref="FormulaException">A command begins without a name.</exception>
        private int End()
        {
            var end = _position + 1;

            if (_source[_position] == '\\' && end == _source.Length)
            {
                throw new FormulaException("the name of the command is missing");
            }

            if (_source[_position] != '\\')
            {
                return char.IsHighSurrogate(_source[_position]) && end < _source.Length ? end + 1 : end;
            }

            if (!char.IsAsciiLetter(_source[end]) && _source[end] != '@')
            {
                return end + 1;
            }

            for (end++; end < _source.Length && char.IsAsciiLetter(_source[end]);)
            {
                end++;
            }

            return end;
        }
    }
}

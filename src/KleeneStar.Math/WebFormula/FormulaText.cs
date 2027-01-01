using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// A piece of a formula written in a line.
    /// </summary>
    /// <param name="Text">The characters.</param>
    /// <param name="Level">Whether it is raised (1), lowered (-1) or neither (0).</param>
    /// <param name="IsItalic">Whether it is slanted.</param>
    /// <param name="IsBold">Whether it is bold.</param>
    /// <param name="IsStruck">Whether it is struck out.</param>
    internal readonly record struct FormulaRun(string Text, int Level, bool IsItalic, bool IsBold, bool IsStruck);

    /// <summary>
    /// Writes a formula as text in a line, the way it is typed in a mail: <c>(a + b)/c</c>, with real
    /// exponents and indices.
    /// </summary>
    /// <remarks>
    /// A PDF of the framework holds no picture within a line, and its letters are those of Western Europe. A
    /// sign they lack is written as the name of its command, such as <c>alpha</c>.
    /// </remarks>
    internal sealed class FormulaText
    {
        /// <summary>
        /// The signs beyond Latin-1 the letters of a PDF have, or that have a stand-in there.
        /// </summary>
        private const string Known = "€…†‡•–—‘’“”−′→←↔⇒≤≥≠";

        private static readonly Dictionary<int, string> _signs = new()
        {
            [0x22C5] = "·", [0x2217] = "*", [0x2218] = "°", [0x2223] = "|", [0x2225] = "||", [0x223C] = "~", [0x22EF] = "…", [0x22EE] = "…", [0x22F1] = "…",
            [0x27E8] = "‹", [0x27E9] = "›", [0x27F5] = "←", [0x27F6] = "→", [0x27F7] = "↔", [0x27F9] = "⇒", [0x21D4] = "<=>", [0x27FA] = "<=>", [0x21A6] = "→", [0x27FC] = "→",
            [0x2235] = "because", [0xE131] = "i", [0xE237] = "j", [0x210F] = "hbar", [0x2113] = "l", [0x221E] = "inf", [0x25A1] = "_"
        };

        private readonly List<FormulaRun> _runs = [];
        private int _level;
        private bool _isStruck;
        private bool _isWord;

        /// <summary>
        /// Writes a formula.
        /// </summary>
        /// <param name="formula">The formula.</param>
        /// <returns>The pieces, one after the other.</returns>
        public static IReadOnlyList<FormulaRun> Write(FormulaNode formula)
        {
            var text = new FormulaText();

            text.Add(formula);

            return text._runs;
        }

        /// <summary>
        /// Writes a part.
        /// </summary>
        /// <param name="node">The part; null for nothing.</param>
        private void Add(FormulaNode node)
        {
            switch (node)
            {
                case FormulaGroup group:
                    AddAll(group.Parts);
                    break;
                case FormulaSign sign:
                    AddSign(sign);
                    break;
                case FormulaOfKind kind:
                    Add(kind.Body);
                    break;
                case FormulaLargeOperator large:
                    AddWord(large.Name);
                    break;
                case FormulaFunction function:
                    Separate();
                    Add(function.Body);
                    break;
                case FormulaScripts scripts:
                    Add(scripts.Body);
                    AddShifted(scripts.Below, -1);
                    AddShifted(scripts.Above, 1);
                    break;
                case FormulaFraction fraction:
                    Write(fraction.Opening is null ? "" : fraction.Opening);
                    AddGrouped(fraction.Above);
                    Write(fraction.Line ? "/" : " over ");
                    AddGrouped(fraction.Below);
                    Write(fraction.Closing is null ? "" : fraction.Closing);
                    break;
                case FormulaRoot root:
                    Separate();
                    AddShifted(root.Degree, 1);
                    AddCall("sqrt", root.Body);
                    break;
                case FormulaFence fence:
                    AddBracket(fence.Opening);

                    for (var i = 0; i < fence.Parts.Count; i++)
                    {
                        Add(fence.Parts[i]);
                        AddBracket(i < fence.Between.Count ? fence.Between[i] : fence.Closing);
                    }

                    break;
                case FormulaBracket bracket:
                    AddBracket(bracket.Bracket);
                    break;
                case FormulaAccent { Name: null, Body: FormulaSign letter } accent:
                    Write((char.ConvertFromUtf32(letter.Code) + Mark(accent.Code)).Normalize(NormalizationForm.FormC));
                    break;
                case FormulaAccent accent:
                    AddCall(accent.Name, accent.Body);
                    break;
                case FormulaCovered { Cover: FormulaCover.Line, Above: true } covered:
                    AddCall("bar", covered.Body);
                    break;
                case FormulaCovered { Cover: not (FormulaCover.Line or FormulaCover.Brace) } covered:
                    AddCall("vec", covered.Body);
                    break;
                case FormulaCovered covered:
                    Add(covered.Body);
                    break;
                case FormulaStack stack:
                    Add(stack.Body);
                    AddShifted(stack.Below, -1);
                    AddShifted(stack.Above, 1);
                    break;
                case FormulaLongArrow arrow:
                    AddSign(new FormulaSign(arrow.Code, FormulaKind.Relation));
                    AddShifted(arrow.Below, -1);
                    AddShifted(arrow.Above, 1);
                    break;
                case FormulaSpace { Width: > 0.16 }:
                    Space();
                    break;
                case FormulaColored colored:
                    Add(colored.Body);
                    break;
                case FormulaStruck { Strike: FormulaStrike.Not, Body: FormulaSign { Code: '=' } }:
                    Write("≠");
                    break;
                case FormulaStruck { Strike: FormulaStrike.Not } struck:
                    AddWord("not");
                    Add(struck.Body);
                    break;
                case FormulaStruck struck:
                    var former = _isStruck;

                    _isStruck = true;
                    Add(struck.Body);
                    _isStruck = former;
                    break;
                case FormulaFramed framed:
                    Add(framed.Body);
                    break;
                case FormulaPhantom { Shown: true } phantom:
                    Add(phantom.Body);
                    break;
                case FormulaArray array:
                    AddBracket(array.Opening);

                    for (var row = 0; row < array.Rows.Count; row++)
                    {
                        for (var column = 0; column < array.Rows[row].Count; column++)
                        {
                            Write(column > 0 ? array.Layout == FormulaArrayLayout.Aligned ? " " : ", " : row > 0 ? "; " : "");
                            Add(array.Rows[row][column]);
                        }
                    }

                    AddBracket(array.Closing);
                    break;
            }
        }

        /// <summary>
        /// Writes parts one after the other, with a space around what stands between two of them.
        /// </summary>
        /// <param name="parts">The parts.</param>
        private void AddAll(IReadOnlyList<FormulaNode> parts)
        {
            var hasFormer = false;

            for (var i = 0; i < parts.Count; i++)
            {
                var part = parts[i] is FormulaScripts scripts ? scripts.Body : parts[i];
                var kind = part switch
                {
                    FormulaSign sign => sign.Kind,
                    FormulaOfKind other => other.Kind,
                    FormulaLongArrow => FormulaKind.Relation,
                    FormulaStruck { Strike: FormulaStrike.Not } => FormulaKind.Relation,
                    FormulaLargeOperator or FormulaFunction => FormulaKind.Operator,
                    _ => FormulaKind.Ordinary
                };
                var isBetween = _level == 0 && kind is FormulaKind.Relation || _level == 0 && kind is FormulaKind.Binary && hasFormer;

                if (isBetween)
                {
                    Space();
                }

                Add(parts[i]);

                if (isBetween || kind == FormulaKind.Punctuation || kind == FormulaKind.Operator && i + 1 < parts.Count && parts[i + 1] is not (FormulaFence or FormulaSign { Kind: FormulaKind.Opening }))
                {
                    Space();
                }

                hasFormer = kind is FormulaKind.Ordinary or FormulaKind.Closing or FormulaKind.Inner && parts[i] is not FormulaSpace;
            }
        }

        /// <summary>
        /// Writes a letter or sign, or its name.
        /// </summary>
        /// <param name="sign">The sign.</param>
        private void AddSign(FormulaSign sign)
        {
            if (_signs.TryGetValue(sign.Code, out var text))
            {
                if (char.IsAsciiLetter(text[0]) && text.Length > 1)
                {
                    AddWord(text);
                }
                else
                {
                    Write(text);
                }
            }
            else if (sign.Code is < 0x7F or >= 0xA0 and <= 0xFF || Known.Contains((char)sign.Code))
            {
                // a sign from a font of its own is not what its code says: the fonts keep the sets of numbers as plain letters
                Write(char.ConvertFromUtf32(sign.Code), char.IsAsciiLetter((char)sign.Code) && sign.Face is FormulaFace.Normal or FormulaFace.Italic or FormulaFace.BoldSymbol,
                    sign.Face is FormulaFace.Bold or FormulaFace.BoldSymbol or FormulaFace.Blackboard || sign.Font == "AMS-Regular");
            }
            else
            {
                // another shape of a letter, such as varphi, is the same letter when it is read
                AddWord(sign.Name is { Length: > 3 } name && name.StartsWith("var") ? name[3..] : sign.Name ?? "?");
            }
        }

        /// <summary>
        /// Writes a name, apart from the letters beside it.
        /// </summary>
        /// <param name="word">The name.</param>
        private void AddWord(string word)
        {
            Separate();
            Write(word);
            _isWord = true;
        }

        /// <summary>
        /// Keeps a name apart from the letter or digit before it.
        /// </summary>
        private void Separate()
        {
            if (_runs.Count > 0 && _runs[^1].Level == _level && char.IsLetterOrDigit(_runs[^1].Text[^1]))
            {
                Write(" ");
            }
        }

        /// <summary>
        /// Writes what is done to a part as a function of it.
        /// </summary>
        /// <param name="name">The name of the function.</param>
        /// <param name="body">The part.</param>
        private void AddCall(string name, FormulaNode body)
        {
            Separate();
            Write(name + "(");
            Add(body);
            Write(")");
        }

        /// <summary>
        /// Writes a part in brackets, unless it is a single one.
        /// </summary>
        /// <param name="node">The part.</param>
        private void AddGrouped(FormulaNode node)
        {
            var isSingle = node switch
            {
                FormulaFraction or FormulaGroup { Parts: [FormulaFraction] } => false,
                FormulaGroup { Parts.Count: > 1 } group => group.Parts.All(x => x is FormulaSign { Code: >= '0' and <= '9' or '.' or ',' }),
                _ => true
            };

            Write(isSingle ? "" : "(");
            Add(node);
            Write(isSingle ? "" : ")");
        }

        /// <summary>
        /// Writes an exponent or an index. One of an exponent is written out, a PDF raises a text once.
        /// </summary>
        /// <param name="node">The part; null for nothing.</param>
        /// <param name="level">Whether it is raised (1) or lowered (-1).</param>
        private void AddShifted(FormulaNode node, int level)
        {
            if (node is null)
            {
                return;
            }

            if (_level != 0)
            {
                // the prime is an exponent to TeX
                if (node is FormulaGroup { Parts: var primes } && primes.All(x => x is FormulaSign { Code: 0x2032 }))
                {
                    Add(node);
                    return;
                }

                Write(level > 0 ? "^" : "_");
                AddGrouped(node);
                return;
            }

            _level = node is FormulaGroup { Parts: var parts } && parts.Count > 0 && parts.All(x => x is FormulaSign { Code: 0x2032 }) ? 0 : level;
            Add(node);
            _level = 0;
        }

        /// <summary>
        /// Writes a bracket.
        /// </summary>
        /// <param name="bracket">The bracket; blank for none.</param>
        private void AddBracket(string bracket)
        {
            Write(bracket switch
            {
                "⌊" => "floor(",
                "⌈" => "ceil(",
                "⌋" or "⌉" => ")",
                "⟨" => "‹",
                "⟩" => "›",
                "‖" => "||",
                "↑" or "↓" or "↕" or "⇑" or "⇓" or "⇕" => "|",
                _ => bracket
            });
        }

        /// <summary>
        /// Writes a space, unless there is one.
        /// </summary>
        private void Space()
        {
            if (_runs.Count > 0 && !_runs[^1].Text.EndsWith(' '))
            {
                Write(" ");
            }
        }

        /// <summary>
        /// Writes characters, together with the ones before when they look the same.
        /// </summary>
        /// <param name="text">The characters.</param>
        /// <param name="isItalic">Whether they are slanted.</param>
        /// <param name="isBold">Whether they are bold.</param>
        private void Write(string text, bool isItalic = false, bool isBold = false)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if (text[0] == ' ' && _runs.Count > 0 && _runs[^1].Text.EndsWith(' '))
            {
                text = text[1..];

                if (text.Length == 0)
                {
                    return;
                }
            }

            if (_isWord && char.IsLetterOrDigit(text[0]) && _runs[^1].Level == _level)
            {
                text = " " + text;
            }

            _isWord = false;

            var run = new FormulaRun(text, _level, isItalic, isBold, _isStruck);

            if (_runs.Count > 0 && _runs[^1] with { Text = text } == run)
            {
                _runs[^1] = run with { Text = _runs[^1].Text + text };
            }
            else
            {
                _runs.Add(run);
            }
        }

        /// <summary>
        /// Returns the accent that joins the letter before it.
        /// </summary>
        /// <param name="code">The accent of the fonts.</param>
        /// <returns>The character.</returns>
        private static string Mark(int code)
        {
            return code switch
            {
                0x2CB => "\u0300",
                0x2CA => "\u0301",
                0x2C6 => "\u0302",
                0x2DC => "\u0303",
                0x2C9 => "\u0304",
                0x2D8 => "\u0306",
                0x2D9 => "\u0307",
                0xA8 => "\u0308",
                0x2DA => "\u030A",
                _ => "\u030C"
            };
        }
    }
}

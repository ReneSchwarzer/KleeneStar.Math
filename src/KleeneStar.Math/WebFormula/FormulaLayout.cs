using System;
using System.Collections.Generic;
using System.Linq;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// Sets a formula: gives every part its size and its place, by the rules TeX sets a formula by
    /// (<em>The TeXbook</em>, appendix G) and with the measures KaTeX shows it in the browser with.
    /// </summary>
    internal static class FormulaLayout
    {
        private const double Axis = FormulaDelimiter.Axis;
        private const double Rule = FormulaDelimiter.Rule;

        /// <summary>
        /// The height of a small letter.
        /// </summary>
        private const double XHeight = 0.431;

        /// <summary>
        /// The space behind an index.
        /// </summary>
        private const double ScriptSpace = 0.05;

        /// <summary>
        /// The space between a part and its frame.
        /// </summary>
        private const double Padding = 0.3;

        /// <summary>
        /// The measures that differ between the sizes: text, index, and index of an index.
        /// </summary>
        private static readonly double[] _num1 = [0.677, 0.732, 0.925];
        private static readonly double[] _num2 = [0.394, 0.384, 0.387];
        private static readonly double[] _num3 = [0.444, 0.471, 0.504];
        private static readonly double[] _denom1 = [0.686, 0.752, 1.025];
        private static readonly double[] _denom2 = [0.345, 0.344, 0.532];
        private static readonly double[] _sup1 = [0.413, 0.503, 0.504];
        private static readonly double[] _sup2 = [0.363, 0.431, 0.404];
        private static readonly double[] _sup3 = [0.289, 0.286, 0.294];
        private static readonly double[] _sub1 = [0.150, 0.143, 0.200];
        private static readonly double[] _sub2 = [0.247, 0.286, 0.400];
        private static readonly double[] _supDrop = [0.386, 0.353, 0.494];
        private static readonly double[] _subDrop = [0.050, 0.071, 0.100];

        /// <summary>
        /// The space between two parts by their kinds, in eighteenths of the size of the font. A negative one
        /// is left out within an index.
        /// </summary>
        private static readonly int[,] _gaps =
        {
            //            Ord  Op  Bin Rel Open Close Punct Inner
            /* Ord   */ {   0,  3,  -4, -5,   0,   0,   0,  -3 },
            /* Op    */ {   3,  3,   0, -5,   0,   0,   0,  -3 },
            /* Bin   */ {  -4, -4,   0,  0,  -4,   0,   0,  -4 },
            /* Rel   */ {  -5, -5,   0,  0,  -5,   0,   0,  -5 },
            /* Open  */ {   0,  0,   0,  0,   0,   0,   0,   0 },
            /* Close */ {   0,  3,  -4, -5,   0,   0,   0,  -3 },
            /* Punct */ {  -3, -3,   0, -3,  -3,  -3,  -3,  -3 },
            /* Inner */ {  -3,  3,  -4, -5,  -3,   0,  -3,  -3 }
        };

        /// <summary>
        /// The size a part is set in.
        /// </summary>
        /// <param name="Style">The style.</param>
        /// <param name="IsCramped">Whether its exponents stand lower, as below a line.</param>
        private readonly record struct Setting(FormulaStyle Style, bool IsCramped)
        {
            /// <summary>Returns the size of the font.</summary>
            public double Scale => Style switch { FormulaStyle.Script => 0.7, FormulaStyle.Tiny => 0.5, _ => 1 };

            /// <summary>Returns the column of the measures.</summary>
            public int Column => Style switch { FormulaStyle.Script => 1, FormulaStyle.Tiny => 2, _ => 0 };

            /// <summary>Returns the setting of an exponent.</summary>
            public Setting Above => new(Style is FormulaStyle.Display or FormulaStyle.Text ? FormulaStyle.Script : FormulaStyle.Tiny, IsCramped);

            /// <summary>Returns the setting of an index.</summary>
            public Setting Below => Above with { IsCramped = true };

            /// <summary>Returns the setting of a numerator.</summary>
            public Setting Numerator => new(Style switch { FormulaStyle.Display => FormulaStyle.Text, FormulaStyle.Text => FormulaStyle.Script, _ => FormulaStyle.Tiny }, IsCramped);

            /// <summary>Returns the same setting with lower exponents.</summary>
            public Setting Cramped => this with { IsCramped = true };
        }

        /// <summary>
        /// Sets a formula.
        /// </summary>
        /// <param name="formula">The formula.</param>
        /// <param name="style">The style.</param>
        /// <returns>The formula with its size and its shapes.</returns>
        /// <exception cref="FormulaException">A sign is in none of the fonts.</exception>
        public static FormulaBox Set(FormulaNode formula, FormulaStyle style)
        {
            return Set(formula, new Setting(style, false));
        }

        /// <summary>
        /// Sets a part.
        /// </summary>
        /// <param name="node">The part; null for nothing.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox Set(FormulaNode node, Setting setting)
        {
            return node switch
            {
                null or FormulaStyled => new FormulaBox(),
                FormulaGroup { Parts: [var single] } => Set(single, setting),
                FormulaGroup group => SetList(group.Parts, setting),
                FormulaSign sign => SetSign(sign, setting),
                FormulaOfKind kind => Set(kind.Body, setting),
                FormulaLargeOperator large => SetOperator(large, setting),
                FormulaFunction function => Set(function.Body, setting),
                FormulaScripts scripts => SetScripts(scripts, setting),
                FormulaFraction fraction => SetFraction(fraction, setting),
                FormulaRoot root => SetRoot(root, setting),
                FormulaFence fence => SetFence(fence, setting),
                FormulaBracket bracket => FormulaDelimiter.Bracket(bracket.Bracket, (bracket.Size switch { 1 => 1.2, 2 => 1.8, 3 => 2.4, _ => 3 }) * setting.Scale, setting.Scale),
                FormulaAccent accent => SetAccent(accent, setting),
                FormulaCovered covered => SetCovered(covered, setting),
                FormulaStack stack => SetLimits(Set(stack.Body, setting), stack.Above, stack.Below, setting),
                FormulaLongArrow arrow => SetArrow(arrow, setting),
                FormulaSpace space => new FormulaBox { Width = space.Width * setting.Scale },
                FormulaRule rule => SetRule(rule, setting),
                FormulaColored colored => SetColored(colored, setting),
                FormulaStruck struck => SetStruck(struck, setting),
                FormulaFramed framed => SetFramed(framed, setting),
                FormulaPhantom phantom => SetPhantom(phantom, setting),
                FormulaArray array => SetArray(array, setting),
                _ => throw new FormulaException($"cannot set {node.GetType().Name}")
            };
        }

        /// <summary>
        /// Returns what a part is to its neighbours.
        /// </summary>
        /// <param name="node">The part.</param>
        /// <returns>The kind; null for something that is no part, such as a space.</returns>
        private static FormulaKind? Kind(FormulaNode node)
        {
            return node switch
            {
                null or FormulaSpace or FormulaStyled => null,
                FormulaSign sign => sign.Kind,
                FormulaOfKind kind => kind.Kind,
                FormulaLargeOperator or FormulaFunction => FormulaKind.Operator,
                FormulaScripts scripts => scripts.Body is null ? FormulaKind.Ordinary : Kind(scripts.Body),
                FormulaBracket bracket => bracket.Kind,
                FormulaFence => FormulaKind.Inner,
                FormulaArray { Opening: "", Closing: "" } => FormulaKind.Ordinary,
                FormulaArray => FormulaKind.Inner,
                FormulaStack stack => Kind(stack.Body),
                FormulaLongArrow => FormulaKind.Relation,
                FormulaColored { Body: FormulaGroup { Parts: [var single] } } => Kind(single),
                FormulaColored { Body: not FormulaGroup } colored => Kind(colored.Body),
                FormulaStruck { Strike: FormulaStrike.Not } struck => Kind(struck.Body),
                _ => FormulaKind.Ordinary
            };
        }

        /// <summary>
        /// Sets parts one after the other, with the space their kinds call for.
        /// </summary>
        /// <param name="parts">The parts.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetList(IReadOnlyList<FormulaNode> parts, Setting setting)
        {
            var kinds = parts.Select(Kind).ToArray();
            var box = new FormulaBox();
            FormulaKind? former = null;

            // a sign between two parts is one only if there are two: the minus of a negative number is none
            for (var (i, last) = (0, -1); i < kinds.Length; i++)
            {
                if (kinds[i] is not { } kind)
                {
                    continue;
                }

                if (kind == FormulaKind.Binary && (last < 0 || kinds[last] is FormulaKind.Binary or FormulaKind.Operator or FormulaKind.Relation or FormulaKind.Opening or FormulaKind.Punctuation))
                {
                    kinds[i] = FormulaKind.Ordinary;
                }
                else if (last >= 0 && kinds[last] == FormulaKind.Binary && kind is (FormulaKind.Relation or FormulaKind.Closing or FormulaKind.Punctuation))
                {
                    kinds[last] = FormulaKind.Ordinary;
                }

                last = i;
            }

            if (Array.FindLastIndex(kinds, x => x is not null) is var end and >= 0 && kinds[end] == FormulaKind.Binary)
            {
                kinds[end] = FormulaKind.Ordinary;
            }

            for (var i = 0; i < parts.Count; i++)
            {
                if (parts[i] is FormulaStyled styled)
                {
                    setting = setting with { Style = styled.Style };
                    continue;
                }

                if (kinds[i] is { } kind)
                {
                    var gap = former is { } before ? _gaps[(int)before, (int)kind] : 0;

                    box.Width += (gap < 0 && setting.Column > 0 ? 0 : int.Abs(gap)) / 18d * setting.Scale;
                    former = kind;
                }

                box.Append(Set(parts[i], setting));
            }

            return box;
        }

        /// <summary>
        /// Sets a letter or sign.
        /// </summary>
        /// <param name="sign">The sign.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetSign(FormulaSign sign, Setting setting)
        {
            var isLetter = sign.Code < 128 && char.IsAsciiLetter((char)sign.Code);
            var isSlanted = isLetter || sign.Font == "Math-Italic";
            var face = sign.Face switch
            {
                FormulaFace.Normal => sign.Font ?? (isLetter ? "Math-Italic" : null),
                FormulaFace.Bold => "Main-Bold",
                FormulaFace.Italic => "Main-Italic",
                FormulaFace.BoldSymbol => isSlanted ? "Math-BoldItalic" : "Main-Bold",
                FormulaFace.Blackboard => "AMS-Regular",
                FormulaFace.Calligraphic => "Caligraphic-Regular",
                FormulaFace.Fraktur => "Fraktur-Regular",
                FormulaFace.Script => "Script-Regular",
                FormulaFace.SansSerif => "SansSerif-Regular",
                FormulaFace.Typewriter => "Typewriter-Regular",
                _ => null
            };

            // a typeface does not hold every sign; the others stay as they are
            foreach (var font in new[] { face, sign.Font, "Main-Regular", "Math-Italic", "AMS-Regular" })
            {
                if (font is not null && FormulaFont.Get(font).Glyph(sign.Code) is { } glyph)
                {
                    return FormulaDelimiter.Draw(glyph, setting.Scale);
                }
            }

            throw new FormulaException($"no sign for U+{sign.Code:X4}");
        }

        /// <summary>
        /// Sets a large operator, centered on the axis.
        /// </summary>
        /// <param name="large">The operator.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetOperator(FormulaLargeOperator large, Setting setting)
        {
            var isLarge = setting.Style == FormulaStyle.Display && large.Name != "smallint";
            var font = FormulaFont.Get(isLarge ? "Size2-Regular" : "Size1-Regular");

            // two and three integrals in a closed line are not in the fonts: the line is drawn over them
            var code = large.Code switch { 0x222F => 0x222C, 0x2230 => 0x222D, _ => large.Code };
            var glyph = font.Glyph(code) ?? throw new FormulaException($"no operator for U+{code:X4}");
            var box = FormulaDelimiter.Center(FormulaDelimiter.Draw(glyph, setting.Scale), setting.Scale);

            if (code != large.Code)
            {
                var (left, right) = Bounds(glyph.Outline);
                var wide = (right - left) * 0.42 * setting.Scale;

                box.Add(Ring(wide, (isLarge ? 0.36 : 0.22) * setting.Scale, Rule * setting.Scale), FormulaPlace.At((left + right) / 2 * setting.Scale, Axis * setting.Scale));
            }

            return box;
        }

        /// <summary>
        /// Sets a part with an exponent or an index.
        /// </summary>
        /// <param name="scripts">The part.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetScripts(FormulaScripts scripts, Setting setting)
        {
            var isDisplay = setting.Style == FormulaStyle.Display;
            var hasLimits = scripts.Limits ?? scripts.Body switch
            {
                // the limits of an integral stand beside it
                FormulaLargeOperator large => isDisplay && (large.Code is < 0x222B or > 0x2230 || large.Name == "intop"),
                FormulaFunction function => function.Limits && isDisplay,
                FormulaCovered { Cover: FormulaCover.Brace } => true,
                _ => false
            };
            var body = Set(scripts.Body, setting);

            if (hasLimits)
            {
                return SetLimits(body, scripts.Above, scripts.Below, setting);
            }

            var (scale, column) = (setting.Scale, setting.Column);
            var above = scripts.Above is null ? null : Set(scripts.Above, setting.Above);
            var below = scripts.Below is null ? null : Set(scripts.Below, setting.Below);
            var up = body.IsSign ? 0 : body.Height - _supDrop[setting.Above.Column] * setting.Above.Scale;
            var down = body.IsSign ? 0 : body.Depth + _subDrop[setting.Below.Column] * setting.Below.Scale;
            var least = (isDisplay ? _sup1 : setting.IsCramped ? _sup3 : _sup2)[column] * scale;
            var box = new FormulaBox();

            if (above is not null)
            {
                up = double.Max(double.Max(up, least), above.Depth + XHeight * scale / 4);
            }

            if (above is not null && below is not null)
            {
                down = double.Max(down, _sub2[column] * scale);

                // four lines of room between them, and the exponent not lower than a small letter is high
                if (up - above.Depth - (below.Height - down) < 4 * Rule * scale)
                {
                    down = 4 * Rule * scale - (up - above.Depth) + below.Height;

                    var lift = 0.8 * XHeight * scale - (up - above.Depth);

                    if (lift > 0)
                    {
                        up += lift;
                        down -= lift;
                    }
                }
            }
            else if (below is not null)
            {
                down = double.Max(double.Max(down, _sub1[column] * scale), below.Height - 0.8 * XHeight * scale);
            }

            box.Append(body);

            var width = box.Width;

            if (above is not null)
            {
                box.Place(above, width, up);
            }

            if (below is not null)
            {
                box.Place(below, width - body.Italic, -down);
            }

            box.Width += ScriptSpace;

            return box;
        }

        /// <summary>
        /// Sets a part with smaller ones above and below it.
        /// </summary>
        /// <param name="body">The part.</param>
        /// <param name="above">What stands above; null for nothing.</param>
        /// <param name="below">What stands below; null for nothing.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetLimits(FormulaBox body, FormulaNode above, FormulaNode below, Setting setting)
        {
            var upper = above is null ? null : Set(above, setting.Above);
            var lower = below is null ? null : Set(below, setting.Below);
            var scale = setting.Scale;
            var slant = body.Italic / 2;
            var width = double.Max(body.Width, double.Max((upper?.Width ?? 0) + 2 * slant, (lower?.Width ?? 0) + 2 * slant));
            var box = new FormulaBox { Width = width };

            box.Place(body, (width - body.Width) / 2, 0);

            if (upper is not null)
            {
                box.Place(upper, (width - upper.Width) / 2 + slant, body.Height + double.Max(0.111 * scale, 0.2 * scale - upper.Depth) + upper.Depth);
                box.Height += 0.1 * scale;
            }

            if (lower is not null)
            {
                box.Place(lower, (width - lower.Width) / 2 - slant, -body.Depth - double.Max(0.166 * scale, 0.6 * scale - lower.Height) - lower.Height);
                box.Depth += 0.1 * scale;
            }

            return box;
        }

        /// <summary>
        /// Sets a fraction or a binomial coefficient.
        /// </summary>
        /// <param name="fraction">The fraction.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetFraction(FormulaFraction fraction, Setting setting)
        {
            setting = setting with { Style = fraction.Style ?? setting.Style };

            var (scale, column) = (setting.Scale, setting.Column);
            var isDisplay = setting.Style == FormulaStyle.Display;
            var above = Set(fraction.Above, setting.Numerator);
            var below = Set(fraction.Below, setting.Numerator.Cramped);
            var up = (isDisplay ? _num1 : fraction.Line ? _num2 : _num3)[column] * scale;
            var down = (isDisplay ? _denom1 : _denom2)[column] * scale;

            if (fraction.Line)
            {
                var room = (isDisplay ? 3.5 : 1.5) * Rule * scale;

                up = double.Max(up, Axis * scale + room + above.Depth);
                down = double.Max(down, room - Axis * scale + below.Height);
            }
            else
            {
                var missing = (isDisplay ? 7 : 3) * Rule * scale - (up - above.Depth - (below.Height - down));

                if (missing > 0)
                {
                    up += missing / 2;
                    down += missing / 2;
                }
            }

            var width = double.Max(above.Width, below.Width);
            var box = new FormulaBox { Width = width };

            box.Place(above, (width - above.Width) / 2, up);
            box.Place(below, (width - below.Width) / 2, -down);

            if (fraction.Line)
            {
                box.Add(FormulaPath.Rectangle(0, (Axis - Rule / 2) * scale, width, Rule * scale), FormulaPlace.At(0, 0));
            }

            var size = (isDisplay ? 2.39 : column == 0 ? 1.01 : 1.157) * scale;

            return Enclose(box, FormulaDelimiter.Bracket(fraction.Opening, size, scale), FormulaDelimiter.Bracket(fraction.Closing, size, scale));
        }

        /// <summary>
        /// Sets a root.
        /// </summary>
        /// <param name="root">The root.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetRoot(FormulaRoot root, Setting setting)
        {
            var scale = setting.Scale;
            var rule = Rule * scale;
            var body = Set(root.Body, setting.Cramped);
            var height = body.Height == 0 ? XHeight * scale : body.Height;
            var room = rule + (setting.Style == FormulaStyle.Display ? XHeight * scale : rule) / 4;
            var surd = FormulaDelimiter.Surd(height + body.Depth + room + rule, scale);
            var inside = surd.Height - rule;

            // the sign comes in steps; what it is too high is shared above and below
            if (inside > height + body.Depth + room)
            {
                room = (room + inside - height - body.Depth) / 2;
            }

            var top = height + room + rule;
            var box = new FormulaBox();

            if (root.Degree is not null)
            {
                var degree = Set(root.Degree, new Setting(FormulaStyle.Tiny, true));

                box.Place(degree, 5 / 18d * scale, 0.6 * (top - (surd.Height - top)));
                box.Width = double.Max(0, box.Width - 10 / 18d * scale);
            }

            var left = box.Width;

            box.Place(surd, left, top - surd.Height);

            var line = box.Width;

            box.Place(body, line, 0);
            box.Add(FormulaPath.Rectangle(line - 0.01 * scale, top - rule, body.Width + 0.01 * scale, rule), FormulaPlace.At(0, 0));
            box.Height = double.Max(box.Height, top + rule);

            return box;
        }

        /// <summary>
        /// Sets parts within brackets that grow with them.
        /// </summary>
        /// <param name="fence">The parts.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetFence(FormulaFence fence, Setting setting)
        {
            var parts = fence.Parts.Select(x => Set(x, setting)).ToArray();
            var size = Size(parts.Max(x => x.Height), parts.Max(x => x.Depth), setting.Scale);
            var box = new FormulaBox().With(FormulaDelimiter.Bracket(fence.Opening, size, setting.Scale));

            for (var i = 0; i < parts.Length; i++)
            {
                box.Append(parts[i]);
                box.Append(FormulaDelimiter.Bracket(i < fence.Between.Count ? fence.Between[i] : fence.Closing, size, setting.Scale));
            }

            return box;
        }

        /// <summary>
        /// Appends a box to another one.
        /// </summary>
        /// <param name="box">The box.</param>
        /// <param name="next">What is appended.</param>
        /// <returns>The box.</returns>
        private static FormulaBox With(this FormulaBox box, FormulaBox next)
        {
            box.Append(next);

            return box;
        }

        /// <summary>
        /// Returns how high the brackets around something are at least: they cover nine tenths of it, and leave
        /// out no more than half the size of the font.
        /// </summary>
        /// <param name="height">The height of what is between them.</param>
        /// <param name="depth">Its depth.</param>
        /// <param name="scale">The size of the font.</param>
        /// <returns>The height from end to end.</returns>
        private static double Size(double height, double depth, double scale)
        {
            var reach = double.Max(height - Axis * scale, depth + Axis * scale);

            return double.Max(reach * 901 / 500, 2 * reach - 0.5 * scale);
        }

        /// <summary>
        /// Puts a box between two others.
        /// </summary>
        /// <param name="box">The box.</param>
        /// <param name="opening">What stands before it.</param>
        /// <param name="closing">What stands behind it.</param>
        /// <returns>The three.</returns>
        private static FormulaBox Enclose(FormulaBox box, FormulaBox opening, FormulaBox closing)
        {
            return new FormulaBox().With(opening).With(box).With(closing);
        }

        /// <summary>
        /// Sets a part with an accent.
        /// </summary>
        /// <param name="accent">The part.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetAccent(FormulaAccent accent, Setting setting)
        {
            var scale = setting.Scale;
            var body = Set(accent.Body, setting.Cramped);
            var glyph = FormulaFont.Get("Main-Regular").Glyph(accent.Code);

            if (accent.Wide)
            {
                // the widest one that is no wider than the part
                foreach (var font in new[] { "Size1-Regular", "Size2-Regular", "Size3-Regular", "Size4-Regular", "AMS-Regular" })
                {
                    glyph = FormulaFont.Get(font).Glyph(accent.Code) is { } wider && wider.Width * scale <= body.Width * 1.1 ? wider : glyph;
                }
            }

            var (left, right) = Bounds(glyph.Outline);
            var stretch = accent.Wide ? double.Max(1, body.Width * 0.95 / ((right - left) * scale)) : 1;
            var lift = body.Height - double.Min(body.Height, XHeight * scale);
            var middle = (body.Width - body.Italic) / 2 + body.Skew;
            var box = new FormulaBox { Italic = body.Italic, IsSign = body.IsSign };

            // an accent of a whole part is centered over it
            if (accent.Wide && !body.IsSign)
            {
                middle = body.Width / 2;
            }

            box.Append(body);
            box.Add(glyph.Outline, FormulaPlace.Stretched(scale * stretch, scale, middle - (left + right) / 2 * scale * stretch, lift));
            box.Height = double.Max(box.Height, glyph.Height * scale + lift);

            return box;
        }

        /// <summary>
        /// Sets a part with a line, a curly bracket or an arrow over or under it.
        /// </summary>
        /// <param name="covered">The part.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetCovered(FormulaCovered covered, Setting setting)
        {
            var scale = setting.Scale;
            var body = Set(covered.Body, covered.Above ? setting.Cramped : setting);
            var box = new FormulaBox();
            var gap = (covered.Cover == FormulaCover.Line ? 3 * Rule : 0.1) * scale;
            FormulaBox cover;

            if (covered.Cover == FormulaCover.Line)
            {
                cover = new FormulaBox { Width = body.Width, Height = Rule * scale };
                cover.Add(FormulaPath.Rectangle(0, 0, body.Width, Rule * scale), FormulaPlace.At(0, 0));
            }
            else if (covered.Cover == FormulaCover.Brace)
            {
                cover = FormulaDelimiter.Brace(double.Max(body.Width, 0.8 * scale), scale, covered.Above);
            }
            else
            {
                cover = FormulaDelimiter.Arrow(covered.Cover switch { FormulaCover.LeftArrow => 0x2190, FormulaCover.RightArrow => 0x2192, _ => 0x2194 }, body.Width, scale);
                gap = 0.05 * scale;
            }

            var width = double.Max(body.Width, cover.Width);

            box.Place(body, (width - body.Width) / 2, 0);
            box.Place(cover, (width - cover.Width) / 2, covered.Above ? body.Height + gap + cover.Depth : -body.Depth - gap - cover.Height);
            box.Width = width;

            if (covered.Cover == FormulaCover.Line)
            {
                box.Height += covered.Above ? Rule * scale : 0;
                box.Depth += covered.Above ? 0 : Rule * scale;
            }

            return box;
        }

        /// <summary>
        /// Sets an arrow with something above and below it.
        /// </summary>
        /// <param name="arrow">The arrow.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetArrow(FormulaLongArrow arrow, Setting setting)
        {
            var scale = setting.Scale;
            var above = Set(arrow.Above, setting.Above);
            var below = Set(arrow.Below, setting.Below);
            var shaft = FormulaDelimiter.Arrow(arrow.Code, double.Max(double.Max(above.Width, below.Width) + scale, 1.469 * scale), scale);
            var box = new FormulaBox();

            box.Append(shaft);

            if (above.Width > 0)
            {
                box.Place(above, (shaft.Width - above.Width) / 2, shaft.Height + 0.05 * scale + above.Depth);
            }

            if (below.Width > 0)
            {
                box.Place(below, (shaft.Width - below.Width) / 2, -shaft.Depth - 0.111 * scale - below.Height);
            }

            return box;
        }

        /// <summary>
        /// Sets a rectangle. Without a width it only makes room.
        /// </summary>
        /// <param name="rule">The rectangle.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetRule(FormulaRule rule, Setting setting)
        {
            var box = new FormulaBox { Width = rule.Width * setting.Scale, Height = rule.Height * setting.Scale };

            if (rule.Width > 0)
            {
                box.Add(FormulaPath.Rectangle(0, 0, box.Width, box.Height), FormulaPlace.At(0, 0));
            }

            return box;
        }

        /// <summary>
        /// Sets a part in a color, or on one.
        /// </summary>
        /// <param name="colored">The part.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetColored(FormulaColored colored, Setting setting)
        {
            var body = Set(colored.Body, setting);
            var margin = colored.Behind ? Padding * setting.Scale : 0;
            var box = new FormulaBox
            {
                Width = body.Width + 2 * margin,
                Height = body.Height + margin,
                Depth = body.Depth + margin,
                Italic = body.Italic,
                Skew = body.Skew,
                IsSign = body.IsSign && !colored.Behind
            };

            if (colored.Behind)
            {
                box.Add(FormulaPath.Rectangle(0, -box.Depth, box.Width, box.Height + box.Depth), FormulaPlace.At(0, 0), colored.Color);
            }

            box.Add(body, margin, 0, colored.Behind ? null : colored.Color);

            return box;
        }

        /// <summary>
        /// Sets a part with a line across.
        /// </summary>
        /// <param name="struck">The part.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetStruck(FormulaStruck struck, Setting setting)
        {
            var scale = setting.Scale;
            var box = new FormulaBox().With(Set(struck.Body, setting));

            if (struck.Strike == FormulaStrike.Not)
            {
                var slash = FormulaFont.Get("Main-Regular").Glyph(0xE020);
                var (left, right) = Bounds(slash.Outline);

                box.Add(slash.Outline, FormulaPlace.Stretched(scale, scale, box.Width / 2 - (left + right) / 2 * scale));
                box.Height = double.Max(box.Height, slash.Height * scale);
                box.Depth = double.Max(box.Depth, slash.Depth * scale);

                return box;
            }

            var thickness = 0.046 * scale;
            var margin = box.Width < scale ? 0.1 * scale : 0;
            var (top, bottom) = (box.Height + margin, -box.Depth - margin);

            if (struck.Strike is FormulaStrike.Up or FormulaStrike.Cross)
            {
                box.Add(FormulaPath.Stroke(0, bottom, box.Width, top, thickness), FormulaPlace.At(0, 0));
            }

            if (struck.Strike is FormulaStrike.Down or FormulaStrike.Cross)
            {
                box.Add(FormulaPath.Stroke(0, top, box.Width, bottom, thickness), FormulaPlace.At(0, 0));
            }

            if (struck.Strike == FormulaStrike.Level)
            {
                box.Add(FormulaPath.Stroke(0, XHeight / 2 * scale, box.Width, XHeight / 2 * scale, thickness), FormulaPlace.At(0, 0));
            }

            (box.Height, box.Depth) = (top, -bottom);

            return box;
        }

        /// <summary>
        /// Sets a part with a frame.
        /// </summary>
        /// <param name="framed">The part.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetFramed(FormulaFramed framed, Setting setting)
        {
            var body = Set(framed.Body, setting);
            var margin = Padding + Rule;
            var box = new FormulaBox { Width = body.Width + 2 * margin, Height = body.Height + margin, Depth = body.Depth + margin };
            var size = box.Height + box.Depth;

            box.Add(body, margin, 0);
            box.Add(FormulaPath.Rectangle(0, -box.Depth, box.Width, Rule), FormulaPlace.At(0, 0));
            box.Add(FormulaPath.Rectangle(0, box.Height - Rule, box.Width, Rule), FormulaPlace.At(0, 0));
            box.Add(FormulaPath.Rectangle(0, -box.Depth, Rule, size), FormulaPlace.At(0, 0));
            box.Add(FormulaPath.Rectangle(box.Width - Rule, -box.Depth, Rule, size), FormulaPlace.At(0, 0));

            return box;
        }

        /// <summary>
        /// Sets the room of a part, or a part without its room.
        /// </summary>
        /// <param name="phantom">The part.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetPhantom(FormulaPhantom phantom, Setting setting)
        {
            var body = Set(phantom.Body, setting);
            var box = new FormulaBox
            {
                Width = phantom.Wide ? body.Width : 0,
                Height = phantom.High ? body.Height : 0,
                Depth = phantom.High ? body.Depth : 0
            };

            if (phantom.Shown)
            {
                box.Add(body, 0, 0);
            }

            return box;
        }

        /// <summary>
        /// Sets rows and columns.
        /// </summary>
        /// <param name="array">The array.</param>
        /// <param name="setting">The size.</param>
        /// <returns>The box.</returns>
        private static FormulaBox SetArray(FormulaArray array, Setting setting)
        {
            var layout = array.Layout;
            var inner = setting with
            {
                Style = layout switch
                {
                    FormulaArrayLayout.Matrix or FormulaArrayLayout.Cases => setting.Column == 0 ? FormulaStyle.Text : setting.Style,
                    FormulaArrayLayout.Small => setting.Column == 2 ? FormulaStyle.Tiny : FormulaStyle.Script,
                    _ => setting.Column == 0 ? FormulaStyle.Display : setting.Style
                }
            };
            var scale = setting.Scale;
            var skip = 1.2 * scale * layout switch { FormulaArrayLayout.Small => 0.5, FormulaArrayLayout.Cases or FormulaArrayLayout.LargeCases => 1.2, _ => 1 };
            var isSpread = layout is FormulaArrayLayout.Aligned or FormulaArrayLayout.Lines;
            var columns = array.Rows.Count == 0 ? 0 : array.Rows.Max(x => x.Count);
            var cells = array.Rows.Select(row => row.Select((cell, i) => Set(Cell(cell, i), inner)).ToArray()).ToArray();
            var widths = Enumerable.Range(0, columns).Select(i => cells.Max(row => i < row.Length ? row[i].Width : 0)).ToArray();
            var lefts = new double[columns];
            var margin = array.Lines.Contains(0) || array.Lines.Contains(columns) ? 0.5 * scale : 0;
            var width = margin;

            for (var i = 0; i < columns; i++)
            {
                width += i == 0 ? 0 : Gap(i);
                lefts[i] = width;
                width += widths[i];
            }

            width += margin;

            // the baselines, counted downwards from the upper edge
            var baselines = new double[cells.Length];
            var edges = new double[cells.Length + 1];
            var total = 0d;

            for (var i = 0; i < cells.Length; i++)
            {
                var height = double.Max(0.7 * skip, cells[i].Max(x => x.Height));
                var depth = double.Max(0.3 * skip, cells[i].Max(x => x.Depth));
                var gap = array.Gaps[i] * scale;

                if (gap > 0)
                {
                    depth = double.Max(depth, gap + 0.3 * skip);
                    gap = 0;
                }

                edges[i] = total;
                total += height;
                baselines[i] = total;
                total += depth + gap + (isSpread && i < cells.Length - 1 ? 0.3 * scale : 0);
            }

            edges[^1] = total;

            var top = total / 2 + Axis * scale;
            var box = new FormulaBox { Width = width, Height = top, Depth = total - top };

            for (var row = 0; row < cells.Length; row++)
            {
                for (var column = 0; column < cells[row].Length; column++)
                {
                    var cell = cells[row][column];
                    var room = widths[column] - cell.Width;

                    box.Add(cell, lefts[column] + Alignment(column) switch { 'l' => 0, 'r' => room, _ => room / 2 }, top - baselines[row]);
                }
            }

            foreach (var line in array.Lines)
            {
                var x = line == 0 ? 0 : line >= columns ? width - Rule * scale : lefts[line] - Gap(line) / 2 - Rule * scale / 2;

                box.Add(FormulaPath.Rectangle(x, -box.Depth, Rule * scale, total), FormulaPlace.At(0, 0));
            }

            foreach (var rule in array.Rules)
            {
                box.Add(FormulaPath.Rectangle(0, top - edges[int.Min(rule, edges.Length - 1)] - Rule * scale / 2, width, Rule * scale), FormulaPlace.At(0, 0));
            }

            if (array.Opening.Length + array.Closing.Length == 0)
            {
                return box;
            }

            var size = Size(box.Height, box.Depth, scale);

            return Enclose(box, FormulaDelimiter.Bracket(array.Opening, size, scale), FormulaDelimiter.Bracket(array.Closing, size, scale));

            // a relation at the beginning of a cell is one to what stands in the cell before
            FormulaNode Cell(FormulaNode cell, int column)
            {
                return layout == FormulaArrayLayout.Aligned && column % 2 == 1 && cell is FormulaGroup group ? new FormulaGroup([new FormulaGroup([]), .. group.Parts]) : cell;
            }

            // the space before a column
            double Gap(int column)
            {
                return scale * layout switch
                {
                    FormulaArrayLayout.Aligned => column % 2 == 1 ? 0 : 1,
                    FormulaArrayLayout.Small => 0.39,
                    _ => 1
                };
            }

            char Alignment(int column)
            {
                return column < array.Columns.Length ? array.Columns[column] : layout switch
                {
                    FormulaArrayLayout.Aligned => column % 2 == 0 ? 'r' : 'l',
                    FormulaArrayLayout.Cases or FormulaArrayLayout.LargeCases => 'l',
                    _ => 'c'
                };
            }
        }

        /// <summary>
        /// Returns from where to where a shape reaches.
        /// </summary>
        /// <param name="path">The shape.</param>
        /// <returns>The left and the right edge.</returns>
        private static (double Left, double Right) Bounds(FormulaPath path)
        {
            return path.Curves.Count == 0 ? (0, 0) : (path.Curves.Min(x => x.X0), path.Curves.Max(x => x.X0));
        }

        /// <summary>
        /// Draws an ellipse as a line.
        /// </summary>
        /// <param name="wide">Half its width.</param>
        /// <param name="high">Half its height.</param>
        /// <param name="thickness">How thick the line is.</param>
        /// <returns>The shape, around the origin.</returns>
        private static FormulaPath Ring(double wide, double high, double thickness)
        {
            const int steps = 16;

            var path = new FormulaPath();

            // the inner edge runs the other way around, which leaves the middle open
            foreach (var (side, direction) in new[] { (thickness / 2, 1), (-thickness / 2, -1) })
            {
                var (a, b) = (wide + side, high + side);

                for (var i = 0; i < steps; i++)
                {
                    var step = direction * double.Tau / steps;
                    var (from, to) = (i * step, (i + 1) * step);
                    var reach = 1 / double.Cos(step / 2);

                    path.Add(new FormulaCurve
                    (
                        a * double.Cos(from), b * double.Sin(from),
                        a * reach * double.Cos((from + to) / 2), b * reach * double.Sin((from + to) / 2),
                        a * double.Cos(to), b * double.Sin(to)
                    ));
                }
            }

            return path;
        }
    }
}

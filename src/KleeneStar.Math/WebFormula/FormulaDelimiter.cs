using System.Collections.Generic;
using System.Linq;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// The signs that grow with what they belong to: brackets, the root, curly brackets and arrows.
    /// </summary>
    internal static class FormulaDelimiter
    {
        /// <summary>
        /// The height of the middle of a fraction line, which brackets are centered on.
        /// </summary>
        public const double Axis = 0.25;

        /// <summary>
        /// The thickness of a line.
        /// </summary>
        public const double Rule = 0.04;

        /// <summary>
        /// The space a bracket takes that is not there.
        /// </summary>
        public const double Blank = 0.12;

        private static readonly string[] _fonts = ["Main-Regular", "Size1-Regular", "Size2-Regular", "Size3-Regular", "Size4-Regular"];

        /// <summary>
        /// What a bracket is put together from when no font has it large enough: the font, the upper end, the
        /// middle, the lower end and what is stretched between them. Zero where the stretched part goes on.
        /// </summary>
        private static readonly Dictionary<string, (string Font, int Top, int Middle, int Bottom, int Repeat)> _pieces = new()
        {
            ["("] = ("Size4-Regular", 0x239B, 0, 0x239D, 0x239C), [")"] = ("Size4-Regular", 0x239E, 0, 0x23A0, 0x239F),
            ["["] = ("Size4-Regular", 0x23A1, 0, 0x23A3, 0x23A2), ["]"] = ("Size4-Regular", 0x23A4, 0, 0x23A6, 0x23A5),
            ["⌈"] = ("Size4-Regular", 0x23A1, 0, 0, 0x23A2), ["⌉"] = ("Size4-Regular", 0x23A4, 0, 0, 0x23A5),
            ["⌊"] = ("Size4-Regular", 0, 0, 0x23A3, 0x23A2), ["⌋"] = ("Size4-Regular", 0, 0, 0x23A6, 0x23A5),
            ["{"] = ("Size4-Regular", 0x23A7, 0x23A8, 0x23A9, 0x23AA), ["}"] = ("Size4-Regular", 0x23AB, 0x23AC, 0x23AD, 0x23AA),
            ["|"] = ("Size1-Regular", 0, 0, 0, 0x2223), ["‖"] = ("Size1-Regular", 0, 0, 0, 0x2225),
            ["↑"] = ("Size1-Regular", 0x2191, 0, 0, 0x23D0), ["↓"] = ("Size1-Regular", 0, 0, 0x2193, 0x23D0), ["↕"] = ("Size1-Regular", 0x2191, 0, 0x2193, 0x23D0),
            ["⇑"] = ("Size1-Regular", 0x21D1, 0, 0, 0x2016), ["⇓"] = ("Size1-Regular", 0, 0, 0x21D3, 0x2016), ["⇕"] = ("Size1-Regular", 0x21D1, 0, 0x21D3, 0x2016)
        };

        /// <summary>
        /// Draws a sign.
        /// </summary>
        /// <param name="glyph">The sign.</param>
        /// <param name="scale">The size.</param>
        /// <returns>The box.</returns>
        public static FormulaBox Draw(FormulaGlyph glyph, double scale)
        {
            var box = new FormulaBox
            {
                Width = (glyph.Width + glyph.Italic) * scale,
                Height = glyph.Height * scale,
                Depth = glyph.Depth * scale,
                Italic = glyph.Italic * scale,
                Skew = glyph.Skew * scale,
                IsSign = true
            };

            box.Add(glyph.Outline, FormulaPlace.Stretched(scale, scale));

            return box;
        }

        /// <summary>
        /// Draws a bracket.
        /// </summary>
        /// <param name="bracket">The bracket; blank for none.</param>
        /// <param name="size">The height it has to have at least, from its upper to its lower end.</param>
        /// <param name="scale">The size of the font.</param>
        /// <returns>The bracket, centered on the axis.</returns>
        public static FormulaBox Bracket(string bracket, double size, double scale)
        {
            if (string.IsNullOrEmpty(bracket))
            {
                return new FormulaBox { Width = Blank * scale };
            }

            // two bars are another sign than one and a half of them
            var code = bracket switch { "|" => 0x2223, "‖" => 0x2225, _ => bracket[0] };
            var isPiled = _pieces.ContainsKey(bracket);
            FormulaGlyph largest = null;

            foreach (var font in _fonts)
            {
                // the bars and arrows of the larger fonts are pieces
                var glyph = font == _fonts[0] || _pieces.GetValueOrDefault(bracket).Font is null or "Size4-Regular" ? FormulaFont.Get(font).Glyph(code) : null;

                largest = glyph ?? largest;

                if (glyph is not null && (glyph.Height + glyph.Depth) * scale >= size - 1e-6)
                {
                    break;
                }
            }

            var box = isPiled && (largest.Height + largest.Depth) * scale < size - 1e-6 ? Pile(_pieces[bracket], size, scale) : Draw(largest, scale);

            return Center(box, scale);
        }

        /// <summary>
        /// Moves a box so that its middle lies on the axis.
        /// </summary>
        /// <param name="box">The box.</param>
        /// <param name="scale">The size of the font.</param>
        /// <returns>The box.</returns>
        public static FormulaBox Center(FormulaBox box, double scale)
        {
            var half = (box.Height + box.Depth) / 2;
            var centered = new FormulaBox { Width = box.Width, Italic = box.Italic, Height = half + Axis * scale, Depth = half - Axis * scale };

            centered.Add(box, 0, centered.Height - box.Height);

            return centered;
        }

        /// <summary>
        /// Puts a bracket together from its pieces.
        /// </summary>
        /// <param name="pieces">The pieces.</param>
        /// <param name="size">The height.</param>
        /// <param name="scale">The size of the font.</param>
        /// <returns>The bracket; it stands on the baseline.</returns>
        private static FormulaBox Pile((string Font, int Top, int Middle, int Bottom, int Repeat) pieces, double size, double scale)
        {
            var font = FormulaFont.Get(pieces.Font);
            var ends = new[] { pieces.Top, pieces.Middle, pieces.Bottom }.Select(x => x == 0 ? null : font.Glyph(x)).ToArray();
            var repeat = font.Glyph(pieces.Repeat);
            var box = new FormulaBox { Width = repeat.Width * scale, Height = double.Max(size, ends.Sum(x => x is null ? 0 : x.Height + x.Depth) * scale) };
            var top = box.Height;
            var middle = ends[1] is { } centre ? (box.Height + (centre.Height + centre.Depth) * scale) / 2 : 0;
            var bottom = ends[2] is { } last ? (last.Height + last.Depth) * scale : 0;

            top = Piece(ends[0], top);

            if (ends[1] is not null)
            {
                Fill(top, middle);
                top = Piece(ends[1], middle);
            }

            Fill(top, bottom);
            Piece(ends[2], bottom);

            return box;

            // draws a piece below a height and returns where it ends
            double Piece(FormulaGlyph glyph, double from)
            {
                if (glyph is null)
                {
                    return from;
                }

                box.Add(glyph.Outline, FormulaPlace.Stretched(scale, scale, 0, from - glyph.Height * scale));

                return from - (glyph.Height + glyph.Depth) * scale;
            }

            // stretches what is between two pieces; it reaches a little into them, or a gap would shine through
            void Fill(double from, double to)
            {
                const double overlap = 0.01;

                if (from - to <= 1e-6)
                {
                    return;
                }

                var upper = from < box.Height ? from + overlap : from;
                var lower = to > 0 ? to - overlap : to;
                var stretch = (upper - lower) / (repeat.Height + repeat.Depth);

                box.Add(repeat.Outline, FormulaPlace.Stretched(scale, stretch, 0, lower + repeat.Depth * stretch));
            }
        }

        /// <summary>
        /// Draws the sign of a root.
        /// </summary>
        /// <param name="size">The height it has to have at least.</param>
        /// <param name="scale">The size of the font.</param>
        /// <returns>The sign; its upper end is where the line begins, and it stands on the baseline.</returns>
        public static FormulaBox Surd(double size, double scale)
        {
            var glyph = _fonts.Select(x => FormulaFont.Get(x).Glyph(0x221A)).FirstOrDefault(x => (x.Height + x.Depth) * scale >= size);

            if (glyph is not null)
            {
                var surd = Draw(glyph, scale);
                var standing = new FormulaBox { Width = surd.Width, Height = surd.Height + surd.Depth };

                standing.Add(surd, 0, surd.Depth);

                return standing;
            }

            return Pile(("Size4-Regular", 0xE001, 0, 0x23B7, 0xE000), size, scale);
        }

        /// <summary>
        /// Draws a curly bracket that lies on its side.
        /// </summary>
        /// <param name="width">The width.</param>
        /// <param name="scale">The size of the font.</param>
        /// <param name="isAbove">Whether its tip points up.</param>
        /// <returns>The bracket; it stands on the baseline.</returns>
        public static FormulaBox Brace(double width, double scale, bool isAbove)
        {
            var height = 0.36 * scale;
            var half = height / 2;
            var thick = 0.035 * scale;
            var turn = double.Min(0.42 * scale, width / 4);
            var middle = width / 2;
            var path = new FormulaPath();
            var (x, y) = (0d, 0d);

            // over the upper edge to the right and under the lower one back
            Curve(0.1 * turn, half + thick, turn, half + thick);
            Line(middle - turn, half + thick);
            Curve(middle - 0.1 * turn, half + thick, middle, height);
            Curve(middle + 0.1 * turn, half + thick, middle + turn, half + thick);
            Line(width - turn, half + thick);
            Curve(width - 0.1 * turn, half + thick, width, 0);
            Curve(width - 0.35 * turn, half - thick, width - turn, half - thick);
            Line(middle + turn, half - thick);
            Curve(middle + 0.2 * turn, half - thick, middle, height);
            Curve(middle - 0.2 * turn, half - thick, middle - turn, half - thick);
            Line(turn, half - thick);
            Curve(0.35 * turn, half - thick, 0, 0);

            var box = new FormulaBox { Width = width, Height = height };

            box.Add(path, isAbove ? FormulaPlace.At(0, 0) : FormulaPlace.Stretched(1, -1, 0, height));

            return box;

            void Curve(double cx, double cy, double x1, double y1)
            {
                path.Add(new FormulaCurve(x, y, cx, cy, x1, y1));
                (x, y) = (x1, y1);
            }

            void Line(double x1, double y1)
            {
                Curve((x + x1) / 2, (y + y1) / 2, x1, y1);
            }
        }

        /// <summary>
        /// Draws an arrow of a length.
        /// </summary>
        /// <param name="code">The code point of the arrow.</param>
        /// <param name="width">The length it has to have at least.</param>
        /// <param name="scale">The size of the font.</param>
        /// <returns>The arrow, at the height it has in a formula.</returns>
        public static FormulaBox Arrow(int code, double width, double scale)
        {
            const double bearing = 0.056;
            const double overlap = 0.3;

            var font = FormulaFont.Get("Main-Regular");
            var length = double.Max(width, (1 - 2 * bearing) * scale);
            var box = new FormulaBox { Width = length, Height = 0.511 * scale, Depth = 0.011 * scale };
            var isDouble = code is 0x21D0 or 0x21D2 or 0x21D4;
            var toLeft = code is 0x2190 or 0x21D0 or 0x2194 or 0x21D4;
            var toRight = code is not (0x2190 or 0x21D0);

            if (toLeft)
            {
                box.Add(font.Glyph(isDouble ? 0x21D0 : 0x2190).Outline, FormulaPlace.Stretched(scale, scale, -bearing * scale));
            }

            if (toRight)
            {
                box.Add(font.Glyph(isDouble ? 0x21D2 : 0x2192).Outline, FormulaPlace.Stretched(scale, scale, length - (1 - bearing) * scale));
            }

            // the shaft ends within the heads
            var left = toLeft ? overlap * scale : 0;
            var right = toRight ? overlap * scale : 0;

            foreach (var height in isDouble ? new[] { 0.133, 0.327 } : [Axis - Rule / 2])
            {
                box.Add(FormulaPath.Rectangle(left, height * scale, length - left - right, Rule * scale), FormulaPlace.At(0, 0));
            }

            if (code == 0x21A6)
            {
                box.Add(FormulaPath.Rectangle(0, 0, Rule * scale, 0.5 * scale), FormulaPlace.At(0, 0));
            }

            return box;
        }
    }
}

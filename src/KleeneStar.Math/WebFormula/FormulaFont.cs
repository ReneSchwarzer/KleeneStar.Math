using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// A letter or sign of a font with the measures TeX sets it by, in parts of the size of the font.
    /// </summary>
    /// <param name="Outline">What is drawn.</param>
    /// <param name="Width">The way to the next sign.</param>
    /// <param name="Height">The height above the baseline.</param>
    /// <param name="Depth">The depth below the baseline.</param>
    /// <param name="Italic">How far a slanted sign leans out of its width.</param>
    /// <param name="Skew">How far to the right of its middle an accent stands.</param>
    internal sealed record FormulaGlyph(FormulaPath Outline, double Width, double Height, double Depth, double Italic, double Skew);

    /// <summary>
    /// One of the fonts of KaTeX, read from the TrueType file the assembly carries.
    /// </summary>
    /// <remarks>
    /// The fonts a PDF knows by itself hold no mathematical signs, and a server need not have any installed.
    /// The files come from <c>tools/math/build.mjs</c> and nowhere else, so only what they use of the format is
    /// read: simple and composed glyphs, and the character map of format 4.
    /// </remarks>
    internal sealed class FormulaFont
    {
        private static readonly ConcurrentDictionary<string, FormulaFont> _fonts = new();
        private static readonly Lazy<Dictionary<(string Font, int Code), double[]>> _measures = new(ReadMeasures);

        private readonly string _name;
        private readonly byte[] _data;
        private readonly Dictionary<string, int> _tables = [];
        private readonly Dictionary<int, int> _indices = [];
        private readonly ConcurrentDictionary<int, FormulaGlyph> _glyphs = new();
        private readonly double _unit;
        private readonly bool _wide;

        /// <summary>
        /// Returns a font.
        /// </summary>
        /// <param name="name">The name without the prefix, such as <c>Main-Regular</c>.</param>
        /// <returns>The font.</returns>
        public static FormulaFont Get(string name)
        {
            return _fonts.GetOrAdd(name, x => new FormulaFont(x));
        }

        /// <summary>
        /// Opens a file the assembly carries in <c>Fonts</c>.
        /// </summary>
        /// <param name="name">The name of the file.</param>
        /// <returns>The content.</returns>
        internal static Stream Open(string name)
        {
            return typeof(FormulaFont).Assembly.GetManifestResourceStream("KleeneStar.Math.Fonts." + name)
                ?? throw new FileNotFoundException(name);
        }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="name">The name without the prefix.</param>
        private FormulaFont(string name)
        {
            using var stream = Open($"KaTeX_{name}.ttf");
            using var memory = new MemoryStream();

            stream.CopyTo(memory);

            _name = name;
            _data = memory.ToArray();

            for (var i = 0; i < Word(4); i++)
            {
                var entry = 12 + i * 16;

                _tables[System.Text.Encoding.ASCII.GetString(_data, entry, 4)] = (int)BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(entry + 8));
            }

            _unit = Word(_tables["head"] + 18);
            _wide = Word(_tables["head"] + 50) == 1;

            ReadCharacters();
        }

        /// <summary>
        /// Returns a sign.
        /// </summary>
        /// <param name="code">The code point.</param>
        /// <returns>The sign; null when the font has none.</returns>
        public FormulaGlyph Glyph(int code)
        {
            return _indices.ContainsKey(code) ? _glyphs.GetOrAdd(code, ReadGlyph) : null;
        }

        /// <summary>
        /// Reads which glyph stands for a character.
        /// </summary>
        private void ReadCharacters()
        {
            var map = _tables["cmap"];
            var table = map + (int)BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(map + 8));
            var segments = Word(table + 6) / 2;

            for (var i = 0; i < segments; i++)
            {
                var last = Word(table + 14 + 2 * i);
                var first = Word(table + 16 + 2 * (segments + i));
                var delta = Word(table + 16 + 2 * (2 * segments + i));
                var position = table + 16 + 2 * (3 * segments + i);
                var offset = Word(position);

                for (var code = first; code <= last && code != 0xFFFF; code++)
                {
                    var index = offset == 0 ? code : Word(position + offset + 2 * (code - first));

                    if (index != 0)
                    {
                        _indices[code] = (index + delta) & 0xFFFF;
                    }
                }
            }
        }

        /// <summary>
        /// Reads a sign.
        /// </summary>
        /// <param name="code">The code point.</param>
        /// <returns>The sign.</returns>
        private FormulaGlyph ReadGlyph(int code)
        {
            var index = _indices[code];
            var outline = new FormulaPath();

            ReadOutline(index, outline, FormulaPlace.Stretched(1 / _unit, 1 / _unit), 0);

            var count = Word(_tables["hhea"] + 34);
            var width = Word(_tables["hmtx"] + 4 * int.Min(index, count - 1)) / _unit;

            if (_measures.Value.TryGetValue((_name, code), out var measures))
            {
                // the browser goes by the width in the font, and the two differ for several integrals in a row
                return new FormulaGlyph(outline, width > 0 ? width : measures[4], measures[1], measures[0], measures[2], measures[3]);
            }

            // a few signs are in the font and not in the measures
            var (height, depth) = (0d, 0d);

            foreach (var curve in outline.Curves)
            {
                height = double.Max(height, curve.Y0);
                depth = double.Max(depth, -curve.Y0);
            }

            return new FormulaGlyph(outline, width, height, depth, 0, 0);
        }

        /// <summary>
        /// Reads the outline of a glyph.
        /// </summary>
        /// <param name="index">The glyph.</param>
        /// <param name="path">Receives the outline.</param>
        /// <param name="place">Where it lies.</param>
        /// <param name="depth">How many glyphs it is a part of.</param>
        private void ReadOutline(int index, FormulaPath path, FormulaPlace place, int depth)
        {
            var (start, end) = (Location(index), Location(index + 1));

            if (start == end || depth > 4)
            {
                return;
            }

            var position = _tables["glyf"] + start;
            var contours = Signed(position);

            position += 10;

            if (contours < 0)
            {
                ReadParts(position, path, place, depth);
                return;
            }

            var ends = new int[contours];

            for (var i = 0; i < contours; i++, position += 2)
            {
                ends[i] = Word(position);
            }

            var points = contours == 0 ? 0 : ends[^1] + 1;
            var flags = new byte[points];

            // the instructions are for screens of former times
            position += 2 + Word(position);

            for (var i = 0; i < points; i++)
            {
                flags[i] = _data[position++];

                if ((flags[i] & 8) != 0)
                {
                    for (var repeat = _data[position++]; repeat > 0; repeat--, i++)
                    {
                        flags[i + 1] = flags[i];
                    }
                }
            }

            var x = ReadCoordinates(flags, 2, 16, ref position);
            var y = ReadCoordinates(flags, 4, 32, ref position);

            for (int contour = 0, first = 0; contour < contours; first = ends[contour++] + 1)
            {
                AddContour(path, place, x, y, flags, first, ends[contour] - first + 1);
            }
        }

        /// <summary>
        /// Reads the glyphs another one is composed of.
        /// </summary>
        /// <param name="position">Where the first part is described.</param>
        /// <param name="path">Receives the outline.</param>
        /// <param name="place">Where the whole lies.</param>
        /// <param name="depth">How many glyphs the whole is a part of.</param>
        private void ReadParts(int position, FormulaPath path, FormulaPlace place, int depth)
        {
            for (var flags = 32; (flags & 32) != 0;)
            {
                flags = Word(position);

                var index = Word(position + 2);
                var words = (flags & 1) != 0;
                var x = words ? Signed(position + 4) : (sbyte)_data[position + 4];
                var y = words ? Signed(position + 6) : (sbyte)_data[position + 5];
                var (xx, xy, yx, yy) = (1d, 0d, 0d, 1d);

                position += words ? 8 : 6;

                if ((flags & 8) != 0)
                {
                    xx = yy = Signed(position) / 16384d;
                    position += 2;
                }
                else if ((flags & 64) != 0)
                {
                    (xx, yy) = (Signed(position) / 16384d, Signed(position + 2) / 16384d);
                    position += 4;
                }
                else if ((flags & 128) != 0)
                {
                    (xx, xy) = (Signed(position) / 16384d, Signed(position + 2) / 16384d);
                    (yx, yy) = (Signed(position + 4) / 16384d, Signed(position + 6) / 16384d);
                    position += 8;
                }

                ReadOutline(index, path, place.Of(new FormulaPlace(xx, xy, yx, yy, x, y)), depth + 1);
            }
        }

        /// <summary>
        /// Reads the coordinates of the points in one direction, each told from the one before.
        /// </summary>
        /// <param name="flags">The flags of the points.</param>
        /// <param name="isShort">The flag of a way of one byte.</param>
        /// <param name="isSame">The flag of no way, or of the direction of a short one.</param>
        /// <param name="position">Where the coordinates stand; behind them afterwards.</param>
        /// <returns>The coordinates.</returns>
        private double[] ReadCoordinates(byte[] flags, int isShort, int isSame, ref int position)
        {
            var coordinates = new double[flags.Length];
            var value = 0;

            for (var i = 0; i < flags.Length; i++)
            {
                if ((flags[i] & isShort) != 0)
                {
                    value += (flags[i] & isSame) != 0 ? _data[position] : -_data[position];
                    position++;
                }
                else if ((flags[i] & isSame) == 0)
                {
                    value += Signed(position);
                    position += 2;
                }

                coordinates[i] = value;
            }

            return coordinates;
        }

        /// <summary>
        /// Adds a closed line. Between two control points lies a point of the line that is not written down.
        /// </summary>
        /// <param name="path">Receives the line.</param>
        /// <param name="place">Where it lies.</param>
        /// <param name="x">The points, to the right.</param>
        /// <param name="y">The points, upwards.</param>
        /// <param name="flags">The flags of the points, the first of which tells a point of the line.</param>
        /// <param name="first">The first point.</param>
        /// <param name="count">The number of points.</param>
        private static void AddContour(FormulaPath path, FormulaPlace place, double[] x, double[] y, byte[] flags, int first, int count)
        {
            if (count < 2)
            {
                return;
            }

            (double X, double Y, bool On) At(int i)
            {
                var index = first + i % count;
                var (px, py) = place.Of(x[index], y[index]);

                return (px, py, (flags[index] & 1) != 0);
            }

            var start = At(0);
            var skipped = 0;

            if (!start.On)
            {
                var last = At(count - 1);

                start = last.On ? last : ((start.X + last.X) / 2, (start.Y + last.Y) / 2, true);
                skipped = last.On ? count - 1 : -1;
            }

            var from = start;

            for (var i = 1; i <= count; i++)
            {
                var point = At(skipped + i + count);

                if (point.On)
                {
                    path.Add(new FormulaCurve(from.X, from.Y, (from.X + point.X) / 2, (from.Y + point.Y) / 2, point.X, point.Y));
                    from = point;
                    continue;
                }

                var next = i == count ? start : At(skipped + i + 1 + count);

                if (next.On)
                {
                    i++;
                }
                else
                {
                    next = ((point.X + next.X) / 2, (point.Y + next.Y) / 2, true);
                }

                path.Add(new FormulaCurve(from.X, from.Y, point.X, point.Y, next.X, next.Y));
                from = next;
            }

            if (from.X != start.X || from.Y != start.Y)
            {
                path.Add(new FormulaCurve(from.X, from.Y, (from.X + start.X) / 2, (from.Y + start.Y) / 2, start.X, start.Y));
            }
        }

        /// <summary>
        /// Returns where the outline of a glyph stands.
        /// </summary>
        /// <param name="index">The glyph.</param>
        /// <returns>The place within the outlines.</returns>
        private int Location(int index)
        {
            return _wide
                ? (int)BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(_tables["loca"] + 4 * index))
                : 2 * Word(_tables["loca"] + 2 * index);
        }

        /// <summary>
        /// Reads a number of two bytes.
        /// </summary>
        /// <param name="position">Where it stands.</param>
        /// <returns>The number.</returns>
        private int Word(int position)
        {
            return BinaryPrimitives.ReadUInt16BigEndian(_data.AsSpan(position));
        }

        /// <summary>
        /// Reads a number of two bytes that may be negative.
        /// </summary>
        /// <param name="position">Where it stands.</param>
        /// <returns>The number.</returns>
        private int Signed(int position)
        {
            return BinaryPrimitives.ReadInt16BigEndian(_data.AsSpan(position));
        }

        /// <summary>
        /// Reads the measures of TeX.
        /// </summary>
        /// <returns>Depth, height, italic correction, skew and width by font and code point.</returns>
        private static Dictionary<(string Font, int Code), double[]> ReadMeasures()
        {
            using var reader = new StreamReader(Open("metrics.txt"));
            var measures = new Dictionary<(string Font, int Code), double[]>();

            while (reader.ReadLine() is { } line)
            {
                var parts = line.Split(' ');

                measures[(parts[0], int.Parse(parts[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture))] =
                    Array.ConvertAll(parts[2..], x => double.Parse(x, CultureInfo.InvariantCulture));
            }

            return measures;
        }
    }
}

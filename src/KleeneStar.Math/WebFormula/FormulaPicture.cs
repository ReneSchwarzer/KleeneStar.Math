using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// Where a formula stands in its line.
    /// </summary>
    internal enum FormulaAlign
    {
        /// <summary>At the left edge.</summary>
        Left,

        /// <summary>In the middle.</summary>
        Center,

        /// <summary>At the right edge.</summary>
        Right
    }

    /// <summary>
    /// A formula as a picture: a PNG without a background, and its size on paper.
    /// </summary>
    /// <param name="Data">The PNG.</param>
    /// <param name="Width">The width, in points.</param>
    /// <param name="Height">The height, in points.</param>
    internal sealed record FormulaPicture(byte[] Data, float Width, float Height)
    {
        /// <summary>
        /// The size of the letters, in points: as much larger than the text around it as in the browser.
        /// </summary>
        private const double FontSize = 12;

        /// <summary>
        /// The pixels of a point, which is the sharpness of a good printer, and the most a picture may have.
        /// </summary>
        private const double Sharpness = 4;
        private const double MaxPixels = 4_000_000;

        /// <summary>
        /// The highest a formula is set, which is a little less than a page.
        /// </summary>
        private const double MaxHeight = 690;

        /// <summary>
        /// The space around a formula, since a slanted letter leans out of its box.
        /// </summary>
        private const double Margin = 1.5;

        /// <summary>
        /// Draws a formula. One that is wider than the line is set smaller.
        /// </summary>
        /// <param name="latex">The formula.</param>
        /// <param name="label">What stands at the right edge, such as the number of an equation; blank for none.</param>
        /// <param name="align">Where the formula stands.</param>
        /// <param name="lineWidth">The width of the line, in points.</param>
        /// <param name="scale">How large the formula is set, 1 for the size of the text. The label keeps its size.</param>
        /// <returns>The picture; null for a formula without anything to see.</returns>
        /// <exception cref="FormulaException">The formula is not complete or uses what is not known here.</exception>
        public static FormulaPicture Draw(string latex, string label, FormulaAlign align, double lineWidth, double scale = 1)
        {
            var (formula, own) = FormulaParser.Parse(latex);
            var body = FormulaLayout.Set(formula, FormulaStyle.Display);
            var mark = string.IsNullOrWhiteSpace(label) ? own : FormulaParser.Plain(label.Trim());
            var side = mark is null ? null : FormulaLayout.Set(mark, FormulaStyle.Text);

            if (body.Shapes.Count == 0 || body.Width <= 0)
            {
                return null;
            }

            // the label keeps its size, and the formula a distance from it
            var beside = side is null ? 0 : (side.Width + 1) * FontSize;
            var free = double.Max(lineWidth - 2 * Margin - beside, lineWidth / 4);
            var size = double.Min(FontSize * scale, double.Min(free / body.Width, MaxHeight / (body.Height + body.Depth)));
            var width = body.Width * size;
            var height = double.Max(body.Height * size, (side?.Height ?? 0) * FontSize) + Margin;
            var total = height + double.Max(body.Depth * size, (side?.Depth ?? 0) * FontSize) + Margin;
            var line = side is null ? width + 2 * Margin : lineWidth;

            // a formula in the middle of the line gives way to a label it would run into
            var left = side is null ? Margin : align switch
            {
                FormulaAlign.Left => Margin,
                FormulaAlign.Right => Margin + free - width,
                _ => double.Min((line - width) / 2, Margin + free - width)
            };
            var sharpness = double.Min(Sharpness, double.Sqrt(MaxPixels / (line * total)));
            var canvas = new FormulaCanvas((int)double.Ceiling(line * sharpness), (int)double.Ceiling(total * sharpness));

            canvas.Draw(body, left * sharpness, height * sharpness, size * sharpness);

            if (side is not null)
            {
                canvas.Draw(side, (line - Margin - side.Width * FontSize) * sharpness, height * sharpness, FontSize * sharpness);
            }

            return new FormulaPicture(canvas.ToPng(), (float)(canvas.Width / sharpness), (float)(canvas.Height / sharpness));
        }
    }

    /// <summary>
    /// The pixels a formula is drawn on.
    /// </summary>
    internal sealed class FormulaCanvas
    {
        private static readonly uint[] _checks = Checks();

        private readonly byte[] _pixels;

        /// <summary>
        /// Returns the width in pixels.
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Returns the height in pixels.
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// Initializes a new instance of the class: nothing is drawn, everything shines through.
        /// </summary>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        public FormulaCanvas(int width, int height)
        {
            (Width, Height) = (int.Max(width, 1), int.Max(height, 1));
            _pixels = new byte[Width * Height * 4];
        }

        /// <summary>
        /// Draws a box.
        /// </summary>
        /// <param name="box">The box.</param>
        /// <param name="x">Its left edge.</param>
        /// <param name="y">Its baseline, counted downwards.</param>
        /// <param name="size">The pixels of its unit.</param>
        public void Draw(FormulaBox box, double x, double y, double size)
        {
            foreach (var shape in box.Shapes)
            {
                Draw(shape.Path, new FormulaPlace(size, 0, 0, -size, x, y).Of(shape.Place), shape.Color ?? 0);
            }
        }

        /// <summary>
        /// Draws a shape with smooth edges: a pixel takes as much of the color as the shape covers of it.
        /// </summary>
        /// <param name="path">The shape.</param>
        /// <param name="place">Its place in pixels, counted downwards.</param>
        /// <param name="color">The color.</param>
        private void Draw(FormulaPath path, FormulaPlace place, int color)
        {
            if (path.Curves.Count == 0)
            {
                return;
            }

            var (left, top, right, bottom) = (double.MaxValue, double.MaxValue, double.MinValue, double.MinValue);

            foreach (var curve in path.Curves)
            {
                Include(place.Of(curve.X0, curve.Y0));
                Include(place.Of(curve.Cx, curve.Cy));
            }

            var (x0, y0) = ((int)double.Floor(double.Clamp(left, 0, Width)), (int)double.Floor(double.Clamp(top, 0, Height)));
            var (x1, y1) = ((int)double.Ceiling(double.Clamp(right, 0, Width)), (int)double.Ceiling(double.Clamp(bottom, 0, Height)));
            var (width, height) = (x1 - x0, y1 - y0);

            if (width <= 0 || height <= 0)
            {
                return;
            }

            // how much the covered area changes from one pixel to the next
            var changes = new float[(width + 2) * height];

            foreach (var curve in path.Curves)
            {
                var (ax, ay) = place.Of(curve.X0, curve.Y0);
                var (cx, cy) = place.Of(curve.Cx, curve.Cy);
                var (bx, by) = place.Of(curve.X1, curve.Y1);
                var bend = double.Abs(ax - 2 * cx + bx) + double.Abs(ay - 2 * cy + by);
                var steps = int.Clamp((int)double.Ceiling(double.Sqrt(bend * 2)), 1, 64);
                var (px, py) = (ax - x0, ay - y0);

                for (var i = 1; i <= steps; i++)
                {
                    var t = (double)i / steps;
                    var s = 1 - t;
                    var (nx, ny) = (s * s * ax + 2 * s * t * cx + t * t * bx - x0, s * s * ay + 2 * s * t * cy + t * t * by - y0);

                    Edge(changes, width, height, px, py, nx, ny);
                    (px, py) = (nx, ny);
                }
            }

            for (var row = 0; row < height; row++)
            {
                var covered = 0f;

                for (var column = 0; column < width; column++)
                {
                    covered += changes[row * (width + 2) + column];

                    Blend((y0 + row) * Width + x0 + column, float.Min(float.Abs(covered), 1), color);
                }
            }

            void Include((double X, double Y) point)
            {
                (left, right) = (double.Min(left, point.X), double.Max(right, point.X));
                (top, bottom) = (double.Min(top, point.Y), double.Max(bottom, point.Y));
            }
        }

        /// <summary>
        /// Enters an edge of a shape: everything to the right of it is covered, up to the edge that takes it
        /// back.
        /// </summary>
        /// <param name="changes">Receives the changes, two more in a row than there are pixels.</param>
        /// <param name="width">The pixels of a row.</param>
        /// <param name="height">The rows.</param>
        /// <param name="x0">The start, to the right.</param>
        /// <param name="y0">The start, downwards.</param>
        /// <param name="x1">The end, to the right.</param>
        /// <param name="y1">The end, downwards.</param>
        private static void Edge(float[] changes, int width, int height, double x0, double y0, double x1, double y1)
        {
            if (y0 == y1)
            {
                return;
            }

            var direction = 1;

            if (y0 > y1)
            {
                (x0, y0, x1, y1, direction) = (x1, y1, x0, y0, -1);
            }

            var slope = (x1 - x0) / (y1 - y0);

            for (var row = int.Max((int)double.Floor(y0), 0); row < height && row < y1; row++)
            {
                var from = double.Max(row, y0);
                var to = double.Min(row + 1, y1);

                if (to <= from)
                {
                    continue;
                }

                var share = (to - from) * direction;
                var (a, b) = (double.Clamp(x0 + (from - y0) * slope, 0, width), double.Clamp(x0 + (to - y0) * slope, 0, width));

                if (a > b)
                {
                    (a, b) = (b, a);
                }

                var start = row * (width + 2);
                var first = (int)a;

                if (b <= first + 1)
                {
                    // within one pixel
                    var rest = (a + b) / 2 - first;

                    changes[start + first] += (float)(share * (1 - rest));
                    changes[start + first + 1] += (float)(share * rest);
                    continue;
                }

                // across several: what lies to the right of the edge, pixel by pixel
                var former = 0d;

                for (var column = first; column < b; column++)
                {
                    var covered = (Area(column + 1) - Area(column)) * share;

                    changes[start + column] += (float)(covered - former);
                    former = covered;
                }

                changes[start + (int)double.Ceiling(b)] += (float)(share - former);

                // the area to the right of the edge and to the left of x, for an edge one row high
                double Area(double x)
                {
                    return x <= a ? 0 : x >= b ? x - (a + b) / 2 : (x - a) * (x - a) / (2 * (b - a));
                }
            }
        }

        /// <summary>
        /// Lays a color over a pixel.
        /// </summary>
        /// <param name="index">The pixel.</param>
        /// <param name="share">How much of it is covered.</param>
        /// <param name="color">The color.</param>
        private void Blend(int index, float share, int color)
        {
            if (share < 1 / 512f)
            {
                return;
            }

            var position = index * 4;
            var behind = _pixels[position + 3] / 255f * (1 - share);
            var total = share + behind;

            for (var i = 0; i < 3; i++)
            {
                _pixels[position + i] = (byte)(((color >> (16 - 8 * i) & 255) * share + _pixels[position + i] * behind) / total + 0.5f);
            }

            _pixels[position + 3] = (byte)(total * 255 + 0.5f);
        }

        /// <summary>
        /// Returns the picture as a PNG.
        /// </summary>
        /// <returns>The file.</returns>
        public byte[] ToPng()
        {
            using var file = new MemoryStream();
            using var rows = new MemoryStream();

            using (var packed = new ZLibStream(rows, CompressionLevel.Optimal, true))
            {
                for (var row = 0; row < Height; row++)
                {
                    packed.WriteByte(0);
                    packed.Write(_pixels, row * Width * 4, Width * 4);
                }
            }

            var header = new byte[13];

            BinaryPrimitives.WriteInt32BigEndian(header, Width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), Height);

            // eight bits for each of red, green, blue and how much shines through
            (header[8], header[9]) = (8, 6);

            file.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            Write(file, "IHDR"u8, header);
            Write(file, "IDAT"u8, rows.ToArray());
            Write(file, "IEND"u8, []);

            return file.ToArray();
        }

        /// <summary>
        /// Writes a chunk of a PNG.
        /// </summary>
        /// <param name="file">The file.</param>
        /// <param name="name">The name of the chunk.</param>
        /// <param name="data">Its content.</param>
        private static void Write(MemoryStream file, ReadOnlySpan<byte> name, ReadOnlySpan<byte> data)
        {
            Span<byte> number = stackalloc byte[4];
            var check = uint.MaxValue;

            BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            file.Write(number);
            file.Write(name);
            file.Write(data);

            foreach (var value in name)
            {
                check = _checks[(check ^ value) & 255] ^ check >> 8;
            }

            foreach (var value in data)
            {
                check = _checks[(check ^ value) & 255] ^ check >> 8;
            }

            BinaryPrimitives.WriteUInt32BigEndian(number, ~check);
            file.Write(number);
        }

        /// <summary>
        /// Calculates the table the check sum of a PNG is taken with.
        /// </summary>
        /// <returns>The table.</returns>
        private static uint[] Checks()
        {
            var table = new uint[256];

            for (var i = 0u; i < 256; i++)
            {
                var value = i;

                for (var bit = 0; bit < 8; bit++)
                {
                    value = (value & 1) != 0 ? 0xEDB88320 ^ value >> 1 : value >> 1;
                }

                table[i] = value;
            }

            return table;
        }
    }
}

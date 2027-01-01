using KleeneStar.Math.WebFormula;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;

namespace KleeneStar.Math.Test.WebFormula
{
    /// <summary>
    /// Tests the picture of a formula (<see cref="FormulaPicture"/>).
    /// </summary>
    public class UnitTestFormulaPicture
    {
        /// <summary>
        /// Reads the size of a picture.
        /// </summary>
        /// <param name="png">The file.</param>
        /// <returns>Its width and height in pixels.</returns>
        internal static (int Width, int Height) Size(byte[] png)
        {
            Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10], png[..8]);
            Assert.Equal("IHDR", Encoding.ASCII.GetString(png, 12, 4));

            return (BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
        }

        /// <summary>
        /// Returns whether something is drawn on a picture: its packed points do not repeat themselves.
        /// </summary>
        /// <param name="png">The file.</param>
        /// <returns>True when it is not blank.</returns>
        private static bool IsDrawn(byte[] png)
        {
            var data = new MemoryStream();

            for (var i = 8; i < png.Length;)
            {
                var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(i));

                if (Encoding.ASCII.GetString(png, i + 4, 4) == "IDAT")
                {
                    data.Write(png, i + 8, length);
                }

                i += length + 12;
            }

            data.Position = 0;

            using var points = new ZLibStream(data, CompressionMode.Decompress);
            var plain = new MemoryStream();

            points.CopyTo(plain);

            return plain.ToArray().Distinct().Count() > 4;
        }

        /// <summary>
        /// Tests that a formula becomes a picture that is sharp on paper, in its own size.
        /// </summary>
        [Fact]
        public void Draws()
        {
            var small = FormulaPicture.Draw("x", null, FormulaAlign.Center, 482);
            var large = FormulaPicture.Draw(@"x=\frac{-b\pm\sqrt{b^2-4ac}}{2a}", null, FormulaAlign.Center, 482);
            var (width, height) = Size(large.Data);

            Assert.True(IsDrawn(large.Data));
            Assert.True(large.Width > small.Width);
            Assert.True(large.Width < 482);
            Assert.InRange(width / large.Width, 2, 12);
            Assert.Equal(width / large.Width, height / large.Height, 1);
        }

        /// <summary>
        /// Tests that a wide formula is made to fit the line, and that a number takes the whole of it.
        /// </summary>
        [Fact]
        public void Fits()
        {
            Assert.InRange(FormulaPicture.Draw(string.Join("+", Enumerable.Repeat("abcdef", 60)), null, FormulaAlign.Center, 482).Width, 470, 482.1f);
            Assert.InRange(FormulaPicture.Draw("x", "(1)", FormulaAlign.Center, 482).Width, 470, 482.1f);
            Assert.InRange(FormulaPicture.Draw(@"x \tag{1}", null, FormulaAlign.Center, 482).Width, 470, 482.1f);
        }

        /// <summary>
        /// Tests that the largest formulas neither take long nor become too large for a page.
        /// </summary>
        [Fact]
        public void Limits()
        {
            var matrix = string.Join(@"\\", Enumerable.Repeat(string.Join("&", Enumerable.Repeat("a", 30)), 60));
            var clock = Stopwatch.StartNew();
            var picture = FormulaPicture.Draw($@"\begin{{pmatrix}}{matrix}\end{{pmatrix}}", null, FormulaAlign.Center, 482);
            var (width, height) = Size(picture.Data);

            Assert.True(picture.Height <= 695, picture.Height.ToString());
            Assert.True((long)width * height <= 4_100_000);
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(10), clock.Elapsed.ToString());
        }

        /// <summary>
        /// Tests that there is no picture of nothing.
        /// </summary>
        [Fact]
        public void Empty()
        {
            Assert.Null(FormulaPicture.Draw("{}", null, FormulaAlign.Center, 482));
        }
    }
}

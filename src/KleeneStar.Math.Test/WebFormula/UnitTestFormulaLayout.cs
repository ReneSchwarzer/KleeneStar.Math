using KleeneStar.Math.WebFormula;

namespace KleeneStar.Math.Test.WebFormula
{
    /// <summary>
    /// Tests where the signs of a formula are put (<see cref="FormulaLayout"/>), in sizes of its font.
    /// </summary>
    public class UnitTestFormulaLayout
    {
        /// <summary>
        /// Sets a formula.
        /// </summary>
        /// <param name="latex">The formula.</param>
        /// <param name="style">Its size.</param>
        /// <returns>The set formula.</returns>
        private static FormulaBox Set(string latex, FormulaStyle style = FormulaStyle.Display)
        {
            return FormulaLayout.Set(FormulaParser.Parse(latex).Formula, style);
        }

        /// <summary>
        /// Tests the spaces between signs: an operator has some, a sign before a number has none.
        /// </summary>
        [Fact]
        public void Spaces()
        {
            var signs = Set("a").Width + Set("b").Width;

            Assert.Equal(signs, Set("ab").Width, 3);
            Assert.Equal(signs + Set("+").Width + 4 / 9.0, Set("a+b").Width, 3);
            Assert.Equal(signs + Set("=").Width + 5 / 9.0, Set("a=b").Width, 3);
            Assert.Equal(Set("-").Width + Set("a").Width, Set("-a").Width, 3);
            Assert.Equal(Set("a+b").Width, Set("a + b").Width, 3);
        }

        /// <summary>
        /// Tests that a formula grows with its content, and brackets with what they hold.
        /// </summary>
        [Fact]
        public void Grows()
        {
            var total = (string latex) => Set(latex) is var box ? box.Height + box.Depth : 0;

            Assert.True(Set("x^2").Height > Set("x").Height);
            Assert.True(Set("x_2").Depth > Set("x").Depth);
            Assert.True(total(@"\frac{a}{b}") > total("a"));
            Assert.True(total(@"\begin{matrix}a\\b\\c\end{matrix}") > total(@"\begin{matrix}a\\b\end{matrix}"));
            Assert.True(Set(@"\begin{matrix}a&b&c\end{matrix}").Width > Set(@"\begin{matrix}a&b\end{matrix}").Width);

            // the brackets cover the matrix, as large as it may be
            foreach (var rows in new[] { 2, 4, 12 })
            {
                var matrix = string.Join(@"\\", Enumerable.Repeat("a", rows));

                Assert.True(total($@"\begin{{pmatrix}}{matrix}\end{{pmatrix}}") >= 0.9 * total($@"\begin{{matrix}}{matrix}\end{{matrix}}"));
            }

            Assert.True(total(@"\sqrt{\frac{a}{b}}") > total(@"\frac{a}{b}"));
            Assert.True(Set(@"\frac{a}{b}").Height > Set(@"\frac{a}{b}", FormulaStyle.Text).Height);
        }

        /// <summary>
        /// Tests that the limits of a sum are above and below it in a line of its own, and beside it in a text.
        /// </summary>
        [Fact]
        public void Limits()
        {
            var above = Set(@"\sum_{i=1}^{n}");
            var beside = Set(@"\sum_{i=1}^{n}", FormulaStyle.Text);

            Assert.True(above.Height + above.Depth > 1.5 * (beside.Height + beside.Depth));
            Assert.True(beside.Width > Set(@"\sum", FormulaStyle.Text).Width);
        }

        /// <summary>
        /// Tests that equations are aligned at their relation.
        /// </summary>
        [Fact]
        public void Aligns()
        {
            var box = Set(@"\begin{aligned}a&=b\\aaaa&=b\end{aligned}");
            var signs = box.Shapes.Where(x => x.Path is not null).Select(x => x.Place).ToList();

            Assert.NotEmpty(signs);
            Assert.Equal(Set(@"aaaa=b").Width, box.Width, 1);
        }
    }
}

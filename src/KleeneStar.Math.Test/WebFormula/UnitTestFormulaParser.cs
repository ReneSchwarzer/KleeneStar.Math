using KleeneStar.Math.Test.WebInclude;
using KleeneStar.Math.WebFormula;
using System.Text.RegularExpressions;

namespace KleeneStar.Math.Test.WebFormula
{
    /// <summary>
    /// Tests the reading of LaTeX (<see cref="FormulaParser"/>).
    /// </summary>
    public class UnitTestFormulaParser
    {
        /// <summary>
        /// Returns what the palette of the editor inserts and shows, read from its script.
        /// </summary>
        /// <returns>The formulas, with something in the places to fill in.</returns>
        internal static IReadOnlyList<string> Palette()
        {
            var script = UnitTestMathInclude.Read(typeof(KleeneStarPlugin).Assembly, "js/kleenestar.math.palette.js");
            var text = "\"((?:[^\"\\\\]|\\\\.)*)\"";
            var entries = Regex.Matches(script, $"\\[(?:{text}|null), {text}(?:, {text})?\\]");

            return
            [
                .. entries.SelectMany(x => new[] { x.Groups[2], x.Groups[3] })
                    .Where(x => x.Success && !x.Value.StartsWith("bracket."))
                    .Select(x => Regex.Replace(Regex.Unescape(x.Value), "#[@?]", "x"))
                    .Select(x => x.StartsWith('^') ? "{}" + x : x)
                    .Distinct()
            ];
        }

        /// <summary>
        /// Tests that the PDF draws everything the palette offers, in a line of its own and within a text.
        /// </summary>
        [Fact]
        public void KnowsThePalette()
        {
            var formulas = Palette();

            Assert.True(formulas.Count > 250, formulas.Count.ToString());
            Assert.All(formulas, x =>
            {
                var box = FormulaLayout.Set(FormulaParser.Parse(x).Formula, FormulaStyle.Display);

                Assert.True(box.Width > 0, x);
                Assert.True(box.Shapes.Count > 0, x);
                Assert.NotEmpty(FormulaText.Write(FormulaParser.Parse(x).Formula));
            });
        }

        /// <summary>
        /// Tests that a formula nobody can read is refused, not drawn in parts.
        /// </summary>
        /// <param name="latex">The formula.</param>
        [Theory]
        [InlineData(@"\unknown")]
        [InlineData(@"\frac{a}")]
        [InlineData(@"\frac{a}{b")]
        [InlineData(@"a}")]
        [InlineData(@"\left( a")]
        [InlineData(@"a \right)")]
        [InlineData(@"\begin{pmatrix} a")]
        [InlineData(@"\begin{pmatrix} a \end{bmatrix}")]
        [InlineData(@"\begin{unknown} a \end{unknown}")]
        [InlineData(@"x^a^b")]
        [InlineData(@"a & b")]
        [InlineData(@"\text{$a}")]
        [InlineData(@"\")]
        public void Refuses(string latex)
        {
            Assert.Throws<FormulaException>(() => FormulaParser.Parse(latex));
        }

        /// <summary>
        /// Tests that a formula cannot occupy the server: neither by its depth nor by its length.
        /// </summary>
        [Fact]
        public void Limits()
        {
            Assert.Throws<FormulaException>(() => FormulaParser.Parse(string.Concat(Enumerable.Repeat(@"\sqrt{", 5000)) + "x" + new string('}', 5000)));
            Assert.Throws<FormulaException>(() => FormulaParser.Parse(new string('{', 100000)));
            Assert.Throws<FormulaException>(() => FormulaParser.Parse(new string('x', 100000)));
            Assert.Throws<FormulaException>(() => FormulaParser.Parse(string.Concat(Enumerable.Repeat(@"\left(", 5000))));
        }

        /// <summary>
        /// Tests that the number of a formula is read.
        /// </summary>
        [Fact]
        public void Label()
        {
            Assert.NotNull(FormulaParser.Parse(@"a \tag{1}").Label);
            Assert.Null(FormulaParser.Parse("a").Label);
        }
    }
}

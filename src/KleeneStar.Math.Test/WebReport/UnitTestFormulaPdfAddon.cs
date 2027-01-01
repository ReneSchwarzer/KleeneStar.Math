using KleeneStar.Math.Test.WebFormula;
using KleeneStar.Math.WebReport;
using WebExpress.WebUI.WebPdf;
using WebExpress.WebUI.WebPdf.Element;

namespace KleeneStar.Math.Test.WebReport
{
    /// <summary>
    /// Tests a formula on paper (<see cref="FormulaPdfAddon"/>, <see cref="InlineFormulaPdfAddon"/>).
    /// </summary>
    public class UnitTestFormulaPdfAddon
    {
        /// <summary>
        /// Converts the add-on with a line of its own as the export does.
        /// </summary>
        /// <param name="latex">The formula.</param>
        /// <param name="align">The alignment.</param>
        /// <param name="tag">The number.</param>
        /// <param name="size">The size in percent.</param>
        /// <returns>The blocks.</returns>
        private static PdfBlockElement[] Block(string latex, string align = "center", string tag = "", string size = "100")
        {
            return [.. new FormulaPdfAddon().ConvertBlock(new PdfBlockElementPlugin("ks-math", new Dictionary<string, string> { ["latex"] = latex, ["align"] = align, ["tag"] = tag, ["size"] = size }))];
        }

        /// <summary>
        /// Converts the add-on within a text as the export does.
        /// </summary>
        /// <param name="latex">The formula.</param>
        /// <returns>The pieces of the line.</returns>
        private static PdfInlineElementText[] Inline(string latex)
        {
            return [.. new InlineFormulaPdfAddon().ConvertInline(new PdfInlineElementPlugin("ks-math-inline", new Dictionary<string, string> { ["latex"] = latex })).Cast<PdfInlineElementText>()];
        }

        /// <summary>
        /// Tests that a formula is printed as a picture, where the text has it, with its LaTeX as the text
        /// for who cannot see it.
        /// </summary>
        [Fact]
        public void Picture()
        {
            var picture = Assert.IsType<PdfBlockElementImage>(Assert.Single(Block(@" \frac{a}{b} ", "right")));

            Assert.Equal(@"\frac{a}{b}", picture.AltText);
            Assert.Equal(PdfTextAlign.Right, picture.Align);
            Assert.True(UnitTestFormulaPicture.Size(picture.Data).Width > 0);
            Assert.Equal(PdfTextAlign.Left, Assert.IsType<PdfBlockElementImage>(Assert.Single(Block("x", "left"))).Align);
            Assert.Equal(PdfTextAlign.Center, Assert.IsType<PdfBlockElementImage>(Assert.Single(Block("x", "nowhere"))).Align);

            // the number stands at the end of the line
            Assert.True(Assert.IsType<PdfBlockElementImage>(Assert.Single(Block("x", tag: "1"))).Width > 10 * Assert.IsType<PdfBlockElementImage>(Assert.Single(Block("x"))).Width);
        }

        /// <summary>
        /// Tests that a formula has the size the author chose, within the line, and the usual one for anything
        /// the settings do not offer.
        /// </summary>
        [Fact]
        public void Size()
        {
            static float Width(string size, string latex = @"\frac{a+b}{c}")
            {
                return Assert.IsType<PdfBlockElementImage>(Assert.Single(Block(latex, size: size))).Width.Value;
            }

            var usual = Width("100");

            Assert.InRange(Width("200") / usual, 1.8f, 2f);
            Assert.InRange(Width("50") / usual, 0.5f, 0.6f);
            Assert.All(new[] { "", "0", "49", "301", "-200", "1e2", "99999999999", "large" }, x => Assert.Equal(usual, Width(x)));
            Assert.InRange(Width("300", string.Join("+", Enumerable.Repeat("abcdef", 30))), 470, 482.1f);
        }

        /// <summary>
        /// Tests that a formula that cannot be drawn is printed as it was written, and an empty one not at all.
        /// </summary>
        [Fact]
        public void Source()
        {
            Assert.IsType<PdfBlockElementCode>(Assert.Single(Block(@"\unknown{x}")));
            Assert.Equal(@"\unknown{x}", Assert.Single(Inline(@"\unknown{x}")).Text);
            Assert.Empty(Block("  "));
            Assert.Empty(Inline(""));
            Assert.Empty(new FormulaPdfAddon().ConvertBlock(new PdfBlockElementPlugin("ks-math", new Dictionary<string, string>())));
        }

        /// <summary>
        /// Tests that a formula within a text is text: variables italic, powers raised.
        /// </summary>
        [Fact]
        public void Text()
        {
            var parts = Inline("E=mc^2");

            Assert.Equal("E = mc2", string.Concat(parts.Select(x => x.Text)));
            Assert.True(parts[0].Style.Italic);
            Assert.True(parts[^1].Style.Superscript);
            Assert.False(parts[^1].Style.Italic);
            Assert.Equal("phi", string.Concat(Inline(@"\varphi").Select(x => x.Text)));
            Assert.Contains("/", string.Concat(Inline(@"\frac{a}{b}").Select(x => x.Text)));
        }

        /// <summary>
        /// Tests that a whole document with formulas becomes a PDF.
        /// </summary>
        [Fact]
        public void EveryFormula()
        {
            Assert.All(UnitTestFormulaParser.Palette(), x =>
            {
                Assert.IsType<PdfBlockElementImage>(Assert.Single(Block(x)));
                Assert.NotEmpty(Inline(x));
            });
        }
    }
}

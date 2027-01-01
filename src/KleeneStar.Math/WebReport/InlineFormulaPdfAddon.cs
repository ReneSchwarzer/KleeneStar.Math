using KleeneStar.Math.WebFormula;
using System.Collections.Generic;
using System.Linq;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebUI.WebPdf;
using WebExpress.WebUI.WebPdf.Element;

namespace KleeneStar.Math.WebReport
{
    /// <summary>
    /// The editor add-on <c>ks-math-inline</c> on paper: the formula as text within its line, since a PDF of
    /// the framework holds no picture there.
    /// </summary>
    [Name("ks-math-inline")]
    public sealed class InlineFormulaPdfAddon : IPdfPlugin
    {
        /// <summary>
        /// Returns the formula.
        /// </summary>
        /// <param name="element">The add-on.</param>
        /// <returns>The pieces of the line; none for an empty formula.</returns>
        public IEnumerable<PdfInlineElement> ConvertInline(PdfInlineElementPlugin element)
        {
            if (FormulaPdfAddon.Value(element.Parameters, "latex") is not { } latex)
            {
                return [];
            }

            try
            {
                return
                [
                    .. FormulaText.Write(FormulaParser.Parse(latex).Formula).Select(x => new PdfInlineElementText(x.Text, element.Style with
                    {
                        Italic = element.Style.Italic || x.IsItalic,
                        Bold = element.Style.Bold || x.IsBold,
                        Strikethrough = element.Style.Strikethrough || x.IsStruck,
                        Superscript = x.Level > 0 || element.Style.Superscript && x.Level == 0,
                        Subscript = x.Level < 0 || element.Style.Subscript && x.Level == 0
                    }))
                ];
            }
            catch (FormulaException)
            {
                return [new PdfInlineElementText(latex, element.Style with { FontFamily = PdfFontFamily.Courier })];
            }
        }
    }
}

using KleeneStar.Math.WebFormula;
using System.Collections.Generic;
using System.Globalization;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebUI.WebPdf;
using WebExpress.WebUI.WebPdf.Element;

namespace KleeneStar.Math.WebReport
{
    /// <summary>
    /// The editor add-on <c>ks-math</c> on paper: the formula as a picture, at the side the author chose and
    /// with its number at the right edge. A formula that cannot be drawn is printed as it was written.
    /// </summary>
    [Name("ks-math")]
    public sealed class FormulaPdfAddon : IPdfPlugin
    {
        /// <summary>
        /// The width of an A4 page between its margins, in points. A formula is never set wider.
        /// </summary>
        private const float LineWidth = 482f;

        /// <summary>
        /// The sizes of a formula in percent of the text, as the slider of its settings offers them
        /// (editor/addons/math.js).
        /// </summary>
        private const int SmallestSize = 50;
        private const int LargestSize = 300;
        private const int UsualSize = 100;

        /// <summary>
        /// Returns the formula.
        /// </summary>
        /// <param name="element">The add-on.</param>
        /// <returns>The blocks of the PDF; none for an empty formula.</returns>
        public IEnumerable<PdfBlockElement> ConvertBlock(PdfBlockElementPlugin element)
        {
            if (Value(element.Parameters, "latex") is not { } latex)
            {
                return [];
            }

            var align = Value(element.Parameters, "align") switch { "left" => FormulaAlign.Left, "right" => FormulaAlign.Right, _ => FormulaAlign.Center };

            try
            {
                var label = Value(element.Parameters, "tag");

                return FormulaPicture.Draw(latex, label is null ? null : $"({label})", align, LineWidth, Size(element.Parameters) / 100d) is not { } picture ? [] :
                [
                    new PdfBlockElementImage
                    {
                        Data = picture.Data,
                        AltText = latex,
                        Width = picture.Width,
                        Align = align switch { FormulaAlign.Left => PdfTextAlign.Left, FormulaAlign.Right => PdfTextAlign.Right, _ => PdfTextAlign.Center }
                    }
                ];
            }
            catch (FormulaException)
            {
                return [new PdfBlockElementCode(latex, "latex")];
            }
        }

        /// <summary>
        /// Reads the size of the formula.
        /// </summary>
        /// <param name="parameters">The settings.</param>
        /// <returns>The size in percent; the usual one for anything the settings do not offer.</returns>
        private static int Size(IReadOnlyDictionary<string, string> parameters)
        {
            return int.TryParse(Value(parameters, "size"), NumberStyles.None, CultureInfo.InvariantCulture, out var size) && size is >= SmallestSize and <= LargestSize ? size : UsualSize;
        }

        /// <summary>
        /// Reads a setting of the add-on.
        /// </summary>
        /// <param name="parameters">The settings.</param>
        /// <param name="name">The name of the setting.</param>
        /// <returns>The setting; null when it is blank.</returns>
        internal static string Value(IReadOnlyDictionary<string, string> parameters, string name)
        {
            return parameters.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
        }
    }
}

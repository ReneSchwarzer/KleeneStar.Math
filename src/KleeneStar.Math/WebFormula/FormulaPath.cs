using System.Collections.Generic;
using Maths = System.Math;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// A piece of an outline: a quadratic curve from one point to another. A straight line is a curve whose
    /// control point lies between its ends.
    /// </summary>
    /// <param name="X0">The start, to the right.</param>
    /// <param name="Y0">The start, upwards.</param>
    /// <param name="Cx">The control point, to the right.</param>
    /// <param name="Cy">The control point, upwards.</param>
    /// <param name="X1">The end, to the right.</param>
    /// <param name="Y1">The end, upwards.</param>
    internal readonly record struct FormulaCurve(double X0, double Y0, double Cx, double Cy, double X1, double Y1);

    /// <summary>
    /// A closed shape that is filled: the outline of a glyph, a rule or a stroke. Its unit is the size of the
    /// font, its origin the left end of the baseline, and it grows upwards.
    /// </summary>
    internal sealed class FormulaPath
    {
        private readonly List<FormulaCurve> _curves = [];

        /// <summary>
        /// Returns the pieces of the outline.
        /// </summary>
        public IReadOnlyList<FormulaCurve> Curves => _curves;

        /// <summary>
        /// Adds a piece.
        /// </summary>
        /// <param name="curve">The piece.</param>
        public void Add(FormulaCurve curve)
        {
            _curves.Add(curve);
        }

        /// <summary>
        /// Builds a shape from its corners.
        /// </summary>
        /// <param name="corners">The corners, in order around the shape.</param>
        /// <returns>The shape.</returns>
        public static FormulaPath Polygon(params (double X, double Y)[] corners)
        {
            var path = new FormulaPath();

            for (var i = 0; i < corners.Length; i++)
            {
                var (x0, y0) = corners[i];
                var (x1, y1) = corners[(i + 1) % corners.Length];

                path.Add(new FormulaCurve(x0, y0, (x0 + x1) / 2, (y0 + y1) / 2, x1, y1));
            }

            return path;
        }

        /// <summary>
        /// Builds a rectangle.
        /// </summary>
        /// <param name="left">The left edge.</param>
        /// <param name="bottom">The lower edge.</param>
        /// <param name="width">The width.</param>
        /// <param name="height">The height.</param>
        /// <returns>The rectangle.</returns>
        public static FormulaPath Rectangle(double left, double bottom, double width, double height)
        {
            return Polygon((left, bottom), (left + width, bottom), (left + width, bottom + height), (left, bottom + height));
        }

        /// <summary>
        /// Builds a straight stroke.
        /// </summary>
        /// <param name="x0">The start, to the right.</param>
        /// <param name="y0">The start, upwards.</param>
        /// <param name="x1">The end, to the right.</param>
        /// <param name="y1">The end, upwards.</param>
        /// <param name="thickness">How thick the stroke is.</param>
        /// <returns>The stroke.</returns>
        public static FormulaPath Stroke(double x0, double y0, double x1, double y1, double thickness)
        {
            var length = Maths.Max(Maths.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)), 1e-9);
            var x = (y1 - y0) / length * thickness / 2;
            var y = (x0 - x1) / length * thickness / 2;

            return Polygon((x0 - x, y0 - y), (x1 - x, y1 - y), (x1 + x, y1 + y), (x0 + x, y0 + y));
        }
    }

    /// <summary>
    /// Where and how large a shape is drawn.
    /// </summary>
    /// <param name="Xx">How much of the way to the right goes to the right.</param>
    /// <param name="Xy">How much of the way to the right goes upwards.</param>
    /// <param name="Yx">How much of the way upwards goes to the right.</param>
    /// <param name="Yy">How much of the way upwards goes upwards.</param>
    /// <param name="X">The way to the right.</param>
    /// <param name="Y">The way upwards.</param>
    internal readonly record struct FormulaPlace(double Xx, double Xy, double Yx, double Yy, double X, double Y)
    {
        /// <summary>
        /// Returns the place of something that is only moved.
        /// </summary>
        /// <param name="x">The way to the right.</param>
        /// <param name="y">The way upwards.</param>
        /// <returns>The place.</returns>
        public static FormulaPlace At(double x, double y)
        {
            return new FormulaPlace(1, 0, 0, 1, x, y);
        }

        /// <summary>
        /// Returns the place of something that is stretched and moved.
        /// </summary>
        /// <param name="width">How much wider it gets.</param>
        /// <param name="height">How much higher it gets.</param>
        /// <param name="x">The way to the right.</param>
        /// <param name="y">The way upwards.</param>
        /// <returns>The place.</returns>
        public static FormulaPlace Stretched(double width, double height, double x = 0, double y = 0)
        {
            return new FormulaPlace(width, 0, 0, height, x, y);
        }

        /// <summary>
        /// Returns where something lies whose place is given within this one.
        /// </summary>
        /// <param name="inner">The place within this one.</param>
        /// <returns>The place.</returns>
        public FormulaPlace Of(FormulaPlace inner)
        {
            var (x, y) = Of(inner.X, inner.Y);

            return new FormulaPlace
            (
                Xx * inner.Xx + Yx * inner.Xy, Xy * inner.Xx + Yy * inner.Xy,
                Xx * inner.Yx + Yx * inner.Yy, Xy * inner.Yx + Yy * inner.Yy,
                x, y
            );
        }

        /// <summary>
        /// Returns where a point lies.
        /// </summary>
        /// <param name="x">The point, to the right.</param>
        /// <param name="y">The point, upwards.</param>
        /// <returns>The point outside of this place.</returns>
        public (double X, double Y) Of(double x, double y)
        {
            return (Xx * x + Yx * y + X, Xy * x + Yy * y + Y);
        }
    }
}

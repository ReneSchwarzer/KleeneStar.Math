using System.Collections.Generic;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// A shape at its place.
    /// </summary>
    /// <param name="Path">The shape.</param>
    /// <param name="Place">Where and how large it is drawn.</param>
    /// <param name="Color">The color as red, green and blue; null for the one of the formula.</param>
    internal readonly record struct FormulaShape(FormulaPath Path, FormulaPlace Place, int? Color);

    /// <summary>
    /// A part of a formula that has its size: the room it takes and the shapes in it. Its unit is the size of
    /// the font, its origin the left end of the baseline.
    /// </summary>
    internal sealed class FormulaBox
    {
        private readonly List<FormulaShape> _shapes = [];

        /// <summary>
        /// Gets or sets the width.
        /// </summary>
        public double Width { get; set; }

        /// <summary>
        /// Gets or sets the height above the baseline.
        /// </summary>
        public double Height { get; set; }

        /// <summary>
        /// Gets or sets the depth below the baseline.
        /// </summary>
        public double Depth { get; set; }

        /// <summary>
        /// Gets or sets how much of the width is the leaning of a slanted sign, which an index moves under.
        /// </summary>
        public double Italic { get; set; }

        /// <summary>
        /// Gets or sets how far to the right of the middle an accent stands.
        /// </summary>
        public double Skew { get; set; }

        /// <summary>
        /// Gets or sets whether it is a single sign, whose exponents all stand at the same height.
        /// </summary>
        public bool IsSign { get; set; }

        /// <summary>
        /// Returns the shapes.
        /// </summary>
        public IReadOnlyList<FormulaShape> Shapes => _shapes;

        /// <summary>
        /// Adds a shape.
        /// </summary>
        /// <param name="path">The shape.</param>
        /// <param name="place">Where and how large it is drawn.</param>
        /// <param name="color">The color; null for the one of the formula.</param>
        public void Add(FormulaPath path, FormulaPlace place, int? color = null)
        {
            _shapes.Add(new FormulaShape(path, place, color));
        }

        /// <summary>
        /// Adds the shapes of another box. The size stays as it is.
        /// </summary>
        /// <param name="box">The box.</param>
        /// <param name="x">Its left edge.</param>
        /// <param name="y">Its baseline.</param>
        /// <param name="color">The color of the shapes that have none; null to leave them as they are.</param>
        public void Add(FormulaBox box, double x, double y, int? color = null)
        {
            foreach (var shape in box._shapes)
            {
                _shapes.Add(new FormulaShape(shape.Path, FormulaPlace.At(x, y).Of(shape.Place), shape.Color ?? color));
            }
        }

        /// <summary>
        /// Adds another box behind the last one.
        /// </summary>
        /// <param name="box">The box.</param>
        /// <param name="y">Its baseline.</param>
        public void Append(FormulaBox box, double y = 0)
        {
            Add(box, Width, y);

            Width += box.Width;
            Height = double.Max(Height, box.Height + y);
            Depth = double.Max(Depth, box.Depth - y);
        }

        /// <summary>
        /// Adds another box above or below and makes room for it.
        /// </summary>
        /// <param name="box">The box.</param>
        /// <param name="x">Its left edge.</param>
        /// <param name="y">Its baseline.</param>
        public void Place(FormulaBox box, double x, double y)
        {
            Add(box, x, y);

            Width = double.Max(Width, x + box.Width);
            Height = double.Max(Height, box.Height + y);
            Depth = double.Max(Depth, box.Depth - y);
        }
    }
}

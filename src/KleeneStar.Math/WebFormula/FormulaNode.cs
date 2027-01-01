using System.Collections.Generic;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// What a part of a formula is to its neighbours, which decides on the space between them.
    /// </summary>
    internal enum FormulaKind
    {
        /// <summary>A letter, a digit or anything else that stands for itself.</summary>
        Ordinary,

        /// <summary>A large operator or the name of a function.</summary>
        Operator,

        /// <summary>A sign between two parts, such as a plus.</summary>
        Binary,

        /// <summary>A sign that compares, and an arrow.</summary>
        Relation,

        /// <summary>An opening bracket.</summary>
        Opening,

        /// <summary>A closing bracket.</summary>
        Closing,

        /// <summary>A comma or semicolon.</summary>
        Punctuation,

        /// <summary>A fraction, or something within brackets that grow with it.</summary>
        Inner
    }

    /// <summary>
    /// The typeface letters are set in.
    /// </summary>
    internal enum FormulaFace
    {
        /// <summary>Slanted letters and upright digits.</summary>
        Normal,

        /// <summary>Upright.</summary>
        Roman,

        /// <summary>Upright and bold.</summary>
        Bold,

        /// <summary>The italic of a text.</summary>
        Italic,

        /// <summary>Slanted letters in bold.</summary>
        BoldSymbol,

        /// <summary>The double-struck capitals of the sets of numbers.</summary>
        Blackboard,

        /// <summary>Calligraphic capitals.</summary>
        Calligraphic,

        /// <summary>Fraktur.</summary>
        Fraktur,

        /// <summary>Script capitals.</summary>
        Script,

        /// <summary>Without serifs.</summary>
        SansSerif,

        /// <summary>Letters of one width.</summary>
        Typewriter
    }

    /// <summary>
    /// How large and how spacious a part of a formula is set.
    /// </summary>
    internal enum FormulaStyle
    {
        /// <summary>A formula in a line of its own.</summary>
        Display,

        /// <summary>A formula within a line of text.</summary>
        Text,

        /// <summary>An index.</summary>
        Script,

        /// <summary>An index of an index.</summary>
        Tiny
    }

    /// <summary>
    /// A part of a formula.
    /// </summary>
    internal abstract record FormulaNode;

    /// <summary>A letter or sign.</summary>
    /// <param name="Code">The code point within the font.</param>
    /// <param name="Kind">What it is to its neighbours.</param>
    /// <param name="Face">The typeface.</param>
    /// <param name="Name">The command that stands for it, without the backslash; null for none.</param>
    /// <param name="Font">The font the sign is from, whatever the typeface; null for the one of the typeface.</param>
    internal sealed record FormulaSign(int Code, FormulaKind Kind, FormulaFace Face = FormulaFace.Normal, string Name = null, string Font = null) : FormulaNode;

    /// <summary>Parts one after the other.</summary>
    /// <param name="Parts">The parts.</param>
    internal sealed record FormulaGroup(IReadOnlyList<FormulaNode> Parts) : FormulaNode;

    /// <summary>The same as the part, but of another kind.</summary>
    /// <param name="Kind">The kind.</param>
    /// <param name="Body">The part.</param>
    internal sealed record FormulaOfKind(FormulaKind Kind, FormulaNode Body) : FormulaNode;

    /// <summary>A large operator.</summary>
    /// <param name="Code">The code point.</param>
    /// <param name="Name">The command.</param>
    internal sealed record FormulaLargeOperator(int Code, string Name) : FormulaNode;

    /// <summary>The name of a function, or another part used as an operator.</summary>
    /// <param name="Body">What is shown.</param>
    /// <param name="Limits">Whether what belongs to it stands below it in a line of its own.</param>
    internal sealed record FormulaFunction(FormulaNode Body, bool Limits) : FormulaNode;

    /// <summary>A part with an exponent, an index or both.</summary>
    /// <param name="Body">The part; null when nothing stands before.</param>
    /// <param name="Above">The exponent; null for none.</param>
    /// <param name="Below">The index; null for none.</param>
    /// <param name="Limits">Whether they stand above and below: always, never, or null as the part is used to.</param>
    internal sealed record FormulaScripts(FormulaNode Body, FormulaNode Above, FormulaNode Below, bool? Limits) : FormulaNode;

    /// <summary>A fraction, or two parts above each other.</summary>
    /// <param name="Above">The numerator.</param>
    /// <param name="Below">The denominator.</param>
    /// <param name="Line">Whether there is a line between them.</param>
    /// <param name="Style">The style it is set in; null for the one around it.</param>
    /// <param name="Opening">The bracket before it; null for none.</param>
    /// <param name="Closing">The bracket behind it; null for none.</param>
    internal sealed record FormulaFraction(FormulaNode Above, FormulaNode Below, bool Line, FormulaStyle? Style, string Opening, string Closing) : FormulaNode;

    /// <summary>A root.</summary>
    /// <param name="Body">What the root is taken of.</param>
    /// <param name="Degree">Which root it is; null for the square root.</param>
    internal sealed record FormulaRoot(FormulaNode Body, FormulaNode Degree) : FormulaNode;

    /// <summary>Parts within brackets that grow with them.</summary>
    /// <param name="Opening">The bracket before them; blank for none.</param>
    /// <param name="Parts">The parts, one more than there are brackets between them.</param>
    /// <param name="Between">The brackets between the parts.</param>
    /// <param name="Closing">The bracket behind them; blank for none.</param>
    internal sealed record FormulaFence(string Opening, IReadOnlyList<FormulaNode> Parts, IReadOnlyList<string> Between, string Closing) : FormulaNode;

    /// <summary>A bracket of a chosen size.</summary>
    /// <param name="Bracket">The bracket.</param>
    /// <param name="Size">The size, 1 to 4.</param>
    /// <param name="Kind">What it is to its neighbours.</param>
    internal sealed record FormulaBracket(string Bracket, int Size, FormulaKind Kind) : FormulaNode;

    /// <summary>A part with an accent.</summary>
    /// <param name="Body">The part.</param>
    /// <param name="Code">The code point of the accent.</param>
    /// <param name="Wide">Whether the accent is as wide as the part.</param>
    /// <param name="Name">The command, without the backslash.</param>
    internal sealed record FormulaAccent(FormulaNode Body, int Code, bool Wide, string Name) : FormulaNode;

    /// <summary>What stands over or under a part, as wide as it.</summary>
    internal enum FormulaCover
    {
        /// <summary>A line.</summary>
        Line,

        /// <summary>A curly bracket.</summary>
        Brace,

        /// <summary>An arrow to the right.</summary>
        RightArrow,

        /// <summary>An arrow to the left.</summary>
        LeftArrow,

        /// <summary>An arrow to both sides.</summary>
        BothArrow
    }

    /// <summary>A part with something over or under it that is as wide as the part.</summary>
    /// <param name="Body">The part.</param>
    /// <param name="Cover">What stands there.</param>
    /// <param name="Above">Whether it stands over the part.</param>
    internal sealed record FormulaCovered(FormulaNode Body, FormulaCover Cover, bool Above) : FormulaNode;

    /// <summary>A part with smaller ones above and below it.</summary>
    /// <param name="Body">The part.</param>
    /// <param name="Above">What stands above; null for nothing.</param>
    /// <param name="Below">What stands below; null for nothing.</param>
    internal sealed record FormulaStack(FormulaNode Body, FormulaNode Above, FormulaNode Below) : FormulaNode;

    /// <summary>An arrow as long as what stands above and below it.</summary>
    /// <param name="Code">The code point of the arrow.</param>
    /// <param name="Above">What stands above.</param>
    /// <param name="Below">What stands below; null for nothing.</param>
    internal sealed record FormulaLongArrow(int Code, FormulaNode Above, FormulaNode Below) : FormulaNode;

    /// <summary>A space.</summary>
    /// <param name="Width">The width, in parts of the size of the font.</param>
    internal sealed record FormulaSpace(double Width) : FormulaNode;

    /// <summary>A black rectangle that stands on the baseline.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    internal sealed record FormulaRule(double Width, double Height) : FormulaNode;

    /// <summary>Another style for everything behind it in the group.</summary>
    /// <param name="Style">The style.</param>
    internal sealed record FormulaStyled(FormulaStyle Style) : FormulaNode;

    /// <summary>A part in a color.</summary>
    /// <param name="Body">The part.</param>
    /// <param name="Color">The color as red, green and blue.</param>
    /// <param name="Behind">Whether the color is behind the part.</param>
    internal sealed record FormulaColored(FormulaNode Body, int Color, bool Behind) : FormulaNode;

    /// <summary>A line across a part.</summary>
    internal enum FormulaStrike
    {
        /// <summary>Rising.</summary>
        Up,

        /// <summary>Falling.</summary>
        Down,

        /// <summary>Both.</summary>
        Cross,

        /// <summary>Level.</summary>
        Level,

        /// <summary>The slash that negates a relation.</summary>
        Not
    }

    /// <summary>A part that is struck out.</summary>
    /// <param name="Body">The part.</param>
    /// <param name="Strike">The line.</param>
    internal sealed record FormulaStruck(FormulaNode Body, FormulaStrike Strike) : FormulaNode;

    /// <summary>A part with a frame.</summary>
    /// <param name="Body">The part.</param>
    internal sealed record FormulaFramed(FormulaNode Body) : FormulaNode;

    /// <summary>The room a part takes, or a part that takes none.</summary>
    /// <param name="Body">The part.</param>
    /// <param name="Shown">Whether the part is shown.</param>
    /// <param name="Wide">Whether it is as wide as the part.</param>
    /// <param name="High">Whether it is as high as the part.</param>
    internal sealed record FormulaPhantom(FormulaNode Body, bool Shown, bool Wide, bool High) : FormulaNode;

    /// <summary>A matrix, a case distinction or lines aligned with each other.</summary>
    /// <param name="Rows">The cells by row.</param>
    /// <param name="Columns">A letter for each column: l, c or r. A column beyond them is centered.</param>
    /// <param name="Lines">The columns a line stands before.</param>
    /// <param name="Rules">The rows a line stands above.</param>
    /// <param name="Gaps">The additional space below each row.</param>
    /// <param name="Opening">The bracket before it; blank for none.</param>
    /// <param name="Closing">The bracket behind it; blank for none.</param>
    /// <param name="Layout">How tight it is set.</param>
    internal sealed record FormulaArray
    (
        IReadOnlyList<IReadOnlyList<FormulaNode>> Rows,
        string Columns,
        IReadOnlySet<int> Lines,
        IReadOnlySet<int> Rules,
        IReadOnlyList<double> Gaps,
        string Opening,
        string Closing,
        FormulaArrayLayout Layout
    ) : FormulaNode;

    /// <summary>
    /// How tight an array is set.
    /// </summary>
    internal enum FormulaArrayLayout
    {
        /// <summary>A matrix.</summary>
        Matrix,

        /// <summary>A matrix within a line of text.</summary>
        Small,

        /// <summary>A case distinction.</summary>
        Cases,

        /// <summary>A case distinction with large fractions.</summary>
        LargeCases,

        /// <summary>Equations aligned with each other.</summary>
        Aligned,

        /// <summary>Lines below each other.</summary>
        Lines
    }
}

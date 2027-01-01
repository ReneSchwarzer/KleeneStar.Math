using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace KleeneStar.Math.WebFormula
{
    /// <summary>
    /// What the commands and characters of LaTeX stand for, as KaTeX knows them.
    /// </summary>
    internal static class FormulaSymbols
    {
        private static readonly Lazy<Dictionary<string, FormulaNode>> _signs = new(Read);

        /// <summary>
        /// The commands that stand for other ones: what KaTeX and MathLive define as a macro.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Macros = new Dictionary<string, string>
        {
            // the constants and the differential the formula editor writes
            ["differentialD"] = @"\mathrm{d}", ["capitalDifferentialD"] = @"\mathrm{D}", ["exponentialE"] = @"\mathrm{e}",
            ["imaginaryI"] = @"\mathrm{i}", ["imaginaryJ"] = @"\mathrm{j}", ["doubleprime"] = @"{\prime\prime}", ["questeq"] = @"\stackrel{?}{=}",
            ["twoheadrightarrowtail"] = @"\twoheadrightarrow", ["slash"] = "/",

            ["N"] = @"\mathbb{N}", ["Z"] = @"\mathbb{Z}", ["Q"] = @"\mathbb{Q}", ["R"] = @"\mathbb{R}", ["C"] = @"\mathbb{C}",
            ["natnums"] = @"\mathbb{N}", ["reals"] = @"\mathbb{R}", ["Reals"] = @"\mathbb{R}", ["Complex"] = @"\mathbb{C}", ["cnums"] = @"\mathbb{C}",

            ["iff"] = @"\;\Longleftrightarrow\;", ["implies"] = @"\;\Longrightarrow\;", ["impliedby"] = @"\;\Longleftarrow\;",
            ["ne"] = @"\not=", ["neq"] = @"\not=", ["notin"] = @"\not\in", ["notni"] = @"\not\ni",
            ["dotsc"] = @"\ldots", ["dotso"] = @"\ldots", ["cdots"] = @"\mathinner{\@cdots}", ["dotsb"] = @"\cdots", ["dotsm"] = @"\cdots",
            ["dotsi"] = @"\!\cdots", ["imath"] = @"\@imath", ["jmath"] = @"\@jmath", ["vdots"] = @"{\varvdots\rule{0pt}{15pt}}", ["colon"] = @"\mathpunct{:}\,", ["coloneqq"] = @"\mathrel{:=}", ["eqqcolon"] = @"\mathrel{=:}",
            ["limsup"] = @"\operatorname*{lim\,sup}", ["liminf"] = @"\operatorname*{lim\,inf}",
            ["varGamma"] = @"\mathit{\Gamma}", ["varDelta"] = @"\mathit{\Delta}", ["varTheta"] = @"\mathit{\Theta}", ["varLambda"] = @"\mathit{\Lambda}",
            ["varXi"] = @"\mathit{\Xi}", ["varPi"] = @"\mathit{\Pi}", ["varSigma"] = @"\mathit{\Sigma}", ["varUpsilon"] = @"\mathit{\Upsilon}",
            ["varPhi"] = @"\mathit{\Phi}", ["varPsi"] = @"\mathit{\Psi}", ["varOmega"] = @"\mathit{\Omega}",
            ["Alpha"] = @"\mathrm{A}", ["Beta"] = @"\mathrm{B}", ["Epsilon"] = @"\mathrm{E}", ["Zeta"] = @"\mathrm{Z}", ["Eta"] = @"\mathrm{H}", ["Iota"] = @"\mathrm{I}",
            ["Kappa"] = @"\mathrm{K}", ["Mu"] = @"\mathrm{M}", ["Nu"] = @"\mathrm{N}", ["Omicron"] = @"\mathrm{O}", ["omicron"] = "o", ["Rho"] = @"\mathrm{P}",
            ["Tau"] = @"\mathrm{T}", ["Chi"] = @"\mathrm{X}", ["thetasym"] = @"\vartheta", ["sdot"] = @"\cdot", ["bull"] = @"\bullet", ["infin"] = @"\infty",
            ["empty"] = @"\emptyset", ["exist"] = @"\exists", ["sub"] = @"\subset", ["sube"] = @"\subseteq", ["supe"] = @"\supseteq", ["isin"] = @"\in",
            ["lang"] = @"\langle", ["rang"] = @"\rangle", ["rarr"] = @"\rightarrow", ["larr"] = @"\leftarrow", ["harr"] = @"\leftrightarrow",
            ["rArr"] = @"\Rightarrow", ["lArr"] = @"\Leftarrow", ["hArr"] = @"\Leftrightarrow", ["uarr"] = @"\uparrow", ["darr"] = @"\downarrow"
        };

        /// <summary>
        /// The names of functions, and whether what belongs to them stands below them.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, bool> Functions = new Dictionary<string, bool>
        {
            ["arccos"] = false, ["arcsin"] = false, ["arctan"] = false, ["arctg"] = false, ["arcctg"] = false, ["arg"] = false, ["ch"] = false, ["cos"] = false,
            ["cosec"] = false, ["cosh"] = false, ["cot"] = false, ["cotg"] = false, ["coth"] = false, ["csc"] = false, ["ctg"] = false, ["cth"] = false,
            ["deg"] = false, ["dim"] = false, ["exp"] = false, ["hom"] = false, ["ker"] = false, ["lb"] = false, ["lg"] = false, ["ln"] = false, ["log"] = false,
            ["sec"] = false, ["sin"] = false, ["sinh"] = false, ["sh"] = false, ["tan"] = false, ["tanh"] = false, ["tg"] = false, ["th"] = false,
            ["det"] = true, ["gcd"] = true, ["inf"] = true, ["lim"] = true, ["max"] = true, ["min"] = true, ["Pr"] = true, ["sup"] = true,
            ["argmax"] = true, ["argmin"] = true, ["plim"] = true
        };

        /// <summary>
        /// Returns what a command or character stands for.
        /// </summary>
        /// <param name="name">The command with its backslash, or the character.</param>
        /// <param name="text">Whether it stands in text.</param>
        /// <returns>The sign; null when there is none.</returns>
        public static FormulaNode Find(string name, bool text)
        {
            return _signs.Value.TryGetValue((text ? "t" : "m") + name, out var sign) ? sign : null;
        }

        /// <summary>
        /// Reads the signs.
        /// </summary>
        /// <returns>The signs by mode and name.</returns>
        private static Dictionary<string, FormulaNode> Read()
        {
            var signs = new Dictionary<string, FormulaNode>();

            using var reader = new StreamReader(FormulaFont.Open("symbols.txt"));

            while (reader.ReadLine() is { } line)
            {
                var parts = line.Split(' ');
                var code = int.Parse(parts[3], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                var font = parts[1] == "ams" ? "AMS-Regular" : parts[2] == "mathord" ? "Math-Italic" : null;
                FormulaKind? kind = parts[2] switch
                {
                    "mathord" or "textord" => FormulaKind.Ordinary,
                    "op" => FormulaKind.Operator,
                    "bin" => FormulaKind.Binary,
                    "rel" => FormulaKind.Relation,
                    "open" => FormulaKind.Opening,
                    "close" => FormulaKind.Closing,
                    "punct" => FormulaKind.Punctuation,
                    "inner" => FormulaKind.Inner,
                    _ => null
                };

                if (kind is null)
                {
                    continue;
                }

                foreach (var name in parts[4..])
                {
                    // a character goes by the command it is the same as
                    var command = (name.StartsWith('\\') ? name : Array.Find(parts, x => x.StartsWith('\\')))?[1..];

                    Add(name, kind == FormulaKind.Operator
                        ? new FormulaLargeOperator(code, command)
                        : new FormulaSign(code, kind.Value, parts[0] == "text" ? FormulaFace.Roman : FormulaFace.Normal, command, font));
                }

                if (kind == FormulaKind.Operator)
                {
                    Add(char.ConvertFromUtf32(code), new FormulaLargeOperator(code, parts[4][1..]));
                }

                void Add(string name, FormulaNode sign)
                {
                    signs.TryAdd((parts[0] == "text" ? "t" : "m") + name, sign);
                }
            }

            return signs;
        }
    }
}

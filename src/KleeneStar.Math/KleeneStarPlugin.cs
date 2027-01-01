using KleeneStar.Core;
using KleeneStar.Portal;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebPlugin;

namespace KleeneStar.Math
{
    /// <summary>
    /// Plugin entry point of the formulas: the editor add-ons <c>ks-math</c>, a formula in a line of its own,
    /// and <c>ks-math-inline</c>, one within the text.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A document keeps a formula as LaTeX and nothing else. The browser shows it with KaTeX and writes it
    /// with MathLive, both of which are part of the plugin (<c>Assets/katex</c>, <c>Assets/mathlive</c>):
    /// nothing is loaded from another host, neither when the plugin is built nor when a formula is shown.
    /// <c>Assets/NOTICE.txt</c> names their licenses, <c>tools/math</c> assembles them.
    /// </para>
    /// <para>
    /// On paper there is no browser. <c>WebFormula</c> reads the LaTeX, sets it with the fonts of KaTeX and
    /// draws it for the PDF.
    /// </para>
    /// <para>
    /// The plugin names the application of the core and that of the customer portal: pages, files and
    /// fragments belong to one application, and a text is shown in both. It does not depend on the portal,
    /// so the formulas of KleeneStar stay when the portal is not active.
    /// </para>
    /// </remarks>
    [Name("kleenestar.math:plugin.name")]
    [Description("kleenestar.math:plugin.description")]
    [Icon("/assets/img/kleenestar.math.svg")]
    [Application<KleeneStarApplication>()]
    [Application<KleeneStarPortalApplication>()]
    [Dependency("webexpress.webapp")]
    [Dependency("kleenestar.core")]
    public sealed class KleeneStarPlugin : IPlugin
    {
        /// <summary>
        /// Initializes a new instance of the class. Invoked by WebExpress via reflection.
        /// </summary>
        public KleeneStarPlugin()
        {
        }

        /// <summary>
        /// Starts nothing: the add-ons live in the pages.
        /// </summary>
        public void Run()
        {
        }

        /// <summary>
        /// Releases nothing.
        /// </summary>
        public void Dispose()
        {
        }
    }
}

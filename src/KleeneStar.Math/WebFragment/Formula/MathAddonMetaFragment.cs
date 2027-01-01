using KleeneStar.Portal.WebScope;
using WebExpress.WebApp.WebScope;
using WebExpress.WebApp.WebSection;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebFragment;
using WebExpress.WebCore.WebHtml;
using WebExpress.WebUI.WebFragment;
using WebExpress.WebUI.WebPage;

namespace KleeneStar.Math.WebFragment.Formula
{
    /// <summary>
    /// Tells the scripts of the formulas (<c>Assets/js/kleenestar.math.library.js</c>) where the libraries
    /// are, in a <c>meta</c> element. The fragment itself renders nothing.
    /// </summary>
    /// <remarks>
    /// On every page, as the core names the addresses of its add-ons
    /// (<c>EditorAddonMetaFragment</c>), and on those of the portal: a document is read and edited on all
    /// of them. Either application serves the files under its own address.
    /// </remarks>
    [Section<SectionContentPrimary>]
    [Scope<IScopeGeneral>]
    [Scope<IScopeAdmin>]
    [Scope<IScopePortal>]
    [Cache]
    public sealed class MathAddonMetaFragment : FragmentControlPanel
    {
        /// <summary>
        /// The name of the meta element carrying the address of the folder of the libraries.
        /// </summary>
        public const string AssetsMetaName = "kleenestar.math.assets";

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="fragmentContext">The context of the fragment.</param>
        public MathAddonMetaFragment(IFragmentContext fragmentContext)
            : base(fragmentContext)
        {
        }

        /// <summary>
        /// Writes the meta element and renders nothing.
        /// </summary>
        /// <param name="renderContext">The render context.</param>
        /// <param name="visualTree">The visual tree.</param>
        /// <returns>Always <see langword="null"/>.</returns>
        public override IHtmlNode Render(IRenderControlContext renderContext, IVisualTreeControl visualTree)
        {
            var folder = renderContext?.PageContext?.ApplicationContext?.Route?.Concat("/kleenestar.math/assets/")?.ToUri()?.ToString();

            if (!string.IsNullOrEmpty(folder))
            {
                visualTree?.AddMeta(AssetsMetaName, folder);
            }

            return null;
        }
    }
}

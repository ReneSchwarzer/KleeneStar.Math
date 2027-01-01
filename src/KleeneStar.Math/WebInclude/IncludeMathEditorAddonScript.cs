using WebExpress.WebCore.WebAttribute;
using WebExpress.WebCore.WebInclude;

namespace KleeneStar.Math.WebInclude
{
    /// <summary>
    /// Includes the editor add-ons <c>ks-math</c> and <c>ks-math-inline</c>, the field of their settings,
    /// what the editor does with formulas, their style and the client translations they register with.
    /// </summary>
    /// <remarks>
    /// Every page, like the add-ons of the core (<c>IncludeEditorAddonsScript</c>), whose helpers the
    /// scripts use and the portal embeds: the includes of a plugin follow those of the plugins it refers
    /// to. The libraries are
    /// not among them, <c>kleenestar.math.library.js</c> loads them on the pages that need them.
    /// </remarks>
    [Asset("/assets/css/kleenestar.math.css")]
    [Asset("/assets/js/i18n/en.js")]
    [Asset("/assets/js/i18n/de.js")]
    [Asset("/assets/js/kleenestar.math.library.js")]
    [Asset("/assets/js/kleenestar.math.palette.js")]
    [Asset("/assets/js/kleenestar.math.field.js")]
    [Asset("/assets/js/editor/addons/math.js")]
    [Asset("/assets/js/editor/plugins/math.js")]
    public sealed class IncludeMathEditorAddonScript : IInclude
    {
    }
}

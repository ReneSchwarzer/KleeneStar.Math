using KleeneStar.Math.WebFragment.Formula;
using KleeneStar.Math.WebInclude;
using System.Reflection;
using System.Text.RegularExpressions;
using WebExpress.WebCore.WebAttribute;
using WebExpress.WebUI.WebIcon;

namespace KleeneStar.Math.Test.WebInclude
{
    /// <summary>
    /// Tests the files the pages are given: that they exist, that their icons do, and that their texts
    /// are there in both languages.
    /// </summary>
    public class UnitTestMathInclude
    {
        private static readonly Assembly _assembly = typeof(KleeneStarPlugin).Assembly;

        /// <summary>
        /// Opens an embedded file.
        /// </summary>
        /// <param name="assembly">The assembly holding it.</param>
        /// <param name="ending">The end of its name.</param>
        /// <returns>The file.</returns>
        private static Stream Open(Assembly assembly, string ending)
        {
            return assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(x => x.Replace('\\', '/').EndsWith(ending)));
        }

        /// <summary>
        /// Reads an embedded file.
        /// </summary>
        /// <param name="assembly">The assembly holding it.</param>
        /// <param name="ending">The end of its name.</param>
        /// <returns>The text.</returns>
        internal static string Read(Assembly assembly, string ending)
        {
            using var reader = new StreamReader(Open(assembly, ending));

            return reader.ReadToEnd();
        }

        /// <summary>
        /// Returns the scripts of the add-ons.
        /// </summary>
        /// <returns>The scripts.</returns>
        private static string[] Scripts()
        {
            return [.. new[] { "js/kleenestar.math.library.js", "js/kleenestar.math.palette.js", "js/kleenestar.math.field.js", "editor/addons/math.js", "editor/plugins/math.js" }.Select(x => Read(_assembly, x))];
        }

        /// <summary>
        /// Returns the texts of a language of the scripts.
        /// </summary>
        /// <param name="language">The language.</param>
        /// <returns>The texts by their key.</returns>
        private static Dictionary<string, string> Texts(string language)
        {
            return Regex.Matches(Read(_assembly, $"js/i18n/{language}.js"), "^    \"([^\"]+)\": \"([^\"]+)\"", RegexOptions.Multiline)
                .ToDictionary(x => x.Groups[1].Value, x => x.Groups[2].Value);
        }

        /// <summary>
        /// Tests that every included file is shipped, the texts before the scripts that read them.
        /// </summary>
        [Fact]
        public void Files()
        {
            var assets = typeof(IncludeMathEditorAddonScript).GetCustomAttributesData()
                .Where(x => x.AttributeType == typeof(AssetAttribute))
                .Select(x => (string)x.ConstructorArguments[0].Value)
                .ToList();

            Assert.Equal(8, assets.Count);
            Assert.All(assets, x => Assert.NotEmpty(Read(_assembly, x["/assets/".Length..])));
            Assert.True(assets.FindLastIndex(x => x.Contains("/i18n/")) < assets.FindIndex(x => x.Contains("/kleenestar.math.library.js")));
        }

        /// <summary>
        /// Tests that the libraries the scripts load are shipped, with every font their style names, and
        /// that the scripts look for them where the page says they are.
        /// </summary>
        [Fact]
        public void Libraries()
        {
            var script = Scripts()[0];
            var style = Read(_assembly, "katex/katex.min.css");
            var fonts = Regex.Matches(style, @"url\(([^)]+)\)").Select(x => x.Groups[1].Value).Distinct().ToList();

            Assert.All(Regex.Matches(script, "_load\\(\"([^\"]+)\"").Select(x => x.Groups[1].Value), x => Assert.NotEmpty(Read(_assembly, x)));
            Assert.Contains($"META_NAME = \"{MathAddonMetaFragment.AssetsMetaName}\"", script);
            Assert.Equal(20, fonts.Count);
            Assert.All(fonts, x =>
            {
                using var font = Open(_assembly, "katex/" + x);

                Assert.EndsWith(".woff2", x);
                Assert.True(font.Length > 0);
            });
        }

        /// <summary>
        /// Tests that the licenses of what is brought along are shipped beside it.
        /// </summary>
        [Fact]
        public void Licenses()
        {
            Assert.Contains("MIT License", Read(_assembly, "katex/LICENSE.txt"));
            Assert.Contains("SIL OPEN FONT LICENSE", Read(_assembly, "katex/OFL.txt"), StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Permission is hereby granted", Read(_assembly, "mathlive/LICENSE.txt"));
            Assert.All(new[] { "KaTeX", "MathLive" }, x => Assert.Contains(x, Read(_assembly, "NOTICE.txt")));
        }

        /// <summary>
        /// Tests that nothing is loaded from another host: neither by a script nor by a style of the plugin.
        /// </summary>
        [Fact]
        public void Offline()
        {
            Assert.All([.. Scripts(), Read(_assembly, "css/kleenestar.math.css"), Read(_assembly, "katex/katex.min.css")], x => Assert.DoesNotContain("://", x));
        }

        /// <summary>
        /// Tests that the scripts name icons the icon set has: another is drawn as a filled square.
        /// </summary>
        [Fact]
        public void Icons()
        {
            var known = Regex.Matches(Read(typeof(IconPen).Assembly, "webexpress.webui.icon.css"), @"\.wx-icon-light-([a-z0-9-]+)").Select(x => x.Groups[1].Value).ToHashSet();
            var used = new[] { "square-root-variable", "add-row-above", "add-row-below", "table-row-delete", "add-column-above", "add-column-below", "table-column-delete" };

            Assert.All(used, x => Assert.Contains(x, known));
            Assert.All(used, x => Assert.Contains(Scripts(), y => y.Contains($"\"{x}\"")));
        }

        /// <summary>
        /// Tests that both languages have the same texts and that every text is used.
        /// </summary>
        [Fact]
        public void Languages()
        {
            var english = Texts("en");
            var scripts = string.Concat(Scripts());

            Assert.Equal(english.Keys.Order(), Texts("de").Keys.Order());
            // a key is written whole or without its first part, which is computed then
            Assert.All(english.Keys.Where(x => !x.StartsWith("group.")), x => Assert.True(scripts.Contains($"\"{x}\"") || scripts.Contains($"\"{x[(x.IndexOf('.') + 1)..]}\"") || scripts.Contains($"${{key}}.{x[(x.LastIndexOf('.') + 1)..]}"), x));
            Assert.All(english.Keys.Where(x => x.StartsWith("group.")), x => Assert.Contains($"id: \"{x["group.".Length..]}\"", scripts));
        }

        /// <summary>
        /// Tests that the server's texts are there in both languages.
        /// </summary>
        [Fact]
        public void ServerTexts()
        {
            var keys = new[] { "en", "de" }
                .Select(x => Read(_assembly, "Internationalization." + x).Split('\n').Where(y => y.Contains('=')).Select(y => y.Split('=')[0].Trim()).Order().ToArray())
                .ToArray();

            Assert.Equal(2, keys[0].Length);
            Assert.Equal(keys[0], keys[1]);
        }
    }
}

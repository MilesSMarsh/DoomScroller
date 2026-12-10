using System.IO;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.Tests.EditMode
{
    // Acceptance coverage for docs/tasks/042-ui-look-trials.md: kit layout and import settings,
    // font licence, the four themes (Greybox + three variants), readable contrast, text sizes and
    // row heights no smaller than today's, prefab roles, and the views reading the kit.
    public class UiKitLookAcceptanceTests
    {
        private const string KitSprites = "Assets/UI/Kit/Sprites";
        private const string KitFonts = "Assets/UI/Kit/Fonts";
        private const string KitPrefabs = "Assets/UI/Kit/Prefabs";
        private const string ThemesFolder = "Assets/Resources/UI/Themes";

        private static readonly string[] SpriteSets = { "Carved", "Chamfer", "Rounded", "Square" };

        private static readonly string[] RequiredSpriteNames =
        {
            "panel", "card", "button", "button_pressed", "button_disabled", "button_selected",
            "input", "toggle_on", "toggle_off", "divider", "icon_frame"
        };

        private const float ContrastMinimum = 4.5f; // WCAG AA for body text

        // ---- Layout, meta files, sprite import ----

        [Test]
        public void KitFolders_ExistForSpritesFontsAndPrefabs()
        {
            Assert.IsTrue(Directory.Exists(KitSprites));
            Assert.IsTrue(Directory.Exists(KitFonts));
            Assert.IsTrue(Directory.Exists(KitPrefabs));
        }

        [Test]
        public void KitAndThemeFiles_EachHaveAMetaFile()
        {
            var roots = new[] { Path.Combine(Application.dataPath, "UI"), Path.Combine(Application.dataPath, "Resources", "UI") };
            var missing = new System.Collections.Generic.List<string>();
            foreach (var root in roots)
            {
                foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                {
                    if (file.EndsWith(".meta") || file.EndsWith(".DS_Store")) continue;
                    if (!File.Exists(file + ".meta")) missing.Add(file);
                }
            }

            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [Test]
        public void SpriteSets_EachHaveEveryRequiredState()
        {
            foreach (var set in SpriteSets)
            {
                foreach (var name in RequiredSpriteNames)
                {
                    var path = $"{KitSprites}/{set}/{name}.png";
                    Assert.IsTrue(File.Exists(path), path);
                }
            }
        }

        [Test]
        public void KitSprites_AreSingleNineSlicedWithoutMipmaps()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { KitSprites });
            Assert.GreaterOrEqual(guids.Length, SpriteSets.Length * RequiredSpriteNames.Length);

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, path);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, path);
                Assert.IsFalse(importer.mipmapEnabled, path);

                var border = importer.spriteBorder;
                Assert.Greater(border.x, 0f, path);
                Assert.Greater(border.z, 0f, path);
                // The divider is a 32x4 horizontal rule: it slices left/right only, so its
                // vertical borders stay 0 by design.
                if (Path.GetFileNameWithoutExtension(path) != "divider")
                {
                    Assert.Greater(border.y, 0f, path);
                    Assert.Greater(border.w, 0f, path);
                }

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.Greater(texture.width, border.x + border.z, path);
                Assert.Greater(texture.height, border.y + border.w, path);
            }
        }

        // ---- Font and licence ----

        [Test]
        public void Fonts_HaveOflLicenceNextToThem()
        {
            var licence = $"{KitFonts}/OFL.txt";
            Assert.IsTrue(File.Exists(licence));
            var text = File.ReadAllText(licence);
            Assert.IsTrue(text.Contains("SIL Open Font License"), "licence text");
            Assert.IsTrue(text.Contains("Noto Project"), "licence text names the Noto project");
        }

        [Test]
        public void Fonts_EveryTtfLoadsAsAFontAsset()
        {
            var fonts = Directory.GetFiles(Path.Combine(Application.dataPath, "UI", "Kit", "Fonts"), "*.ttf");
            Assert.Greater(fonts.Length, 0);
            foreach (var file in fonts)
            {
                var path = $"{KitFonts}/{Path.GetFileName(file)}";
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>(path), path);
            }
        }

        // ---- Themes ----

        [Test]
        public void Themes_GreyboxPlusTwoOrThreeVariants()
        {
            var guids = AssetDatabase.FindAssets("t:UiKitTheme", new[] { ThemesFolder });
            Assert.IsNotNull(LoadTheme("Greybox"));
            var variants = guids.Length - 1;
            Assert.That(variants, Is.InRange(2, 3), "variant count (excluding Greybox)");
        }

        [Test]
        public void Greybox_ReproducesTodaysLook()
        {
            var greybox = LoadTheme("Greybox");
            Assert.IsNotNull(greybox);
            Assert.IsTrue(SameColor(new Color(0.08f, 0.08f, 0.1f, 1f), greybox.background), "background");
            Assert.IsTrue(SameColor(new Color(1f, 1f, 1f, 0.08f), greybox.surface), "surface");
            Assert.IsTrue(SameColor(new Color(1f, 1f, 1f, 0.15f), greybox.primary), "primary");
            Assert.IsTrue(SameColor(Color.white, greybox.text), "text");
            Assert.IsTrue(SameColor(new Color(1f, 0.55f, 0.55f, 1f), greybox.danger), "danger");
            Assert.IsTrue(SameColor(new Color(0.75f, 0.95f, 0.6f, 0.9f), greybox.reward), "reward");
            Assert.IsTrue(SameColor(new Color(1f, 1f, 1f, 0.12f), greybox.input), "input");
            Assert.AreEqual(64, greybox.titleSize);
            Assert.AreEqual(52, greybox.cardTitleSize);
            Assert.AreEqual(40, greybox.buttonSize);
            Assert.AreEqual(32, greybox.bodySize);
            Assert.AreEqual(30, greybox.captionSize);
            Assert.AreEqual(26, greybox.chipSize);
            Assert.IsFalse(greybox.autoRowHeight);
        }

        [Test]
        public void Variants_HaveDistinctBackgrounds()
        {
            var names = new[] { "Hearth", "Moonlit", "Wildwood" };
            for (var i = 0; i < names.Length; i++)
            {
                for (var j = i + 1; j < names.Length; j++)
                {
                    var a = LoadTheme(names[i]);
                    var b = LoadTheme(names[j]);
                    Assert.IsNotNull(a, names[i]);
                    Assert.IsNotNull(b, names[j]);
                    Assert.IsFalse(SameColor(a.background, b.background), $"{names[i]} vs {names[j]}");
                    Assert.IsFalse(SameColor(a.primary, b.primary), $"{names[i]} vs {names[j]}");
                }
            }
        }

        [Test]
        public void EveryTheme_UsesOneSpriteSetForAllItsShapes()
        {
            foreach (var theme in LoadAllThemes())
            {
                string set = null;
                foreach (var sprite in ThemeSprites(theme))
                {
                    Assert.IsNotNull(sprite, theme.name);
                    var folder = Path.GetFileName(Path.GetDirectoryName(AssetDatabase.GetAssetPath(sprite)));
                    set ??= folder;
                    Assert.AreEqual(set, folder, $"{theme.name}: {sprite.name}");
                }
            }
        }

        [Test]
        public void EveryTheme_TextSizesNoSmallerThanGreybox()
        {
            var greybox = LoadTheme("Greybox");
            foreach (var theme in LoadAllThemes())
            {
                Assert.GreaterOrEqual(theme.titleSize, greybox.titleSize, theme.name);
                Assert.GreaterOrEqual(theme.cardTitleSize, greybox.cardTitleSize, theme.name);
                Assert.GreaterOrEqual(theme.promptSize, greybox.promptSize, theme.name);
                Assert.GreaterOrEqual(theme.buttonSize, greybox.buttonSize, theme.name);
                Assert.GreaterOrEqual(theme.statSize, greybox.statSize, theme.name);
                Assert.GreaterOrEqual(theme.labelSize, greybox.labelSize, theme.name);
                Assert.GreaterOrEqual(theme.bodySize, greybox.bodySize, theme.name);
                Assert.GreaterOrEqual(theme.captionSize, greybox.captionSize, theme.name);
                Assert.GreaterOrEqual(theme.chipSize, greybox.chipSize, theme.name);
            }
        }

        [Test]
        public void EveryTheme_TextContrastMeetsAA()
        {
            foreach (var theme in LoadAllThemes())
            {
                var bg = Opaque(theme.background);
                var panel = Over(theme.surface, bg);      // what a panel or card caption shows
                var button = Over(theme.primary, panel);  // what a button label sits on
                var input = Over(theme.input, panel);     // what an input field shows

                AssertContrast(theme, "text on panel", theme.text, panel);
                AssertContrast(theme, "mutedText on panel", theme.mutedText, panel);
                AssertContrast(theme, "accent on panel", theme.accent, panel);
                AssertContrast(theme, "reward on panel", theme.reward, panel);
                AssertContrast(theme, "hp on panel", theme.hp, panel);
                AssertContrast(theme, "danger on background", theme.danger, bg);
                AssertContrast(theme, "text on button", theme.text, button);
                AssertContrast(theme, "text on input", theme.text, input);
                if (theme.name != "Greybox")
                {
                    // Greybox's placeholder (45% white) is today's look and is left as it was.
                    AssertContrast(theme, "placeholder on input", theme.placeholderText, input);
                }
            }
        }

        [Test]
        public void EveryTheme_RowsNeverShrinkBelowTodaysHeight()
        {
            foreach (var theme in LoadAllThemes())
            {
                foreach (var height in new[] { 40f, 100f, 124f })
                {
                    var go = new GameObject("row", typeof(LayoutElement));
                    try
                    {
                        var row = go.GetComponent<LayoutElement>();
                        theme.FitRow(row, height);
                        var effective = Mathf.Max(row.minHeight, row.preferredHeight);
                        Assert.GreaterOrEqual(effective, height, $"{theme.name} @ {height}");
                    }
                    finally
                    {
                        Object.DestroyImmediate(go);
                    }
                }
            }
        }

        // ---- Prefabs and the kit asset ----

        [Test]
        public void KitPrefabs_HaveTheRightRoleAndOnlyBuiltInOrProjectScripts()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            Assert.IsNotNull(kit);
            var expected = new (GameObject prefab, UiKitElement.Role role)[]
            {
                (kit.buttonPrefab, UiKitElement.Role.Button),
                (kit.panelPrefab, UiKitElement.Role.Panel),
                (kit.cardPrefab, UiKitElement.Role.Card),
                (kit.inputFieldPrefab, UiKitElement.Role.InputField),
                (kit.headerPrefab, UiKitElement.Role.Header),
            };
            foreach (var (prefab, role) in expected)
            {
                Assert.IsNotNull(prefab, role.ToString());
                StringAssert.StartsWith(KitPrefabs, AssetDatabase.GetAssetPath(prefab), role.ToString());
                Assert.AreEqual(role, prefab.GetComponent<UiKitElement>().role, role.ToString());

                foreach (var component in prefab.GetComponentsInChildren<Component>(true))
                {
                    Assert.IsNotNull(component, $"{prefab.name} has a missing script");
                    var ns = component.GetType().Namespace ?? "";
                    Assert.IsTrue(ns.StartsWith("UnityEngine") || ns.StartsWith("DoomScroller"),
                        $"{prefab.name}: {component.GetType().FullName}");
                }
            }
        }

        [Test]
        public void KitFolder_ContainsNoDllsOrThirdPartyBinaries()
        {
            var dlls = Directory.GetFiles(Path.Combine(Application.dataPath, "UI"), "*.dll", SearchOption.AllDirectories);
            Assert.IsEmpty(dlls);
        }

        [Test]
        public void UiKitAsset_ActiveThemeIsOneOfTheAuthoredThemes()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            Assert.IsNotNull(kit);
            var path = AssetDatabase.GetAssetPath(kit.activeTheme);
            StringAssert.StartsWith(ThemesFolder, path);
        }

        // ---- Views read the kit ----

        [Test]
        public void FeedCardView_ProfileView_AccountScreenView_DoNotLoadLegacyFontDirectly()
        {
            foreach (var file in ViewFiles())
            {
                var source = File.ReadAllText(file);
                Assert.IsFalse(source.Contains("LegacyRuntime.ttf"), Path.GetFileName(file));
            }
        }

        [Test]
        public void ProfileView_PortraitPlaceholderTint_ComesFromTheTheme()
        {
            // Known miss: ProfileView.cs CreatePortrait still sets a literal 15% white for a missing
            // portrait instead of a kit token, so one variant can't restyle it.
            var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Inventory", "ProfileView.cs"));
            Assert.IsFalse(source.Contains("new Color(1f, 1f, 1f, 0.15f)"),
                "ProfileView.cs CreatePortrait: placeholder tint is a hardcoded colour");
        }

        // ---- Helpers ----

        private static UiKitTheme LoadTheme(string name) =>
            AssetDatabase.LoadAssetAtPath<UiKitTheme>($"{ThemesFolder}/{name}.asset");

        private static UiKitTheme[] LoadAllThemes()
        {
            var guids = AssetDatabase.FindAssets("t:UiKitTheme", new[] { ThemesFolder });
            var themes = new UiKitTheme[guids.Length];
            for (var i = 0; i < guids.Length; i++)
            {
                themes[i] = AssetDatabase.LoadAssetAtPath<UiKitTheme>(AssetDatabase.GUIDToAssetPath(guids[i]));
            }

            Assert.Greater(themes.Length, 0);
            return themes;
        }

        private static Sprite[] ThemeSprites(UiKitTheme t) => new[]
        {
            t.panel, t.card, t.button, t.buttonPressed, t.buttonDisabled, t.buttonSelected,
            t.inputField, t.toggleOn, t.toggleOff, t.divider, t.iconFrame
        };

        private static string[] ViewFiles() => new[]
        {
            Path.Combine(Application.dataPath, "Scripts", "Feed", "FeedCardView.cs"),
            Path.Combine(Application.dataPath, "Scripts", "Inventory", "ProfileView.cs"),
            Path.Combine(Application.dataPath, "Scripts", "UI", "AccountScreenView.cs"),
        };

        private static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f &&
            Mathf.Abs(a.b - b.b) < 0.002f && Mathf.Abs(a.a - b.a) < 0.002f;

        private static Color Opaque(Color c) => new(c.r, c.g, c.b, 1f);

        // Source-over blend of a translucent colour onto an opaque backdrop.
        private static Color Over(Color fg, Color bg) =>
            new(fg.r * fg.a + bg.r * (1 - fg.a), fg.g * fg.a + bg.g * (1 - fg.a), fg.b * fg.a + bg.b * (1 - fg.a), 1f);

        private static float Luminance(Color c)
        {
            static float Lin(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Lin(c.r) + 0.7152f * Lin(c.g) + 0.0722f * Lin(c.b);
        }

        private static float Contrast(Color a, Color b)
        {
            var la = Luminance(a);
            var lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        private static void AssertContrast(UiKitTheme theme, string pair, Color text, Color backdrop)
        {
            var ratio = Contrast(Over(text, backdrop), backdrop);
            Assert.GreaterOrEqual(ratio, ContrastMinimum, $"{theme.name}: {pair} is {ratio:F2}:1");
        }
    }
}

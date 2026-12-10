using System.IO;
using System.Linq;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.Tests.EditMode
{
    // Acceptance coverage for docs/tasks/042-ui-look-trials.md: every kit prefab takes its look from
    // every authored theme when applied, the regenerate menu command exists, theme fonts come only
    // from the kit's font folder, and the three restyled views read the theme.
    public class UiKitPrefabApplyTests
    {
        private const string ThemesFolder = "Assets/Resources/UI/Themes";
        private const string KitFonts = "Assets/UI/Kit/Fonts";

        [Test]
        public void EveryPrefab_AppliesEveryTheme_WithoutThrowing()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            Assert.IsNotNull(kit);
            var prefabs = new[] { kit.buttonPrefab, kit.panelPrefab, kit.cardPrefab, kit.inputFieldPrefab, kit.headerPrefab };

            foreach (var theme in LoadAllThemes())
            {
                foreach (var prefab in prefabs)
                {
                    var instance = Object.Instantiate(prefab);
                    try
                    {
                        var element = instance.GetComponent<UiKitElement>();
                        Assert.DoesNotThrow(() => element.Apply(theme), $"{theme.name} on {prefab.name}");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
            }
        }

        [Test]
        public void ButtonPrefab_TakesSpriteColourAndLabelFromTheTheme()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            foreach (var theme in LoadAllThemes())
            {
                var instance = Object.Instantiate(kit.buttonPrefab);
                try
                {
                    instance.GetComponent<UiKitElement>().Apply(theme);
                    var image = instance.GetComponent<Image>();
                    var label = instance.GetComponentInChildren<Text>(true);
                    Assert.IsNotNull(label, $"{theme.name}: Button prefab has no label Text");
                    Assert.AreSame(theme.button, image.sprite, theme.name);
                    Assert.AreEqual(theme.primary, image.color, theme.name);
                    Assert.AreEqual(theme.buttonSize, label.fontSize, theme.name);
                    Assert.AreEqual(theme.text, label.color, theme.name);
                    Assert.IsNotNull(label.font, theme.name);
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            }
        }

        [Test]
        public void PanelAndCardPrefabs_TakeSpriteAndSurfaceFromTheTheme()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            foreach (var theme in LoadAllThemes())
            {
                foreach (var (prefab, sprite) in new[] { (kit.panelPrefab, theme.panel), (kit.cardPrefab, theme.card) })
                {
                    var instance = Object.Instantiate(prefab);
                    try
                    {
                        instance.GetComponent<UiKitElement>().Apply(theme);
                        var image = instance.GetComponent<Image>();
                        Assert.AreSame(sprite, image.sprite, $"{theme.name}: {prefab.name}");
                        Assert.AreEqual(Image.Type.Sliced, image.type, $"{theme.name}: {prefab.name}");
                        Assert.AreEqual(theme.surface, image.color, $"{theme.name}: {prefab.name}");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
            }
        }

        [Test]
        public void HeaderPrefab_UsesTitleSizeAndAccentFromTheTheme()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            foreach (var theme in LoadAllThemes())
            {
                var instance = Object.Instantiate(kit.headerPrefab);
                try
                {
                    instance.GetComponent<UiKitElement>().Apply(theme);
                    var text = instance.GetComponent<Text>();
                    Assert.AreEqual(theme.titleSize, text.fontSize, theme.name);
                    Assert.AreEqual(theme.accent, text.color, theme.name);
                    Assert.IsNotNull(text.font, theme.name);
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            }
        }

        [Test]
        public void InputFieldPrefab_HasTextAndPlaceholderAndTakesThemeColours()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            foreach (var theme in LoadAllThemes())
            {
                var instance = Object.Instantiate(kit.inputFieldPrefab);
                try
                {
                    instance.GetComponent<UiKitElement>().Apply(theme);
                    var field = instance.GetComponent<InputField>();
                    Assert.IsNotNull(field, $"{theme.name}: InputField prefab has no InputField");
                    Assert.IsNotNull(field.textComponent, theme.name);
                    Assert.IsNotNull(field.placeholder, theme.name);
                    Assert.AreSame(theme.inputField, instance.GetComponent<Image>().sprite, theme.name);
                    Assert.AreEqual(theme.text, field.textComponent.color, theme.name);
                    Assert.AreEqual(theme.placeholderText, field.placeholder.color, theme.name);
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            }
        }

        [Test]
        public void ThemeFonts_ComeOnlyFromTheKitFontFolder()
        {
            foreach (var theme in LoadAllThemes())
            {
                foreach (var font in new[] { theme.bodyFont, theme.boldFont, theme.titleFont })
                {
                    if (font == null) continue; // empty = Unity's built-in font, by design
                    var path = AssetDatabase.GetAssetPath(font);
                    // Built-in fonts (Greybox's LegacyRuntime) have no Assets/ path; project fonts must sit in the kit.
                    if (!path.StartsWith("Assets/")) continue;
                    StringAssert.StartsWith(KitFonts + "/", path, theme.name);
                }
            }
        }

        [Test]
        public void RegenerateMenuCommand_ExistsInTheKitGenerator()
        {
            // The generator lives in an Editor folder (not in a test-visible assembly), so check its source.
            var source = File.ReadAllText(Path.Combine(Application.dataPath, "UI", "Kit", "Editor", "UiKitGenerator.cs"));
            StringAssert.Contains("[MenuItem(\"Doom Scroller/UI Kit/Regenerate\")]", source);
        }

        [Test]
        public void ViewsReadTheKitTheme()
        {
            var files = new[]
            {
                Path.Combine(Application.dataPath, "Scripts", "Feed", "FeedCardView.cs"),
                Path.Combine(Application.dataPath, "Scripts", "Inventory", "ProfileView.cs"),
                Path.Combine(Application.dataPath, "Scripts", "UI", "AccountScreenView.cs"),
            };
            foreach (var file in files)
            {
                StringAssert.Contains("UiKit.Theme", File.ReadAllText(file), Path.GetFileName(file));
            }
        }

        private static UiKitTheme[] LoadAllThemes()
        {
            var guids = AssetDatabase.FindAssets("t:UiKitTheme", new[] { ThemesFolder });
            Assert.GreaterOrEqual(guids.Length, 4);
            return guids
                .Select(g => AssetDatabase.LoadAssetAtPath<UiKitTheme>(AssetDatabase.GUIDToAssetPath(g)))
                .ToArray();
        }
    }
}

using DoomScroller.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DoomScroller.Tests
{
    public class UiKitTests
    {
        [Test]
        public void UiKitAsset_LoadsWithActiveThemeAndPrefabs()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);

            Assert.IsNotNull(kit);
            Assert.IsNotNull(kit.activeTheme);
            foreach (var prefab in new[] { kit.buttonPrefab, kit.panelPrefab, kit.cardPrefab, kit.inputFieldPrefab, kit.headerPrefab })
            {
                Assert.IsNotNull(prefab);
                Assert.IsNotNull(prefab.GetComponent<UiKitElement>(), prefab.name);
            }
        }

        [Test]
        public void EveryTheme_HasFontAndSlicedSprites()
        {
            var guids = AssetDatabase.FindAssets("t:UiKitTheme");
            Assert.GreaterOrEqual(guids.Length, 3);

            foreach (var guid in guids)
            {
                var theme = AssetDatabase.LoadAssetAtPath<UiKitTheme>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(theme.bodyFont, theme.name);
                // Dungeon card text uses an arrow, and WebGL has no OS font to fall back on.
                if (theme.autoRowHeight)
                {
                    var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(theme.bodyFont));
                    Assert.IsNotEmpty(importer.fontReferences, theme.name);
                }
                foreach (var sprite in new[]
                {
                    theme.panel, theme.card, theme.button, theme.buttonPressed, theme.buttonDisabled,
                    theme.buttonSelected, theme.inputField, theme.toggleOn, theme.toggleOff, theme.divider, theme.iconFrame
                })
                {
                    Assert.IsNotNull(sprite, theme.name);
                    Assert.AreNotEqual(Vector4.zero, sprite.border, $"{theme.name}: {sprite.name}");
                }
            }
        }
    }
}

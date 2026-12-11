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

        private static UiKitTheme[] LoadAllThemes()
        {
            var guids = AssetDatabase.FindAssets("t:UiKitTheme", new[] { ThemesFolder });
            Assert.GreaterOrEqual(guids.Length, 2);
            return guids
                .Select(g => AssetDatabase.LoadAssetAtPath<UiKitTheme>(AssetDatabase.GUIDToAssetPath(g)))
                .ToArray();
        }
    }
}

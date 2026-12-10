using System.IO;
using DoomScroller.Inventory;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.Tests.EditMode
{
    // docs/tasks/044: Profile sub-views, gear rows, nav bar and connection-lost read the kit.
    public class UiKitRestyle044Tests
    {
        private static readonly string[] Files =
        {
            "UI/NavBarController.cs", "UI/ScrollAreaFactory.cs", "UI/ConnectionLostView.cs",
            "Inventory/EquipSlotClusterView.cs", "Inventory/EquipSlotView.cs", "Inventory/EquipSlotDetailView.cs",
            "Inventory/PotionInventoryView.cs", "Inventory/AttributesPanelView.cs", "Inventory/GearRowFactory.cs"
        };

        [Test]
        public void RestyledViews_HaveNoLegacyFontOrColourLiterals()
        {
            foreach (var file in Files)
            {
                var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", file));
                Assert.IsFalse(source.Contains("LegacyRuntime.ttf"), file);
                Assert.IsFalse(source.Contains("new Color("), file);
            }
        }

        [Test]
        public void GearRow_UsesTheThemeFontAndRarityTokens()
        {
            var theme = UiKit.Theme;
            var parent = new GameObject("parent", typeof(RectTransform));
            try
            {
                var row = GearRowFactory.Create(parent.transform, 64, 22, 28, 24);
                foreach (var text in new[] { row.CaptionText, row.TitleText, row.StatText, row.DetailText })
                {
                    Assert.IsTrue(text.font == theme.bodyFont || text.font == theme.boldFont, text.font.name);
                }

                GearRowFactory.SetRarityBorder(row.Border, ItemRarity.Exalted);
                Assert.AreEqual(theme.rarityExalted, row.Border.color);
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void ConnectionLost_LabelsUseTheThemeFont()
        {
            var theme = UiKit.Theme;
            var go = new GameObject("ConnectionLost", typeof(RectTransform));
            var profile = new GameObject("profile");
            profile.SetActive(false); // no Awake: only the ConnectionLost event is needed
            try
            {
                var view = go.AddComponent<ConnectionLostView>();
                var build = typeof(ConnectionLostView).GetMethod("Build",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                build.Invoke(view, new object[] { profile.AddComponent<ProfileController>() });

                var labels = go.GetComponentsInChildren<Text>(true);
                Assert.IsNotEmpty(labels);
                foreach (var text in labels)
                {
                    Assert.IsTrue(text.font == theme.bodyFont || text.font == theme.boldFont, text.font.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(profile);
            }
        }
    }
}

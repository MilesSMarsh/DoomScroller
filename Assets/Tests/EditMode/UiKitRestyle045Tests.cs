using System;
using System.IO;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // docs/tasks/045: Village, its buildings and the Wandering Merchant read the kit.
    public class UiKitRestyle045Tests
    {
        private const float Tolerance = 0.002f;

        private static readonly string[] Files =
        {
            "VillageView.cs", "VillageMarketView.cs", "VillageBlacksmithView.cs", "VillageAlchemistView.cs",
            "VillageInnView.cs", "VillageTavernView.cs", "VillageQuestBoardView.cs", "WanderingMerchantView.cs"
        };

        private static readonly (string Name, Func<UiKitTheme, Color> Get, Color Expected)[] TodaysLiterals =
        {
            ("villageBackground", t => t.villageBackground, new Color(0.05f, 0.05f, 0.06f, 1f)),
            ("merchantBackground", t => t.merchantBackground, new Color(0.06f, 0.05f, 0.04f, 1f)),
            ("establishmentStrip", t => t.establishmentStrip, new Color(0.22f, 0.16f, 0.1f, 1f)),
            ("stripText", t => t.stripText, new Color(1f, 1f, 1f, 0.4f)),
            ("stripCurrentText", t => t.stripCurrentText, new Color(0.4f, 0.85f, 1f, 1f)),
            ("subtitleText", t => t.subtitleText, new Color(1f, 1f, 1f, 0.6f)),
            ("statusText", t => t.statusText, new Color(0.6f, 0.9f, 1f, 0.95f)),
            ("buyButton", t => t.buyButton, new Color(0.2f, 0.55f, 0.3f, 0.7f)),
            ("sellButton", t => t.sellButton, new Color(0.55f, 0.4f, 0.15f, 0.7f)),
            ("rowLocked", t => t.rowLocked, new Color(1f, 1f, 1f, 0.02f)),
        };

        [Test]
        public void RestyledViews_HaveNoLegacyFontOrColourLiterals()
        {
            foreach (var file in Files)
            {
                var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Encounters", file));
                Assert.IsFalse(source.Contains("LegacyRuntime.ttf"), file);
                Assert.IsFalse(source.Contains("new Color("), file);
            }
        }

        [Test]
        public void NewTokens_DefaultToTodaysColours_AndGreyboxKeepsThem()
        {
            var defaults = ScriptableObject.CreateInstance<UiKitTheme>();
            var greybox = Resources.Load<UiKitTheme>("UI/Themes/Greybox");
            try
            {
                Assert.IsNotNull(greybox);
                foreach (var (name, get, expected) in TodaysLiterals)
                {
                    AssertColor(expected, get(defaults), $"default {name}");
                    AssertColor(expected, get(greybox), $"Greybox {name}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
            }
        }

        [Test]
        public void Hearth_NewTokens_AreOpaqueEnoughForText()
        {
            var hearth = Resources.Load<UiKitTheme>("UI/Themes/Hearth");
            Assert.IsNotNull(hearth);
            foreach (var color in new[] { hearth.stripText, hearth.stripCurrentText, hearth.subtitleText, hearth.statusText })
            {
                Assert.GreaterOrEqual(color.a, 0.9f);
            }
        }

        private static void AssertColor(Color expected, Color actual, string label)
        {
            Assert.AreEqual(expected.r, actual.r, Tolerance, label);
            Assert.AreEqual(expected.g, actual.g, Tolerance, label);
            Assert.AreEqual(expected.b, actual.b, Tolerance, label);
            Assert.AreEqual(expected.a, actual.a, Tolerance, label);
        }
    }
}

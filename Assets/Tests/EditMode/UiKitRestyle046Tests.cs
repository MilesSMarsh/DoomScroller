using System;
using System.IO;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // docs/tasks/046: combat playback, combat resolution and the reward chest read the kit.
    public class UiKitRestyle046Tests
    {
        private const float Tolerance = 0.002f;

        private static readonly (string Name, Func<UiKitTheme, Color> Get, Color Expected)[] TodaysLiterals =
        {
            ("combatBackground", t => t.combatBackground, new Color(0.05f, 0.05f, 0.06f, 1f)),
            ("hintText", t => t.hintText, new Color(0.4f, 0.85f, 1f, 0.95f)),
            ("victory", t => t.victory, new Color(0.4f, 0.9f, 0.4f, 1f)),
            ("defeat", t => t.defeat, new Color(0.9f, 0.4f, 0.4f, 1f)),
            ("playerHpFill", t => t.playerHpFill, new Color(0.3f, 0.75f, 0.35f, 1f)),
            ("enemyHpFill", t => t.enemyHpFill, new Color(0.8f, 0.3f, 0.25f, 1f)),
            ("barOutline", t => t.barOutline, new Color(1f, 1f, 1f, 0.85f)),
            ("barTrack", t => t.barTrack, new Color(0f, 0f, 0f, 0.6f)),
            ("chestClosed", t => t.chestClosed, new Color(0.45f, 0.28f, 0.12f, 1f)),
            ("chestOpen", t => t.chestOpen, new Color(0.85f, 0.65f, 0.2f, 1f)),
            ("goldText", t => t.goldText, new Color(1f, 0.85f, 0.4f, 1f)),
        };

        private static string Read(string folder, string file) =>
            File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", folder, file));

        [Test]
        public void ResolutionAndRewardChest_HaveNoLegacyFontOrColourLiterals()
        {
            foreach (var file in new[] { "CombatResolutionView.cs", "RewardChestView.cs" })
            {
                var source = Read("Encounters", file);
                Assert.IsFalse(source.Contains("LegacyRuntime.ttf"), file);
                Assert.IsFalse(source.Contains("new Color("), file);
            }
        }

        [Test]
        public void Playback_KeepsLegacyFontOnlyForDamageNumberPopups()
        {
            var source = Read("Combat", "CombatPlaybackView.cs");
            Assert.AreEqual(1, source.Split(new[] { "LegacyRuntime.ttf" }, StringSplitOptions.None).Length - 1);
            var popup = source.Substring(source.IndexOf("PopupRoutine(RectTransform", StringComparison.Ordinal));
            Assert.IsTrue(popup.Contains("LegacyRuntime.ttf"));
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
        public void Hearth_HpBarsUseHpAndDangerTokens()
        {
            var hearth = Resources.Load<UiKitTheme>("UI/Themes/Hearth");
            Assert.IsNotNull(hearth);
            AssertColor(hearth.hp, hearth.playerHpFill, "playerHpFill");
            AssertColor(hearth.danger, hearth.enemyHpFill, "enemyHpFill");
        }

        private static void AssertColor(Color expected, Color actual, string label)
        {
            Assert.AreEqual(expected.r, actual.r, Tolerance, label + " r");
            Assert.AreEqual(expected.g, actual.g, Tolerance, label + " g");
            Assert.AreEqual(expected.b, actual.b, Tolerance, label + " b");
            Assert.AreEqual(expected.a, actual.a, Tolerance, label + " a");
        }
    }
}

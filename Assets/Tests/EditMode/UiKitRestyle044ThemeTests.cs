using System;
using DoomScroller.Inventory;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // docs/tasks/044 theme-level criteria: the new tokens default to (and Greybox keeps) the
    // colours views hardcoded before the restyle; Hearth text stays readable and no smaller
    // than Greybox; Greybox rarity tints match ItemRarityInfo; Hearth uses the ui-style.md palette.
    public class UiKitRestyle044ThemeTests
    {
        private const string GreyboxPath = "UI/Themes/Greybox";
        private const string HearthPath = "UI/Themes/Hearth";
        private const float Tolerance = 0.002f;

        // Colours that views hardcoded before 044 (pre-restyle literals). Each new token must
        // default to its entry here, and Greybox must set the same value so Greybox looks as today.
        private static readonly (string Name, Func<UiKitTheme, Color> Get, Color Expected)[] TodaysLiterals =
        {
            ("navBar", t => t.navBar, new Color(0.05f, 0.05f, 0.07f, 0.95f)),
            ("hpLow", t => t.hpLow, new Color(0.95f, 0.4f, 0.35f, 1f)),
            ("rowSurface", t => t.rowSurface, new Color(1f, 1f, 1f, 0.06f)),
            ("surfaceRaised", t => t.surfaceRaised, new Color(1f, 1f, 1f, 0.1f)),
            ("slotLocked", t => t.slotLocked, new Color(0f, 0f, 0f, 0.35f)),
            ("slotLockedIcon", t => t.slotLockedIcon, new Color(1f, 1f, 1f, 0.06f)),
            ("captionText", t => t.captionText, new Color(1f, 1f, 1f, 0.55f)),
            ("statText", t => t.statText, new Color(1f, 1f, 1f, 0.7f)),
            ("descriptionText", t => t.descriptionText, new Color(1f, 1f, 1f, 0.65f)),
            ("detailText", t => t.detailText, new Color(0.75f, 0.9f, 1f, 0.85f)),
            ("pointsText", t => t.pointsText, new Color(0.6f, 0.9f, 1f, 1f)),
            ("allocateButton", t => t.allocateButton, new Color(0.25f, 0.6f, 0.3f, 0.85f)),
            ("drinkButton", t => t.drinkButton, new Color(0.2f, 0.55f, 0.3f, 0.7f)),
            ("unequipButton", t => t.unequipButton, new Color(0.5f, 0.2f, 0.2f, 0.5f)),
            ("deleteButton", t => t.deleteButton, new Color(0.5f, 0.15f, 0.15f, 0.6f)),
            ("confirmDeleteButton", t => t.confirmDeleteButton, new Color(0.55f, 0.15f, 0.15f, 0.85f)),
            ("dialogScrim", t => t.dialogScrim, new Color(0f, 0f, 0f, 0.75f)),
            ("dialog", t => t.dialog, new Color(0.14f, 0.14f, 0.16f, 1f)),
        };

        [Test]
        public void NewTokens_DefaultToTodaysHardcodedColours()
        {
            var defaults = ScriptableObject.CreateInstance<UiKitTheme>();
            try
            {
                foreach (var (name, get, expected) in TodaysLiterals)
                {
                    AssertColor(expected, get(defaults), $"default {name}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
            }
        }

        [Test]
        public void Greybox_NewTokens_MatchTodaysHardcodedColours()
        {
            var greybox = Resources.Load<UiKitTheme>(GreyboxPath);
            Assert.IsNotNull(greybox, "Greybox theme asset missing");
            foreach (var (name, get, expected) in TodaysLiterals)
            {
                AssertColor(expected, get(greybox), $"Greybox {name}");
            }
        }

        [Test]
        public void Greybox_RarityTokens_MatchItemRarityInfo()
        {
            var greybox = Resources.Load<UiKitTheme>(GreyboxPath);
            Assert.IsNotNull(greybox);
            AssertRarityTokens(greybox, "Greybox");
        }

        // Spec 044, as decided by Miles (2026-12-10): Hearth's rarity tints use the UI theme
        // palette recorded in memory/ui-style.md, not ItemRarityInfo.
        [Test]
        public void Hearth_RarityTokens_MatchUiStylePalette()
        {
            var hearth = Resources.Load<UiKitTheme>(HearthPath);
            Assert.IsNotNull(hearth, "Hearth theme asset missing");
            AssertColor(new Color(0.7f, 0.7f, 0.7f, 1f), hearth.rarityPlain, "Hearth rarityPlain (#B3B3B3)");
            AssertColor(new Color(0.35f, 0.75f, 0.4f, 1f), hearth.rarityTempered, "Hearth rarityTempered (#59BF66)");
            AssertColor(new Color(0.3f, 0.55f, 0.95f, 1f), hearth.rarityRuned, "Hearth rarityRuned (#4D8CF2)");
            AssertColor(new Color(0.65f, 0.4f, 0.9f, 1f), hearth.rarityRelic, "Hearth rarityRelic (#A666E6)");
            AssertColor(new Color(0.95f, 0.65f, 0.2f, 1f), hearth.rarityExalted, "Hearth rarityExalted (#F2A633)");
        }

        [Test]
        public void Hearth_TypeSizes_NotSmallerThanGreybox()
        {
            var hearth = Resources.Load<UiKitTheme>(HearthPath);
            var greybox = Resources.Load<UiKitTheme>(GreyboxPath);
            Assert.IsNotNull(hearth);
            Assert.IsNotNull(greybox);

            Assert.GreaterOrEqual(hearth.bodySize, greybox.bodySize, "bodySize");
            Assert.GreaterOrEqual(hearth.captionSize, greybox.captionSize, "captionSize");
            Assert.GreaterOrEqual(hearth.labelSize, greybox.labelSize, "labelSize");
            Assert.GreaterOrEqual(hearth.buttonSize, greybox.buttonSize, "buttonSize");
            Assert.GreaterOrEqual(hearth.statSize, greybox.statSize, "statSize");
        }

        [Test]
        public void Hearth_TextTokens_ReadableOnHearthSurfaces()
        {
            var hearth = Resources.Load<UiKitTheme>(HearthPath);
            Assert.IsNotNull(hearth);

            var surfaces = new[] { hearth.background, hearth.surface, hearth.rowSurface, hearth.surfaceRaised, hearth.dialog };
            var texts = new[]
            {
                ("text", hearth.text), ("captionText", hearth.captionText), ("statText", hearth.statText),
                ("descriptionText", hearth.descriptionText), ("detailText", hearth.detailText),
                ("pointsText", hearth.pointsText), ("hpLow", hearth.hpLow)
            };

            foreach (var (name, color) in texts)
            {
                foreach (var surface in surfaces)
                {
                    var ratio = ContrastRatio(color, surface);
                    Assert.GreaterOrEqual(ratio, 4.5f, $"{name} on Hearth surface {surface}: contrast {ratio:F2}");
                }
            }
        }

        [Test]
        public void Hearth_ButtonLabels_ReadableOnButtonFills()
        {
            var hearth = Resources.Load<UiKitTheme>(HearthPath);
            Assert.IsNotNull(hearth);

            var fills = new[]
            {
                ("primary", hearth.primary), ("allocateButton", hearth.allocateButton),
                ("drinkButton", hearth.drinkButton), ("unequipButton", hearth.unequipButton),
                ("deleteButton", hearth.deleteButton), ("confirmDeleteButton", hearth.confirmDeleteButton)
            };

            foreach (var (name, fill) in fills)
            {
                var ratio = ContrastRatio(hearth.text, fill);
                Assert.GreaterOrEqual(ratio, 4.5f, $"text on {name}: contrast {ratio:F2}");
            }
        }

        private static void AssertRarityTokens(UiKitTheme theme, string label)
        {
            AssertColor(ItemRarityInfo.ColorFor(ItemRarity.Plain), theme.rarityPlain, $"{label} rarityPlain");
            AssertColor(ItemRarityInfo.ColorFor(ItemRarity.Tempered), theme.rarityTempered, $"{label} rarityTempered");
            AssertColor(ItemRarityInfo.ColorFor(ItemRarity.Runed), theme.rarityRuned, $"{label} rarityRuned");
            AssertColor(ItemRarityInfo.ColorFor(ItemRarity.Relic), theme.rarityRelic, $"{label} rarityRelic");
            AssertColor(ItemRarityInfo.ColorFor(ItemRarity.Exalted), theme.rarityExalted, $"{label} rarityExalted");
        }

        private static void AssertColor(Color expected, Color actual, string name)
        {
            var close = Mathf.Abs(expected.r - actual.r) <= Tolerance
                        && Mathf.Abs(expected.g - actual.g) <= Tolerance
                        && Mathf.Abs(expected.b - actual.b) <= Tolerance
                        && Mathf.Abs(expected.a - actual.a) <= Tolerance;
            Assert.IsTrue(close, $"{name}: expected {expected} but was {actual}");
        }

        // WCAG contrast ratio over opaque RGB (alpha ignored; the checked Hearth surfaces are opaque).
        private static float ContrastRatio(Color a, Color b)
        {
            var la = RelativeLuminance(a);
            var lb = RelativeLuminance(b);
            var hi = Mathf.Max(la, lb);
            var lo = Mathf.Min(la, lb);
            return (hi + 0.05f) / (lo + 0.05f);
        }

        private static float RelativeLuminance(Color c) =>
            0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);

        private static float Linear(float channel) =>
            channel <= 0.03928f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
    }
}

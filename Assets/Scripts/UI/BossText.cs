using System;
using DoomScroller.Feed;
using DoomScroller.Progression;

namespace DoomScroller.UI
{
    // Wording and numbers for the boss card, boss fight screen, reward page, Region Gate card and the
    // Crossroads boss status (061). Plain C#; views only render these.
    public static class BossText
    {
        public const string RecoversLine = "Recovers over time";

        // Whole percent of max HP left; never reads 0% while the boss is alive or 100% once damaged.
        public static int HpPercent(int hp, int max)
        {
            if (max <= 0 || hp <= 0)
            {
                return 0;
            }

            if (hp >= max)
            {
                return 100;
            }

            return Math.Max(1, Math.Min(99, (int)Math.Round(hp * 100.0 / max)));
        }

        public static float HpFraction(int hp, int max) => max <= 0 ? 0f : Math.Max(0f, Math.Min(1f, hp / (float)max));

        public static string HpLabel(int hp, int max) => $"{hp}/{max} ({HpPercent(hp, max)}%)";

        public static string Epithet(EncounterData boss) =>
            string.IsNullOrEmpty(boss?.epithet) ? "Boss" : boss.epithet;

        public static string TimesBeatenLine(int times) => times > 0 ? $"Beaten {times}x" : "";

        public static string KeyItemLine(EncounterData boss)
        {
            var name = boss?.keyItem != null ? boss.keyItem.materialName : null;
            return string.IsNullOrEmpty(name) ? "" : $"Rare: {name}, crafting material";
        }

        // The region this boss's gate leads to, or null when there is no next region asset yet.
        public static RegionDefinition NextRegion(EncounterData boss, RegionCatalog catalog)
        {
            var gate = catalog?.FindByBoss(boss?.Id)?.gate;
            return gate == null ? null : catalog.Find(gate.targetRegionId);
        }

        public static string RegionName(RegionDefinition region) =>
            region == null ? "" : string.IsNullOrEmpty(region.displayName) ? region.regionId : region.displayName;

        // Shown until the boss is first beaten, and only when a next region exists.
        public static string UnlockLine(EncounterData boss, RegionCatalog catalog, int timesBeaten)
        {
            var next = NextRegion(boss, catalog);
            return timesBeaten > 0 || next == null ? "" : $"Beat it to unlock {RegionName(next)}";
        }

        // Boss fight screen.
        public static string FightIntro(EncounterData boss) => boss?.introLine ?? "";

        public static string FightOutcomeLine(EncounterData boss, bool won) =>
            (won ? boss?.victoryLine : boss?.defeatLine) ?? "";

        public static string DamageSummary(int startHp, int finalHp, int max)
        {
            var left = Math.Max(0, Math.Min(finalHp, max));
            var dealt = Math.Max(0, startHp - left);
            return $"Damage dealt: {dealt}\nBoss HP left: {HpLabel(left, max)}";
        }

        // Reward page, first win only (a win with no next region has no unlock).
        public static string UnlockedMessage(string regionName) =>
            string.IsNullOrEmpty(regionName)
                ? ""
                : $"{regionName} unlocked: take the Region Gate or travel from the Village's Crossroads";

        // Region Gate card.
        public static string GateDestinationLine(string regionName) => $"Leads to {regionName}";

        public static string GateClosedLine(string regionName) => $"The road to the {regionName} isn't open yet";

        public static string GateRegionName(EncounterData gate, RegionCatalog catalog)
        {
            var region = catalog?.Find(gate?.targetRegionId);
            if (region != null)
            {
                return RegionName(region);
            }

            return string.IsNullOrEmpty(gate?.targetRegionName) ? gate?.targetRegionId ?? "" : gate.targetRegionName;
        }

        // Crossroads row status for a region's own boss: "Gate open", "Beaten" or "Not yet beaten".
        public static string CrossroadsStatus(RegionDefinition region, BossProgress bosses)
        {
            if (region?.boss == null || bosses == null)
            {
                return "";
            }

            if (region.gate != null && bosses.IsGateOpen(region.gate.Id))
            {
                return "Gate open";
            }

            return bosses.TimesDefeated(region.boss.Id) > 0 ? "Beaten" : "Not yet beaten";
        }

        public static string CrossroadsLockedLabel(EncounterData previousBoss) =>
            string.IsNullOrEmpty(previousBoss?.title) ? CrossroadsModel.LockedLabel : $"Beat {previousBoss.title} to unlock";
    }
}

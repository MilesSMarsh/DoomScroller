using System;
using System.IO;
using UnityEngine;

namespace DoomScroller.Editor
{
    // The reference-loadouts file (docs/balance/reference-loadouts.json) the balance sim reads.
    // Plain data; JsonUtility keeps the defaults below for any field the file leaves out.
    [Serializable]
    public class SimItemRef
    {
        // Asset name (or display name) of a WeaponDefinition / EquipmentDefinition.
        public string id;
        public string rarity = "Plain";
    }

    [Serializable]
    public class SimLoadout
    {
        public string name;
        public int level = 1;
        public int constitution = 5;
        public int agility = 5;
        public int spirit = 5;
        public int expertise = 5;

        // Weapons fill the right hand, then the left.
        public SimItemRef[] weapons = new SimItemRef[0];
        public SimItemRef[] equipment = new SimItemRef[0];

        // Optional: only these regions (empty = every region).
        public string[] regions = new string[0];
    }

    // Time and policy assumptions for the session sim. Every number is a parameter; the
    // defaults are guesses for the analysts to override in the JSON.
    [Serializable]
    public class SimAssumptions
    {
        public int baseMaxHealth = 100;
        public int constitutionHealthPerPoint = 5;

        // Seconds a card is read before a decision (engage) or skimmed past (skim).
        public float readSeconds = 3f;
        public float skimSeconds = 1f;

        // Fight replay length = simulated fight seconds * this + overhead (result screen, rewards).
        public float fightPlaybackScale = 1f;
        public float fightOverheadSeconds = 8f;
        public float treasureSeconds = 6f;
        public float resourceOverheadSeconds = 5f;

        // Engage commits to a boss when its badge win fraction is at least this; skim never does.
        public float bossAttemptMinWin = 0.4f;

        // Minutes between boss attempts in the boss table (the boss regenerates meanwhile).
        public float bossAttemptIntervalMinutes = 10f;
        public int bossMaxAttempts = 60;

        public float maxSessionMinutes = 240f;

        // Feed cards the account has already seen when a session starts in the order-1 region
        // (0 = a brand-new account, so the new-account Ambush grace applies). Later regions
        // assume an established account.
        public int lifetimeCardsAtStart = 0;

        public int badgeRuns = 64;
    }

    [Serializable]
    public class SimConfig
    {
        public int seed = 12345;
        public SimAssumptions assumptions = new SimAssumptions();
        public SimLoadout[] loadouts = new SimLoadout[0];

        public static SimConfig Load(string path)
        {
            var config = JsonUtility.FromJson<SimConfig>(File.ReadAllText(path));
            if (config == null || config.loadouts == null || config.loadouts.Length == 0)
            {
                throw new InvalidDataException("No loadouts in " + path);
            }

            return config;
        }
    }
}

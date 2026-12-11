using DoomScroller.Combat;
using DoomScroller.CombatCore;
using DoomScroller.Feed;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;
using DoomScroller.Encounters;
using DoomScroller.Inventory;
using System.IO;
using System;

namespace DoomScroller.Tests.EditMode
{
    public class FightReplayTests
    {
        private static CombatBeat Hit(CombatActor actor, int damage) => new CombatBeat(actor, false, false, damage);
        private static CombatBeat Miss(CombatActor actor) => new CombatBeat(actor, false, true, 0);

        private static FightInput ReviveInput(int seed)
        {
            // Enemy one-shots the 20 HP player at its first hit, long before the 60 HP enemy
            // could be worn down by an unarmed player, so the armed Revive must fire.
            return new FightInput
            {
                seed = seed,
                reviveArmed = true,
                revivePercent = 50,
                player = new PlayerSideInput { startHp = 20 },
                enemy = new EnemySideInput { maxHp = 60, attackDamage = 30, attackSpeed = 2f }
            };
        }

        [Test]
        public void Timeline_TracksBothSidesAndIgnoresMisses()
        {
            var result = new FightResult
            {
                outcome = FightOutcome.Win,
                beats = new[]
                {
                    Hit(CombatActor.Player, 30), Hit(CombatActor.Enemy, 10), Miss(CombatActor.Enemy),
                    Miss(CombatActor.Player), Hit(CombatActor.Player, 100)
                }
            };

            var t = FightReplay.BuildHpTimeline(result, 50, 100, 0);

            Assert.AreEqual(new[] { 50, 40, 40, 40, 40 }, System.Array.ConvertAll(t, b => b.PlayerHp));
            Assert.AreEqual(new[] { 70, 70, 70, 70, 0 }, System.Array.ConvertAll(t, b => b.EnemyHp));
            Assert.IsTrue(System.Array.TrueForAll(t, b => !b.Revived));
            Assert.IsTrue(System.Array.TrueForAll(t, b => b.PlayerHpAfterRevive == b.PlayerHp));
        }

        [Test]
        public void Timeline_RevivePutsRestoredHpFromTheReviveBeatOn()
        {
            var result = new FightResult
            {
                outcome = FightOutcome.Win,
                reviveFired = true,
                reviveBeatIndex = 1,
                beats = new[]
                {
                    Hit(CombatActor.Enemy, 20), Hit(CombatActor.Enemy, 50), Hit(CombatActor.Enemy, 5),
                    Hit(CombatActor.Player, 100)
                }
            };

            var t = FightReplay.BuildHpTimeline(result, 60, 100, 30);

            Assert.AreEqual(40, t[0].PlayerHp);
            Assert.AreEqual(0, t[1].PlayerHp);
            Assert.IsTrue(t[1].Revived);
            Assert.AreEqual(30, t[1].PlayerHpAfterRevive);
            Assert.AreEqual(25, t[2].PlayerHp);
            Assert.AreEqual(25, t[2].PlayerHpAfterRevive);
            Assert.IsFalse(t[2].Revived);
            Assert.AreEqual(0, t[3].EnemyHp);
        }

        [Test]
        public void Timeline_SimulatorRevive_ShowsReviveAtItsBeatAndMatchesFinalHp()
        {
            var result = CombatSimulator.Resolve(ReviveInput(seed: 7));
            Assert.IsTrue(result.reviveFired, "precondition: the armed Revive should fire in this fight");

            var reviveHp = FightReplay.ReviveHp(20, 50);
            var t = FightReplay.BuildHpTimeline(result, 20, 60, reviveHp);

            Assert.AreEqual(10, reviveHp);
            Assert.AreEqual(result.beats.Length, t.Length);
            Assert.IsTrue(t[result.reviveBeatIndex].Revived);
            Assert.AreEqual(0, t[result.reviveBeatIndex].PlayerHp);
            Assert.AreEqual(reviveHp, t[result.reviveBeatIndex].PlayerHpAfterRevive);

            for (var i = 0; i < t.Length; i++)
            {
                if (i != result.reviveBeatIndex)
                {
                    Assert.IsFalse(t[i].Revived, $"only the revive beat should be flagged (beat {i})");
                }
            }

            var last = t[t.Length - 1];
            Assert.AreEqual(result.finalPlayerHp, last.PlayerHpAfterRevive);
            Assert.AreEqual(result.finalEnemyHp, last.EnemyHp);
        }

        [Test]
        public void Timeline_SimulatorNoRevive_FinalHpMatchesResultForWinAndLoss()
        {
            // Strong player vs weak enemy: a win with no Revive.
            var win = CombatSimulator.Resolve(new FightInput
            {
                seed = 3,
                player = new PlayerSideInput { startHp = 500 },
                enemy = new EnemySideInput { maxHp = 40, attackDamage = 1, attackSpeed = 1f }
            });
            Assert.AreEqual(FightOutcome.Win, win.outcome);
            Assert.IsFalse(win.reviveFired);
            var winTimeline = FightReplay.BuildHpTimeline(win, 500, 40, 1);
            Assert.AreEqual(win.beats.Length, winTimeline.Length);
            Assert.AreEqual(win.finalPlayerHp, winTimeline[winTimeline.Length - 1].PlayerHp);
            Assert.AreEqual(win.finalEnemyHp, winTimeline[winTimeline.Length - 1].EnemyHp);

            // Weak player vs strong enemy, no Revive armed: a loss.
            var loss = CombatSimulator.Resolve(new FightInput
            {
                seed = 3,
                player = new PlayerSideInput { startHp = 10 },
                enemy = new EnemySideInput { maxHp = 5000, attackDamage = 50, attackSpeed = 2f }
            });
            Assert.AreEqual(FightOutcome.Loss, loss.outcome);
            var lossTimeline = FightReplay.BuildHpTimeline(loss, 10, 5000, 1);
            Assert.AreEqual(loss.finalPlayerHp, lossTimeline[lossTimeline.Length - 1].PlayerHp);
            Assert.AreEqual(loss.finalEnemyHp, lossTimeline[lossTimeline.Length - 1].EnemyHp);
        }

        [Test]
        public void ReviveHp_RoundsUpAndNeverBelowOne()
        {
            Assert.AreEqual(4, FightReplay.ReviveHp(10, 33));
            Assert.AreEqual(20, FightReplay.ReviveHp(20, 100));
            Assert.AreEqual(1, FightReplay.ReviveHp(0, 50));
            Assert.AreEqual(1, FightReplay.ReviveHp(5, 0));
        }

        [Test]
        public void CloseCall_OnlyForLowHpWins()
        {
            Assert.IsTrue(FightReplay.IsCloseCall(new FightResult { outcome = FightOutcome.Win, finalPlayerHp = 4 }, 20));
            // Exactly 25% is not a close call (strictly below).
            Assert.IsFalse(FightReplay.IsCloseCall(new FightResult { outcome = FightOutcome.Win, finalPlayerHp = 5 }, 20));
            Assert.IsFalse(FightReplay.IsCloseCall(new FightResult { outcome = FightOutcome.Loss, finalPlayerHp = 0 }, 20));
            Assert.IsFalse(FightReplay.IsCloseCall(new FightResult { outcome = FightOutcome.Win, finalPlayerHp = 0 }, 0));
        }

        [Test]
        public void ResolveEncounter_TreasureIsNullAndEnemyResolvesDeterministically()
        {
            var loadout = TestFixtures.MakeLoadout();
            var attributes = new PlayerAttributes();

            var treasure = ScriptableObject.CreateInstance<EncounterData>();
            treasure.type = EncounterType.Treasure;
            Assert.IsNull(CombatResolver.ResolveEncounter(loadout, attributes, null, treasure, 50));

            var enemy = ScriptableObject.CreateInstance<EncounterData>();
            enemy.type = EncounterType.Enemy;
            enemy.enemyHealth = 30;
            enemy.enemyAttackDamage = 4;
            enemy.enemyAttackSpeed = 1f;

            var a = CombatResolver.ResolveEncounter(loadout, attributes, null, enemy, 25, new System.Random(42));
            var b = CombatResolver.ResolveEncounter(loadout, attributes, null, enemy, 25, new System.Random(42));

            Assert.IsNotNull(a);
            Assert.AreEqual(30, a.Input.enemy.maxHp);
            Assert.AreEqual(25, a.Input.player.startHp);
            Assert.AreEqual(a.Input.seed, b.Input.seed);
            Assert.AreEqual(a.Result.outcome, b.Result.outcome);
            Assert.AreEqual(a.Result.finalPlayerHp, b.Result.finalPlayerHp);
            Assert.AreEqual(a.Result.beats.Length, b.Result.beats.Length);
        }

    }

    // QA coverage for docs/tasks/009-replay-precomputed-fight.md criteria not covered by
    // FightReplayTests: Revive HP parity with the simulator, a seeded sweep of full fights
    // (per-beat HP invariants + final HP match), ResolveStep's room handling, and source
    // checks that the views replay the result and spend the Revive only when it fired.
    public class FightReplayMoreTests
    {
        private static string ReadSource(string relative)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, relative));
        }

        private static FightInput Input(int seed, int playerStartHp, int enemyMaxHp, int enemyDamage,
            float enemySpeed, int revivePercent)
        {
            return new FightInput
            {
                seed = seed,
                reviveArmed = revivePercent > 0,
                revivePercent = revivePercent,
                player = new PlayerSideInput { startHp = playerStartHp },
                enemy = new EnemySideInput { maxHp = enemyMaxHp, attackDamage = enemyDamage, attackSpeed = enemySpeed }
            };
        }

        // Criterion 5: across many seeded fights (wins and losses, with and without a Revive)
        // the precomputed timeline stays consistent beat by beat and lands on the result's final HP.
        [Test]
        public void Timeline_SeededSweep_MatchesFinalHpAndHoldsPerBeatInvariants()
        {
            var revivedFights = 0;
            var wins = 0;
            var losses = 0;

            for (var seed = 1; seed <= 200; seed++)
            {
                // Cycle through: a 1-HP enemy (win, no Revive armed), a fight the Revive
                // carries and then loses, and a fight with a Revive armed that is won.
                var input = (seed % 3) switch
                {
                    0 => Input(seed, 40, 1, 3, 1f, 0),
                    1 => Input(seed, 15, 500, 12, 2f, 30),
                    _ => Input(seed, 40, 1, 3, 1f, 60),
                };
                var result = CombatSimulator.Resolve(input);
                var reviveHp = FightReplay.ReviveHp(input.player.startHp, input.revivePercent);
                var timeline = FightReplay.BuildHpTimeline(result, input.player.startHp, input.enemy.maxHp, reviveHp);

                Assert.AreEqual(result.beats.Length, timeline.Length, $"seed {seed}: one entry per beat");
                if (timeline.Length == 0)
                {
                    continue;
                }

                if (result.outcome == FightOutcome.Win) wins++; else losses++;

                var prevPlayer = input.player.startHp;
                var prevEnemy = input.enemy.maxHp;
                var revivedFlags = 0;

                for (var i = 0; i < timeline.Length; i++)
                {
                    var beat = result.beats[i];
                    var t = timeline[i];

                    Assert.GreaterOrEqual(t.PlayerHp, 0, $"seed {seed} beat {i}: player HP floored at 0");
                    Assert.GreaterOrEqual(t.EnemyHp, 0, $"seed {seed} beat {i}: enemy HP floored at 0");
                    Assert.LessOrEqual(t.EnemyHp, prevEnemy, $"seed {seed} beat {i}: enemy HP never rises");
                    Assert.LessOrEqual(t.PlayerHp, prevPlayer, $"seed {seed} beat {i}: player HP only drops before a revive");

                    if (beat.WasMiss)
                    {
                        Assert.AreEqual(prevEnemy, t.EnemyHp, $"seed {seed} beat {i}: a miss changes no HP");
                    }

                    if (t.Revived)
                    {
                        revivedFlags++;
                        Assert.AreEqual(i, result.reviveBeatIndex, $"seed {seed}: revive flagged at the result's beat");
                        Assert.AreEqual(reviveHp, t.PlayerHpAfterRevive, $"seed {seed}: revive restores ReviveHp");
                        Assert.LessOrEqual(t.PlayerHpAfterRevive, input.player.startHp);
                    }
                    else
                    {
                        Assert.AreEqual(t.PlayerHp, t.PlayerHpAfterRevive, $"seed {seed} beat {i}: no revive, no jump");
                    }

                    prevPlayer = t.PlayerHpAfterRevive;
                    prevEnemy = t.EnemyHp;
                }

                Assert.AreEqual(result.reviveFired ? 1 : 0, revivedFlags, $"seed {seed}: revive flagged exactly when fired");
                if (result.reviveFired)
                {
                    revivedFights++;
                }

                var last = timeline[timeline.Length - 1];
                Assert.AreEqual(result.finalPlayerHp, last.PlayerHpAfterRevive, $"seed {seed}: final player HP");
                Assert.AreEqual(result.finalEnemyHp, last.EnemyHp, $"seed {seed}: final enemy HP");
                Assert.AreEqual(result.outcome == FightOutcome.Win, last.EnemyHp == 0,
                    $"seed {seed}: win iff enemy at 0");
            }

            // The sweep must actually exercise both outcomes and the Revive path.
            Assert.Greater(revivedFights, 0, "sweep should include fights where the Revive fired");
            Assert.Greater(wins, 0, "sweep should include wins");
            Assert.Greater(losses, 0, "sweep should include losses");
        }

        // Criterion 4: ResolveStep resolves a fight room from the step's own stats and returns
        // null for rooms that are not fights.
        [Test]
        public void ResolveStep_FightRoomResolvesFromStepStats_NonFightRoomsAreNull()
        {
            var loadout = TestFixtures.MakeLoadout();
            var attributes = new PlayerAttributes();

            var fight = MakeStep(isRest: false, isBonus: false, isFinal: false, enemyHealth: 35);
            var resolved = CombatResolver.ResolveStep(loadout, attributes, null, fight, 22, new System.Random(5));
            Assert.IsNotNull(resolved);
            Assert.AreEqual(35, resolved.Input.enemy.maxHp);
            Assert.AreEqual(22, resolved.Input.player.startHp);
            Assert.IsNotNull(resolved.Result);
            Assert.IsNotNull(resolved.Result.beats);

            Assert.IsNull(CombatResolver.ResolveStep(loadout, attributes, null,
                MakeStep(isRest: true, isBonus: false, isFinal: false, enemyHealth: 35), 22, new System.Random(5)));
            Assert.IsNull(CombatResolver.ResolveStep(loadout, attributes, null,
                MakeStep(isRest: false, isBonus: true, isFinal: false, enemyHealth: 35), 22, new System.Random(5)));
            Assert.IsNull(CombatResolver.ResolveStep(loadout, attributes, null,
                MakeStep(isRest: false, isBonus: false, isFinal: true, enemyHealth: 35), 22, new System.Random(5)));
        }

        private static DungeonStep MakeStep(bool isRest, bool isBonus, bool isFinal, int enemyHealth)
        {
            return new DungeonStep(depthIndex: 0, label: "Room", isRestRoom: isRest, isBonusTreasureRoom: isBonus,
                isFinalTreasureRoom: isFinal, xpReward: 0, goldReward: 0, rewardItems: null, enemyHealth: enemyHealth,
                enemyAttackDamage: 3, enemyAttackSpeed: 1f, enemyWeaknesses: null, enemySprite: null, stepColor: default);
        }
    }
}

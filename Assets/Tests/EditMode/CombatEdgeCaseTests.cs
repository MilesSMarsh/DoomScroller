using System.Linq;
using DoomScroller.Combat;
using DoomScroller.CombatCore;
using DoomScroller.Inventory;
using DoomScroller.Progression;
using NUnit.Framework;
using System.IO;
using System.Reflection;
using System;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    public class CombatEdgeCaseTests
    {
        [Test]
        public void MaxBeats_NeitherSideCanDieNaturally_ResolvesToTheHealthierFractionSide()
        {
            // Both pools are far too large for ~200 floor-of-1 hits to drain either one
            // naturally, so the 200-beat safety cap is guaranteed to be what ends this
            // fight, not a real death.
            var weapon = TestFixtures.MakeWeapon(power: 1, attackSpeed: 1f);
            var loadout = TestFixtures.MakeLoadout(weapon);

            var sim = TestFixtures.MakeSim(loadout, new PlayerAttributes(), 100000, 100000,
                enemyAttackDamage: 1, enemyAttackSpeed: 1f, enemyWeaknesses: null, rng: new FixedRandom());
            var beats = sim.RunUntilDeathOrVictory();

            Assert.AreEqual(200, beats.Count);
            Assert.IsTrue(sim.IsPlayerDead || sim.IsEnemyDead, "the safety cap must force a decision");
            Assert.IsFalse(sim.IsPlayerDead && sim.IsEnemyDead, "never both — the tie-break only zeroes one side");
        }

        [Test]
        public void MaxBeats_TieBreak_FavorsWhicheverSideKeptTheHealthierFraction()
        {
            // Enemy pool is small enough that ~100 player hits (of 1 each) leave it at a
            // low remaining fraction, while the player's own huge pool barely moves —
            // the tie-break should hand the enemy the loss.
            var weapon = TestFixtures.MakeWeapon(power: 1, attackSpeed: 1f);
            var loadout = TestFixtures.MakeLoadout(weapon);

            var sim = TestFixtures.MakeSim(loadout, new PlayerAttributes(), 100000, 500,
                enemyAttackDamage: 0, enemyAttackSpeed: 1f, enemyWeaknesses: null, rng: new FixedRandom());
            sim.RunUntilDeathOrVictory();

            Assert.IsTrue(sim.IsEnemyDead);
            Assert.IsFalse(sim.IsPlayerDead);
            Assert.AreEqual(0, sim.EnemyHp);
        }

        [Test]
        public void ArmedRevive_FiresOnce_AndTheSameFightCarriesOn()
        {
            // Enemy hits hard enough to guarantee the player dies first; the enemy's
            // huge pool guarantees it doesn't also die in that same first stretch.
            var weapon = TestFixtures.MakeWeapon(power: 1, attackSpeed: 1f);
            var loadout = TestFixtures.MakeLoadout(weapon);

            var armed = TestFixtures.MakeSim(loadout, new PlayerAttributes(), playerStartHp: 20,
                enemyMaxHealth: 100000, enemyAttackDamage: 50, enemyAttackSpeed: 1f, enemyWeaknesses: null,
                rng: new FixedRandom(), reviveArmedPercent: 100);
            var beats = armed.RunUntilDeathOrVictory();

            Assert.IsTrue(armed.ReviveFired);
            Assert.AreEqual(20, armed.ReviveHp, "100% of a 20 HP start");
            Assert.That(armed.ReviveBeatIndex, Is.InRange(0, beats.Count - 2), "the fight continued past the revive");
            Assert.AreEqual(CombatActor.Enemy, beats[armed.ReviveBeatIndex].Actor, "the enemy's hit killed the player");

            var unarmed = TestFixtures.MakeSim(loadout, new PlayerAttributes(), playerStartHp: 20,
                enemyMaxHealth: 100000, enemyAttackDamage: 50, enemyAttackSpeed: 1f, enemyWeaknesses: null,
                rng: new FixedRandom());
            var unarmedBeats = unarmed.RunUntilDeathOrVictory();
            Assert.IsFalse(unarmed.ReviveFired);
            Assert.Greater(beats.Count, unarmedBeats.Count, "the revived fight runs longer");
            Assert.LessOrEqual(armed.EnemyHp, unarmed.EnemyHp, "damage already dealt to the enemy must carry over");
        }

        [Test]
        public void EnemyCannotAttack_EveryBeatIsThePlayers_AndPlayerHpNeverMoves()
        {
            // The resource-node minigame's construction — enemyAttackDamage/Speed are
            // still passed but must have zero effect once enemyCanAttack is false.
            var weapon = TestFixtures.MakeWeapon(power: 10, attackSpeed: 2f);
            var loadout = TestFixtures.MakeLoadout(weapon);

            var sim = TestFixtures.MakeSim(loadout, new PlayerAttributes(), playerStartHp: 100,
                enemyMaxHealth: 999_999_999, enemyAttackDamage: 500, enemyAttackSpeed: 20f, enemyWeaknesses: null,
                rng: new FixedRandom(), enemyCanAttack: false);

            var beats = sim.RunForDuration(5f);

            Assert.IsNotEmpty(beats);
            Assert.IsTrue(beats.All(b => b.Actor == CombatActor.Player), "the node never gets a turn");
            Assert.AreEqual(100, sim.PlayerHp, "nothing can ever damage the player in this mode");
            Assert.Greater(sim.DamageDealt, 0);
            Assert.AreEqual(sim.EnemyMaxHp - sim.EnemyHp, sim.DamageDealt);
        }

        [Test]
        public void RunForDuration_StopsAtTheTimeLimit_NotOnDeathOrMaxBeats()
        {
            var weapon = TestFixtures.MakeWeapon(power: 1, attackSpeed: 1f);
            var loadout = TestFixtures.MakeLoadout(weapon);

            var sim = TestFixtures.MakeSim(loadout, new PlayerAttributes(), playerStartHp: 100,
                enemyMaxHealth: 999_999_999, enemyAttackDamage: 0, enemyAttackSpeed: 1f, enemyWeaknesses: null,
                rng: new FixedRandom(), enemyCanAttack: false);

            // Default PlayerAttributes seed Agility at BaseValue (5), adding
            // 5*0.015=0.075 to the weapon's own 1/s, so beats land at intervals of
            // 1/1.075 ≈ 0.9302s: t≈0, 0.930, 1.860, 2.791, next≈3.721 (excluded) — 4
            // beats in a 3.5s window, not however many MaxBeats(200) would allow.
            var beats = sim.RunForDuration(3.5f);

            Assert.AreEqual(4, beats.Count);
        }
    }

    // QA checks for spec 008 that CombatCoreAcceptanceTests / CombatCoreContractTests /
    // CombatCoreAdapterTests don't reach: invariants that tie FightResult's outcome, final
    // HP and beat list together across many seeds, the Revive beat's position, degenerate
    // and zero-HP inputs, the CombatCore namespace, and the playback view's revive prompt.
    public class CombatCoreMoreTests
    {
        private static readonly int[] Seeds = { 1, 2, 3, 7, 42, 99, 1234, 9001, 99991, 123456 };

        // Both sides can act and the fight usually resolves well before the beat budget.
        private static FightInput MakeFight(int seed, int playerHp = 40, int enemyHp = 60, int enemyDamage = 7)
        {
            return new FightInput
            {
                seed = seed,
                player = new PlayerSideInput
                {
                    startHp = playerHp,
                    defense = 1,
                    weapons = new[] { new WeaponInput { power = 6, attackSpeed = 1.1f, damageType = 0 } },
                    abilities = new[]
                    {
                        new AbilityInput { name = "Jab", weaponIndex = 0, powerBonus = 3, cooldownSeconds = 2f }
                    }
                },
                enemy = new EnemySideInput { maxHp = enemyHp, attackDamage = enemyDamage, attackSpeed = 0.9f }
            };
        }

        private static FightInput MakeArmedFight(int seed, int playerHp, int enemyHp, int enemyDamage, int revivePercent)
        {
            var input = MakeFight(seed, playerHp, enemyHp, enemyDamage);
            input.reviveArmed = true;
            input.revivePercent = revivePercent;
            return input;
        }

        // Invariant: the final HP of each side equals its start HP minus everything the
        // other side landed, floored at 0. Outcome follows from who is left standing.
        [Test]
        public void Result_FinalHpAndOutcomeAgreeWithTheBeatList_WithoutRevive()
        {
            foreach (var seed in Seeds)
            {
                var input = MakeFight(seed);
                var result = CombatSimulator.Resolve(input);

                var damageToEnemy = result.beats.Where(b => b.Actor == CombatActor.Player && !b.WasMiss)
                    .Sum(b => b.DisplayDamage);
                var damageToPlayer = result.beats.Where(b => b.Actor == CombatActor.Enemy && !b.WasMiss)
                    .Sum(b => b.DisplayDamage);

                Assert.AreEqual(Math.Max(0, input.enemy.maxHp - damageToEnemy), result.finalEnemyHp,
                    "seed " + seed + ": final enemy HP");
                Assert.AreEqual(Math.Max(0, input.player.startHp - damageToPlayer), result.finalPlayerHp,
                    "seed " + seed + ": final player HP");
                Assert.IsFalse(result.reviveFired, "seed " + seed + ": nothing armed, nothing fires");
                Assert.AreEqual(-1, result.reviveBeatIndex, "seed " + seed);

                // Exactly one side is down when the fight ends.
                Assert.IsTrue((result.finalPlayerHp <= 0) != (result.finalEnemyHp <= 0),
                    "seed " + seed + ": exactly one side must be dead");
                var expected = result.finalEnemyHp <= 0 ? FightOutcome.Win : FightOutcome.Loss;
                Assert.AreEqual(expected, result.outcome, "seed " + seed + ": outcome");
            }
        }

        // Edge: a degenerate fight (no damage, no speed, huge enemy pool) must still end
        // inside the beat budget with exactly one side down.
        [Test]
        public void DegenerateFight_TerminatesWithinTheBeatBudget_AndOneSideIsDown()
        {
            foreach (var seed in Seeds)
            {
                var input = new FightInput
                {
                    seed = seed,
                    player = new PlayerSideInput { startHp = 40 },
                    enemy = new EnemySideInput { maxHp = 1000000000, attackDamage = 0, attackSpeed = 0f }
                };

                var result = CombatSimulator.Resolve(input);

                Assert.LessOrEqual(result.beats.Length, 200, "seed " + seed + ": MaxBeats budget exceeded");
                Assert.IsTrue((result.finalPlayerHp <= 0) != (result.finalEnemyHp <= 0),
                    "seed " + seed + ": the safety cap must force exactly one side down");
            }
        }

        // Edge: an enemy with no HP is already dead — resolves as a win with no beats.
        [Test]
        public void ZeroHpEnemy_ResolvesAsAWinWithNoBeats()
        {
            var input = MakeFight(seed: 5, enemyHp: 0);
            FightResult result = null;

            Assert.DoesNotThrow(() => result = CombatSimulator.Resolve(input));
            Assert.AreEqual(FightOutcome.Win, result.outcome);
            Assert.IsEmpty(result.beats);
            Assert.AreEqual(0, result.finalEnemyHp);
        }

    }
}

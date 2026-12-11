using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.CombatCore;
using DoomScroller.Network;
using NUnit.Framework;
using DoomScroller.Combat;
using DoomScroller.Inventory;
using DoomScroller.Progression;
using System.Linq;

namespace DoomScroller.Tests.EditMode
{
    public class ServerClientTests
    {
        class FakeStore : IServerCredentialStore
        {
            public string InstallId { get; set; }
            public string Token { get; set; }
            public string PlayerId { get; set; }
            public string Username { get; set; }
        }

        class FakeTransport : IServerTransport
        {
            public readonly List<(string url, string token)> Calls = new List<(string, string)>();
            public Func<string, string, ServerResponse> Handler;
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                Calls.Add((url, token));
                return Task.FromResult(Handler(url, token));
            }
        }

        static ServerResponse AuthOk(string player = "p1", string token = "tok", string user = "Miles") =>
            new ServerResponse(200, "{\"playerId\":\"" + player + "\",\"token\":\"" + token + "\",\"username\":\"" + user + "\"}");

        static ServerClient Make(IServerTransport t, FakeStore s) =>
            new ServerClient(t, s, "http://x/", TimeSpan.FromSeconds(1));

        [Test]
        public void Login_PostsCredentials_AndStoresTokenPlayerAndUsername_NotPassword()
        {
            var store = new FakeStore { InstallId = "install-1" };
            string method = null, url = null, body = null;
            var t = new CapturingTransport { Handler = (m, u, b) => { method = m; url = u; body = b; return AuthOk(); } };
            var c = Make(t, store);
            var r = c.LoginAsync("Miles", "hunter2hunter2").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual("POST", method);
            Assert.AreEqual("http://x/auth/login", url);
            StringAssert.Contains("\"username\":\"Miles\"", body);
            StringAssert.Contains("\"password\":\"hunter2hunter2\"", body);
            Assert.AreEqual("tok", store.Token);
            Assert.AreEqual("p1", store.PlayerId);
            Assert.AreEqual("Miles", store.Username);
            Assert.AreEqual("install-1", store.InstallId, "install id is left alone");
            Assert.IsTrue(c.IsSignedIn);
            Assert.AreEqual("p1", c.PlayerId);
            Assert.AreEqual("Miles", c.Username);
        }

        [Test]
        public void Register_PostsToRegister_AndSignsIn()
        {
            var store = new FakeStore();
            var t = new FakeTransport { Handler = (u, k) => AuthOk("p2", "t2", "Neo") };
            var r = Make(t, store).RegisterAsync("Neo", "password123").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual("p2", r.PlayerId);
            Assert.AreEqual("Neo", r.Username);
            Assert.AreEqual("http://x/auth/register", t.Calls[0].url);
            Assert.IsNull(t.Calls[0].token, "no bearer on register");
        }

        [TestCase(409, AuthError.Taken)]
        [TestCase(400, AuthError.Invalid)]
        [TestCase(401, AuthError.WrongCredentials)]
        [TestCase(429, AuthError.RateLimited)]
        [TestCase(0, AuthError.Offline)]
        [TestCase(500, AuthError.Offline)]
        public void AuthErrors_MapFromStatus_AndStoreNothing(int status, AuthError expected)
        {
            var store = new FakeStore();
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(status, null) };
            var c = Make(t, store);
            Assert.AreEqual(expected, c.LoginAsync("a", "b").Result.Error);
            Assert.AreEqual(expected, c.RegisterAsync("a", "b").Result.Error);
            Assert.IsNull(store.Token);
            Assert.IsFalse(c.IsSignedIn);
        }

        [Test]
        public void Send_AttachesStoredToken()
        {
            var store = new FakeStore { Token = "stored" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "{}") };
            var res = Make(t, store).SendAsync("GET", "/auth/me").Result;
            Assert.IsTrue(res.Ok);
            Assert.AreEqual(1, t.Calls.Count);
            Assert.AreEqual("stored", t.Calls[0].token);
            Assert.AreEqual("http://x/auth/me", t.Calls[0].url);
        }

        [Test]
        public void Send_Unauthorized_ClearsToken_RaisesLoginRequired_NoAnonymousCall_NoRetry()
        {
            var store = new FakeStore { Token = "stale", PlayerId = "p1", Username = "Miles" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(401, null) };
            var c = Make(t, store);
            int raised = 0;
            c.LoginRequired += () => raised++;
            var res = c.SendAsync("GET", "/auth/me").Result;
            Assert.AreEqual(401, res.Status);
            Assert.AreEqual(1, t.Calls.Count, "no re-sign-in, no retry");
            StringAssert.DoesNotContain("anonymous", t.Calls[0].url);
            Assert.IsNull(store.Token);
            Assert.IsFalse(c.IsSignedIn);
            Assert.IsNull(c.Username);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Send_WithNoToken_SendsNothing_AndRaisesLoginRequired()
        {
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "{}") };
            var c = Make(t, new FakeStore());
            int raised = 0;
            c.LoginRequired += () => raised++;
            var res = c.SendAsync("GET", "/profile").Result;
            Assert.AreEqual(401, res.Status);
            Assert.AreEqual(0, t.Calls.Count);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Send_NoResponse_IsStatusZero_KeepsTokenAndDoesNotRaiseLoginRequired()
        {
            var store = new FakeStore { Token = "stored" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(0, null) };
            var c = Make(t, store);
            bool raised = false;
            c.LoginRequired += () => raised = true;
            Assert.AreEqual(0, c.SendAsync("GET", "/auth/me").Result.Status);
            Assert.AreEqual("stored", store.Token);
            Assert.IsFalse(raised);
        }

        [Test]
        public void Logout_ClearsTokenPlayerAndUsername_KeepsInstallId()
        {
            var store = new FakeStore { InstallId = "i", Token = "t", PlayerId = "p", Username = "u" };
            var c = Make(new FakeTransport(), store);
            c.Logout();
            Assert.IsNull(store.Token);
            Assert.IsNull(store.PlayerId);
            Assert.IsNull(store.Username);
            Assert.AreEqual("i", store.InstallId);
            Assert.IsFalse(c.IsSignedIn);
            Assert.IsNull(c.PlayerId);
        }

        class BodyCapturingTransport : IServerTransport
        {
            readonly Action<string> onBody;
            readonly Func<string, string, ServerResponse> handler;
            public BodyCapturingTransport(Action<string> onBody, Func<string, string, ServerResponse> handler)
            {
                this.onBody = onBody;
                this.handler = handler;
            }
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                onBody(body);
                return Task.FromResult(handler(url, token));
            }
        }

        [Test]
        public void LoadProfile_ParsesEnvelope_AndNewMarker()
        {
            var store = new FakeStore { Token = "t" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200,
                "{\"isNew\":false,\"revision\":4,\"serverTimeUtc\":\"2026-11-13T12:00:00Z\",\"profile\":\"{\\\"gold\\\":5}\"}") };
            var r = Make(t, store).LoadProfileAsync().Result;
            Assert.IsTrue(r.Ok);
            Assert.IsFalse(r.IsNew);
            Assert.AreEqual(4, r.Revision);
            Assert.AreEqual("{\"gold\":5}", r.Json);
            Assert.AreEqual("2026-11-13T12:00:00Z", r.ServerTimeUtc);
            Assert.AreEqual("http://x/profile", t.Calls[0].url);

            t.Handler = (u, k) => new ServerResponse(200, "{\"isNew\":true,\"revision\":0,\"serverTimeUtc\":\"x\",\"profile\":null}");
            var n = Make(t, store).LoadProfileAsync().Result;
            Assert.IsTrue(n.IsNew);
            Assert.IsNull(n.Json);
        }

        [Test]
        public void SaveProfile_SendsRevisionAndBody_AndReportsConflict()
        {
            var store = new FakeStore { Token = "t" };
            string sentMethod = null, sentBody = null;
            var t = new CapturingTransport { Handler = (m, u, b) => { sentMethod = m; sentBody = b; return new ServerResponse(409, "{\"error\":\"Stale revision.\",\"revision\":7}"); } };
            var r = Make(t, store).SaveProfileAsync("{\"gold\":1}", 3).Result;
            Assert.AreEqual("PUT", sentMethod);
            Assert.AreEqual("{\"gold\":1}", sentBody);
            Assert.AreEqual("http://x/profile?revision=3", t.LastUrl);
            Assert.IsTrue(r.Conflict);
            Assert.AreEqual(7, r.Revision);
        }

        const string FightBody = "{\"hasPending\":true,\"fightId\":\"f1\",\"encounterId\":\"Enemy_X\",\"seed\":42,\"reviveFired\":true,\"revision\":5," +
            "\"serverTimeUtc\":\"t\",\"result\":{\"outcome\":1,\"beats\":[{\"Actor\":0,\"IsRanged\":false,\"WasMiss\":false,\"DisplayDamage\":9,\"AbilityName\":null,\"IsDotTick\":false}]," +
            "\"reviveFired\":true,\"reviveBeatIndex\":0,\"finalPlayerHp\":0,\"finalEnemyHp\":3}}";

        [Test]
        public void CommitFight_PostsIdEncounterAndFlag_AndParsesResult()
        {
            var store = new FakeStore { Token = "t" };
            string sentMethod = null, sentBody = null;
            var t = new CapturingTransport { Handler = (m, u, b) => { sentMethod = m; sentBody = b; return new ServerResponse(200, FightBody); } };
            var r = Make(t, store).CommitFightAsync("f1", "Enemy_X", true).Result;
            Assert.AreEqual("POST", sentMethod);
            Assert.AreEqual("http://x/fights", t.LastUrl);
            StringAssert.Contains("\"fightId\":\"f1\"", sentBody);
            StringAssert.Contains("\"encounterId\":\"Enemy_X\"", sentBody);
            StringAssert.Contains("\"reviveArmed\":true", sentBody);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(5, r.Revision);
            Assert.AreEqual(42, r.Seed);
            Assert.IsTrue(r.ReviveFired);
            Assert.AreEqual(FightOutcome.Loss, r.Result.outcome);
            Assert.AreEqual(1, r.Result.beats.Length);
            Assert.AreEqual(9, r.Result.beats[0].DisplayDamage);
            Assert.AreEqual(3, r.Result.finalEnemyHp);
        }

        [Test]
        public void GetPendingFight_ParsesPending_AndEmpty()
        {
            var store = new FakeStore { Token = "t" };
            var t = new CapturingTransport { Handler = (m, u, b) => new ServerResponse(200, FightBody) };
            var r = Make(t, store).GetPendingFightAsync().Result;
            Assert.AreEqual("http://x/fights/pending", t.LastUrl);
            Assert.IsTrue(r.HasPending);
            Assert.AreEqual("f1", r.FightId);
            Assert.AreEqual("Enemy_X", r.EncounterId);
            Assert.AreEqual(1, r.Result.beats.Length);

            var empty = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "{\"hasPending\":false}") };
            var e = Make(empty, store).GetPendingFightAsync().Result;
            Assert.IsTrue(e.Ok);
            Assert.IsFalse(e.HasPending);
            Assert.IsNull(e.Result);
        }

        [Test]
        public void AcknowledgeFight_PostsToAckPath()
        {
            var t = new CapturingTransport { Handler = (m, u, b) => new ServerResponse(204, "") };
            Assert.IsTrue(Make(t, new FakeStore { Token = "t" }).AcknowledgeFightAsync("f1").Result);
            Assert.AreEqual("http://x/fights/f1/ack", t.LastUrl);
        }

        class CapturingTransport : IServerTransport
        {
            public Func<string, string, string, ServerResponse> Handler;
            public string LastUrl;
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                LastUrl = url;
                return Task.FromResult(Handler(method, url, body));
            }
        }
    }

    // Acceptance coverage for 016 on the Unity side: the CommitFight/GetPendingFight client
    // surface beyond the happy path, the shared LoadoutMapper against FightInputBuilder (the
    // server builds FightInput through the mapper), Revive firing rules in CombatCore, and
    // the defeat max-HP rule the server mirrors from PlayerHealth.
    public class FightResolutionMoreTests
    {
        static readonly ItemData[] NoItems = new ItemData[0];

        class FakeStore : IServerCredentialStore
        {
            public string InstallId { get; set; }
            public string Token { get; set; }
            public string PlayerId { get; set; }
            public string Username { get; set; }
        }

        class FakeTransport : IServerTransport
        {
            public readonly List<string> Urls = new List<string>();
            public readonly List<string> Bodies = new List<string>();
            public Func<string, string, string, string, ServerResponse> Handler;
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                Urls.Add(url);
                Bodies.Add(body);
                return Task.FromResult(Handler(method, url, body, token));
            }
        }

        static ServerClient Make(IServerTransport t, FakeStore s) =>
            new ServerClient(t, s, "http://x/", TimeSpan.FromSeconds(1));

        // ---- Client surface ----

        [Test]
        public void CommitFight_Conflict409_IsNotOk_CarriesError_AndNoResult()
        {
            var t = new FakeTransport
            {
                Handler = (m, u, b, k) => new ServerResponse(409, "{\"error\":\"Profile changed during the fight; retry.\",\"serverTimeUtc\":\"t\"}")
            };
            var r = Make(t, new FakeStore { Token = "t" }).CommitFightAsync("f1", "Enemy_X", false).Result;
            Assert.AreEqual(409, r.Status);
            Assert.IsFalse(r.Ok);
            Assert.IsFalse(r.HasPending);
            Assert.IsNull(r.Result);
            Assert.AreEqual("Profile changed during the fight; retry.", r.Error);
        }

        [Test]
        public void AcknowledgeFight_EscapesFightIdInPath()
        {
            var t = new FakeTransport { Handler = (m, u, b, k) => new ServerResponse(204, "") };
            Assert.IsTrue(Make(t, new FakeStore { Token = "t" }).AcknowledgeFightAsync("a/b c").Result);
            Assert.AreEqual("http://x/fights/a%2Fb%20c/ack", t.Urls[0]);
        }

        // A transport-less interface implementer that only supplies the required members must
        // get the safe defaults: no fight, no ack, never a fake success.
        class BareClient : IServerClient
        {
            public bool IsSignedIn => false;
            public string PlayerId => null;
            public Task<ServerResponse> SendAsync(string method, string path, string jsonBody = null) =>
                Task.FromResult(new ServerResponse(0, null));
            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(new ProfileResponse(0, false, null, 0, null));
            public Task<ProfileResponse> SaveProfileAsync(string saveJson, int baseRevision) =>
                Task.FromResult(new ProfileResponse(0, false, null, 0, null));
        }

        // ---- Shared item mapping: LoadoutMapper (server path) must equal FightInputBuilder (client path) ----

        static ScalingInput[] ToScaling(ItemData item) =>
            (item.attributeScalingEntries ?? new AttributeScaling[0])
                .Select(e => new ScalingInput { attribute = (int)e.attribute, coefficient = e.coefficient }).ToArray();

        static EffectInput[] ToEffects(StatusEffectData[] effects) =>
            (effects ?? new StatusEffectData[0]).Select(e => new EffectInput
            {
                effectType = e.effectType, magnitude = e.magnitude, durationSeconds = e.durationSeconds,
                tickIntervalSeconds = e.tickIntervalSeconds
            }).ToArray();

        // What the server stores per item in the profile snapshot, expressed as LoadoutItem.
        static LoadoutItem ToLoadoutItem(ItemData item) => new LoadoutItem
        {
            slot = (int)item.slotType,
            category = (int)item.category,
            powerValue = item.powerValue,
            attackSpeed = item.attackSpeed,
            isRanged = item.isRanged,
            damageType = (int)item.damageType,
            scaling = ToScaling(item),
            abilities = (item.abilities ?? new WeaponAbilityData[0]).Select(a => new LoadoutAbility
            {
                name = a.abilityName, powerBonus = a.powerBonus, cooldownSeconds = a.cooldownSeconds,
                onCastEffects = ToEffects(a.onCastEffects)
            }).ToArray(),
            passives = (item.passiveEffects ?? new StatusEffectData[0]).Select(p => new PassiveInput
            {
                effectType = p.effectType, magnitude = p.magnitude, tickIntervalSeconds = p.tickIntervalSeconds,
                scalesWithAttribute = p.scalesWithAttribute, scalingAttribute = (int)p.scalingAttribute,
                scalingCoefficient = p.scalingCoefficient
            }).ToArray()
        };

        static ItemData[] EquippedSet()
        {
            var ability = new WeaponAbilityData
            {
                abilityName = "Cleave", powerBonus = 3, cooldownSeconds = 2f,
                onCastEffects = new[] { new StatusEffectData { effectType = StatusEffectType.DamageOverTime, magnitude = 2f, durationSeconds = 4f, tickIntervalSeconds = 1f } }
            };
            var main = TestFixtures.MakeWeapon(power: 8, attackSpeed: 1.5f, damageType: DamageType.Arcane,
                slot: EquipmentSlotType.RightHand, abilities: new[] { ability },
                scaling: new[] { new AttributeScaling { attribute = PlayerAttribute.Spirit, coefficient = 0.5f } },
                passives: new[] { new StatusEffectData { effectType = StatusEffectType.EmpowerDamage, magnitude = 0.2f } });
            var off = TestFixtures.MakeWeapon(power: 4, attackSpeed: 1f, damageType: DamageType.Blunt,
                slot: EquipmentSlotType.LeftHand, isTwoHanded: false);
            var chest = TestFixtures.MakeGear(ItemCategory.Armor, EquipmentSlotType.Chest, power: 4);
            var talisman = TestFixtures.MakeGear(ItemCategory.Talisman, EquipmentSlotType.Talisman1, power: 2,
                passives: new[] { new StatusEffectData { effectType = StatusEffectType.ArmorUp, magnitude = 1f } });
            return new[] { main, off, chest, talisman };
        }

        static void AssertPlayersEqual(PlayerSideInput expected, PlayerSideInput actual)
        {
            Assert.AreEqual(expected.startHp, actual.startHp, "startHp");
            Assert.AreEqual(expected.defense, actual.defense, "defense");
            CollectionAssert.AreEqual(expected.attributes, actual.attributes, "attributes");

            Assert.AreEqual(expected.weapons.Length, actual.weapons.Length, "weapon count");
            for (var i = 0; i < expected.weapons.Length; i++)
            {
                var e = expected.weapons[i];
                var a = actual.weapons[i];
                Assert.AreEqual(e.power, a.power, $"weapon[{i}].power");
                Assert.AreEqual(e.attackSpeed, a.attackSpeed, $"weapon[{i}].attackSpeed");
                Assert.AreEqual(e.isRanged, a.isRanged, $"weapon[{i}].isRanged");
                Assert.AreEqual(e.damageType, a.damageType, $"weapon[{i}].damageType");
                Assert.AreEqual(e.scaling.Length, a.scaling.Length, $"weapon[{i}].scaling count");
                for (var s = 0; s < e.scaling.Length; s++)
                {
                    Assert.AreEqual(e.scaling[s].attribute, a.scaling[s].attribute);
                    Assert.AreEqual(e.scaling[s].coefficient, a.scaling[s].coefficient);
                }
            }

            Assert.AreEqual(expected.abilities.Length, actual.abilities.Length, "ability count");
            for (var i = 0; i < expected.abilities.Length; i++)
            {
                var e = expected.abilities[i];
                var a = actual.abilities[i];
                Assert.AreEqual(e.name, a.name, "ability name");
                Assert.AreEqual(e.weaponIndex, a.weaponIndex, "ability weaponIndex");
                Assert.AreEqual(e.powerBonus, a.powerBonus, "ability powerBonus");
                Assert.AreEqual(e.cooldownSeconds, a.cooldownSeconds, "ability cooldown");
                Assert.AreEqual(e.onCastEffects.Length, a.onCastEffects.Length, "ability effects count");
                for (var k = 0; k < e.onCastEffects.Length; k++)
                {
                    Assert.AreEqual(e.onCastEffects[k].effectType, a.onCastEffects[k].effectType);
                    Assert.AreEqual(e.onCastEffects[k].magnitude, a.onCastEffects[k].magnitude);
                    Assert.AreEqual(e.onCastEffects[k].durationSeconds, a.onCastEffects[k].durationSeconds);
                    Assert.AreEqual(e.onCastEffects[k].tickIntervalSeconds, a.onCastEffects[k].tickIntervalSeconds);
                }
            }

            Assert.AreEqual(expected.passives.Length, actual.passives.Length, "passive count");
            for (var i = 0; i < expected.passives.Length; i++)
            {
                var e = expected.passives[i];
                var a = actual.passives[i];
                Assert.AreEqual(e.effectType, a.effectType, "passive effectType");
                Assert.AreEqual(e.magnitude, a.magnitude, "passive magnitude");
                Assert.AreEqual(e.tickIntervalSeconds, a.tickIntervalSeconds, "passive tick");
                Assert.AreEqual(e.scalesWithAttribute, a.scalesWithAttribute, "passive scales");
                Assert.AreEqual(e.scalingAttribute, a.scalingAttribute, "passive scalingAttribute");
                Assert.AreEqual(e.scalingCoefficient, a.scalingCoefficient, "passive scalingCoefficient");
            }
        }

        [Test]
        public void LoadoutMapper_MatchesFightInputBuilder_ForTheSameEquipment()
        {
            var items = EquippedSet();
            var loadout = TestFixtures.MakeLoadout(items);
            var attributes = new PlayerAttributes();
            var attrValues = new[]
            {
                attributes.Get(PlayerAttribute.Constitution), attributes.Get(PlayerAttribute.Agility),
                attributes.Get(PlayerAttribute.Spirit), attributes.Get(PlayerAttribute.Expertise)
            };

            var fromBuilder = FightInputBuilder.BuildPlayer(loadout, attributes, 60);
            var fromMapper = LoadoutMapper.BuildPlayer(items.Select(ToLoadoutItem), attrValues, 60);

            AssertPlayersEqual(fromBuilder, fromMapper);
            Assert.AreEqual(4 + 2, fromMapper.defense, "chest 4 + talisman 2 (weapons never count as defense)");
            Assert.AreEqual(2, fromMapper.weapons.Length);
            Assert.AreEqual(1, fromMapper.abilities[0].weaponIndex, "hand weapons index LeftHand first, so the right-hand weapon is 1");
        }

        [Test]
        public void LoadoutMapper_SameFight_ResolvesIdenticallyToBuilderPath()
        {
            var items = EquippedSet();
            var loadout = TestFixtures.MakeLoadout(items);
            var attributes = new PlayerAttributes();
            var attrValues = new[] { attributes.Get(PlayerAttribute.Constitution), attributes.Get(PlayerAttribute.Agility),
                attributes.Get(PlayerAttribute.Spirit), attributes.Get(PlayerAttribute.Expertise) };
            var enemy = new EnemySideInput { maxHp = 120, attackDamage = 7, attackSpeed = 0.9f, canAttack = true };

            var clientInput = new FightInput
            {
                player = FightInputBuilder.BuildPlayer(loadout, attributes, 60),
                enemy = enemy,
                seed = 20261115
            };
            var serverInput = new FightInput
            {
                player = LoadoutMapper.BuildPlayer(items.Select(ToLoadoutItem), attrValues, 60),
                enemy = enemy,
                seed = 20261115
            };

            var a = CombatSimulator.Resolve(clientInput);
            var b = CombatSimulator.Resolve(serverInput);
            Assert.AreEqual(a.outcome, b.outcome);
            Assert.AreEqual(a.finalPlayerHp, b.finalPlayerHp);
            Assert.AreEqual(a.finalEnemyHp, b.finalEnemyHp);
            Assert.AreEqual(a.beats.Length, b.beats.Length);
            for (var i = 0; i < a.beats.Length; i++)
            {
                Assert.AreEqual(a.beats[i].DisplayDamage, b.beats[i].DisplayDamage, $"beat {i} damage");
                Assert.AreEqual(a.beats[i].WasMiss, b.beats[i].WasMiss, $"beat {i} miss");
                Assert.AreEqual(a.beats[i].AbilityName, b.beats[i].AbilityName, $"beat {i} ability");
            }
        }

        // ---- Revive firing rules (the server consumes a Revive only when CombatCore reports it fired) ----

        // ---- Defeat max-HP rule (the server applies the same rule to the stored profile) ----

    }
}

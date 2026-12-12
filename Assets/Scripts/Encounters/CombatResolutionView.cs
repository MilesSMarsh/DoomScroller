using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using DoomScroller.Combat;
using DoomScroller.CombatCore;
using DoomScroller.Feed;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.Progression;
using DoomScroller.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DoomScroller.Encounters
{
    // Reveals a fight as an animated beat-by-beat sequence (CombatPlaybackView), then a
    // clear win/lose outcome. The fight is its own ephemeral CombatSimulator instance —
    // it never touches the persistent PlayerHealth; only a defeat (including leaving
    // early) costs anything, via PlayerHealth.ApplyDefeatPenalty.
    //
    // A win pages sideways into a second page (mirroring DungeonView's horizontal
    // swipe-to-page mechanic) holding a RewardChestView — the footer Leave button is
    // hidden the instant a fight is won, so opening that chest is the only way back to
    // the feed. A loss (or leaving mid-fight) has nothing to claim, so the footer button
    // keeps working immediately, exactly as before, and page 2 is unreachable.
    public class CombatResolutionView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float SnapSpeed = 12f;
        private const float SnapThreshold = 0.5f;
        private const float HorizontalSwipeThreshold = 80f;
        private const float AxisLockThreshold = 12f;

        public event Action ReturnToFeedRequested;
        public event Action<EncounterData> EncounterWon;
        public event Action<EncounterData> EncounterLost;

        private CombatPlaybackView _playback;
        private Text _outcomeText;
        private Text _rewardText;
        private Text _hintText;
        private RewardChestView _rewardChest;
        private GameObject _leaveButtonGo;
        private Coroutine _revealCoroutine;
        private EncounterData _data;
        private PlayerHealth _health;

        // Set by EncounterFlowController. Enemy/Ambush fights commit through the server
        // when present; without it (or for Treasure) the fight resolves on the device.
        private ServerFightService _fights;
        private ProfileController _profile;
        // Boss fight presentation (061): boss HP before the fight, the resolved result for the summary,
        // and the next region's name when this fight can unlock it for the first time.
        private int _bossStartHp;
        private FightResult _lastResult;
        private RegionDefinition _unlockRegion;
        private bool _serverFight;
        private bool _serverFailed;
        private bool _reconnected;
        private PlayerAttributes _attributes;
        private GameSettings _settings;

        private RectTransform _viewport;
        private RectTransform _content;
        private LayoutElement _fightPageLayout;
        private LayoutElement _rewardPageLayout;
        private float _pageWidth;
        private int _currentPage;
        // 0 normally; pinned to 1 for a Treasure card (see Show()) so there's nothing
        // to swipe back into — the chest is page 1 for those, full stop.
        private int _minPage;
        private bool _canReachRewardPage;

        private Vector2 _dragStart;
        private bool? _dragIsHorizontal;
        private bool _isSnapping;
        private float _targetX;

        public static CombatResolutionView Create(Transform parent)
        {
            var go = new GameObject("CombatResolution", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var background = go.AddComponent<Image>();
            background.color = UiKit.Theme.combatBackground;

            var layoutGroup = go.AddComponent<VerticalLayoutGroup>();
            // No horizontal padding here — that belongs on ContentArea below, so the
            // Leave button (a direct sibling of it) still spans full width flush to the
            // edges, matching every other button in this project.
            layoutGroup.padding = new RectOffset(0, 0, NavBarController.Height, 0);
            layoutGroup.spacing = 0;
            layoutGroup.childAlignment = TextAnchor.UpperCenter;
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = false;
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;

            var view = go.AddComponent<CombatResolutionView>();

            var pagerAreaGo = new GameObject("PagerArea", typeof(RectTransform));
            pagerAreaGo.transform.SetParent(rect, false);
            var pagerAreaLayout = pagerAreaGo.AddComponent<LayoutElement>();
            pagerAreaLayout.minHeight = 0;
            pagerAreaLayout.preferredHeight = 0;
            pagerAreaLayout.flexibleHeight = 1;

            var viewportGo = new GameObject("Viewport", typeof(RectTransform));
            var viewportRect = (RectTransform)viewportGo.transform;
            viewportRect.SetParent(pagerAreaGo.transform, false);
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportGo.AddComponent<RectMask2D>();
            view._viewport = viewportRect;

            var contentGo = new GameObject("Content", typeof(RectTransform));
            var contentRect = (RectTransform)contentGo.transform;
            contentRect.SetParent(viewportRect, false);
            contentRect.anchorMin = new Vector2(0, 0);
            contentRect.anchorMax = new Vector2(0, 1);
            contentRect.pivot = new Vector2(0, 0.5f);
            contentRect.sizeDelta = Vector2.zero;
            view._content = contentRect;

            var contentLayout = contentGo.AddComponent<HorizontalLayoutGroup>();
            contentLayout.spacing = 0;
            contentLayout.childForceExpandWidth = false;
            contentLayout.childForceExpandHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;

            var contentFitter = contentGo.AddComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Page 0 — outcome/reward-on-loss text sit at the top so they stay visible
            // above the fight itself; a flexible spacer on each side of
            // CombatPlaybackView centers it in the remaining space instead of it
            // sitting right under the text or hugging the very bottom of the screen.
            var contentAreaGo = new GameObject("FightPage", typeof(RectTransform));
            contentAreaGo.transform.SetParent(contentRect, false);
            var contentAreaPageLayout = contentAreaGo.AddComponent<LayoutElement>();
            contentAreaPageLayout.flexibleWidth = 0;
            contentAreaPageLayout.flexibleHeight = 1;
            view._fightPageLayout = contentAreaPageLayout;

            var contentAreaGroup = contentAreaGo.AddComponent<VerticalLayoutGroup>();
            contentAreaGroup.padding = new RectOffset(48, 48, 0, 24);
            contentAreaGroup.spacing = 0;
            contentAreaGroup.childAlignment = TextAnchor.UpperCenter;
            contentAreaGroup.childForceExpandWidth = true;
            contentAreaGroup.childForceExpandHeight = false;
            contentAreaGroup.childControlWidth = true;
            contentAreaGroup.childControlHeight = true;

            view._outcomeText = CreateLabel(contentAreaGo.transform, "Outcome", 64, FontStyle.Bold, 90);
            // Tall enough for a 2-line defeat string (message + HP note).
            view._rewardText = CreateLabel(contentAreaGo.transform, "Reward", 34, FontStyle.Italic, 150);
            view._hintText = CreateLabel(contentAreaGo.transform, "SwipeHint", 30, FontStyle.Bold, 60);
            view._hintText.color = UiKit.Theme.hintText;
            view._hintText.text = "◂ Swipe left for your reward";
            view._hintText.gameObject.SetActive(false);

            CreateSpacer(contentAreaGo.transform);

            // Only shown for actual fights (Enemy type) — Treasure never fights, per
            // CombatResolver.CreateSimulator returning null for it.
            view._playback = CombatPlaybackView.Create(contentAreaGo.transform, rect);

            CreateSpacer(contentAreaGo.transform);

            // Page 1 — the reward chest. Owns its own Return-to-Feed button (see
            // RewardChestView) since the footer one below is hidden on a win.
            var rewardPageGo = new GameObject("RewardPage", typeof(RectTransform));
            rewardPageGo.transform.SetParent(contentRect, false);
            var rewardPageLayout = rewardPageGo.AddComponent<LayoutElement>();
            rewardPageLayout.flexibleWidth = 0;
            rewardPageLayout.flexibleHeight = 1;
            view._rewardPageLayout = rewardPageLayout;

            view._rewardChest = RewardChestView.Create(rewardPageGo.transform);
            view._rewardChest.ReturnRequested += () => view.ReturnToFeedRequested?.Invoke();

            view._leaveButtonGo = CreateButton(rect, "LeaveButton", "Leave", () => view.OnLeaveClicked());

            go.SetActive(false);
            return view;
        }

        // A fight that cannot continue (boss rejected by the server); shown over the feed.
        public event Action<string> ErrorRaised;

        public void BindServer(ServerFightService fights, ProfileController profile)
        {
            _fights = fights;
            _profile = profile;
            profile.Loaded += () => _reconnected = true;
        }

        public void Show(EncounterData data, PlayerLoadout loadout, PlayerProgression progression, PlayerHealth health,
            PlayerAttributes attributes, GameSettings settings, PlayerWallet wallet)
        {
            Begin(data, loadout, progression, health, attributes, settings, wallet, null);
        }

        // Replays a fight the server committed in an earlier session (not yet acknowledged).
        public void ShowPending(EncounterData data, FightResponse pending, PlayerLoadout loadout, PlayerProgression progression,
            PlayerHealth health, PlayerAttributes attributes, GameSettings settings, PlayerWallet wallet)
        {
            Begin(data, loadout, progression, health, attributes, settings, wallet, pending);
        }

        private void Begin(EncounterData data, PlayerLoadout loadout, PlayerProgression progression, PlayerHealth health,
            PlayerAttributes attributes, GameSettings settings, PlayerWallet wallet, FightResponse? pending)
        {
            gameObject.SetActive(true);
            _data = data;
            _health = health;
            _attributes = attributes;
            _settings = settings;

            // Ambush is combat-wise identical to Enemy (see EncounterType.Ambush) — both
            // get the full animated beat-by-beat playback, only Treasure/other non-combat
            // types reveal straight to an outcome with no fight to show.
            var isFight = data.type == EncounterType.Enemy || data.type == EncounterType.Ambush || data.type == EncounterType.Boss;
            // A boss fights from its remaining HP (regen estimated locally, the server decides).
            var enemyStartHp = data.type == EncounterType.Boss && _profile != null ? _profile.Bosses.CurrentHp(data) : 0;
            if (pending.HasValue && pending.Value.HasBoss)
            {
                enemyStartHp = pending.Value.BossHpBefore;
            }
            _playback.gameObject.SetActive(isFight);
            _bossStartHp = enemyStartHp;
            _lastResult = null;
            _unlockRegion = null;
            if (data.type == EncounterType.Boss && _profile != null)
            {
                var next = BossText.NextRegion(data, _profile.Regions.Catalog);
                _unlockRegion = next != null && !_profile.Regions.IsUnlocked(next.regionId) ? next : null;
            }

            // Always enter at full of whatever CurrentMaxHealth currently is — the
            // fight is a separate instance from here on; PlayerHealth isn't touched
            // again until it's over (see RevealSequence/OnLeaveClicked).
            _serverFight = isFight && _fights != null;
            _serverFailed = false;
            CombatResolver.ResolvedFight fight = null;
            ServerFightAttempt attempt = null;
            if (_serverFight)
            {
                // The seed is the server's; this input only supplies the replay's HP numbers.
                var input = FightInputBuilder.ForEncounter(loadout, attributes, settings, data, health.CurrentMaxHealth, 0, enemyStartHp);
                var startHp = pending.HasValue ? ServerFightService.RecoveredStartHp(health, pending.Value.Result) : health.CurrentMaxHealth;
                var revivePercent = input.reviveArmed ? input.revivePercent : ServerFightService.AssumedRevivePercent;
                attempt = pending.HasValue
                    ? new ServerFightAttempt { FightId = pending.Value.FightId, EncounterId = data.Id }
                    : _fights.Begin(data.Id, startHp, 0, 0, ServerFightService.CountRevivePotions(loadout));
                attempt.StartHp = startHp;
                attempt.EnemyMaxHp = input.enemy.maxHp;
                attempt.EnemyStartHp = enemyStartHp;
                attempt.ReviveHp = FightReplay.ReviveHp(startHp, revivePercent);
            }
            else
            {
                fight = CombatResolver.ResolveEncounter(loadout, attributes, settings, data, health.CurrentMaxHealth, null, enemyStartHp);
                _lastResult = fight?.Result;
                RecordLocalBoss(fight);
            }

            _outcomeText.text = "";
            // A boss opens with its own line before the replay starts.
            _rewardText.text = data.type == EncounterType.Boss ? BossText.FightIntro(data) : "";
            _hintText.gameObject.SetActive(false);
            // No voluntary way out of an ambush — it has to actually resolve to a win or
            // a loss, not just an early self-inflicted one (see OnLeaveClicked).
            _leaveButtonGo.SetActive(data.type != EncounterType.Ambush && !_serverFight);

            // Reset the pager to the fight page and re-lock the reward page — a fresh
            // Show() reuses this same instance (see EncounterFlowController.Awake). A
            // Treasure card has no fight worth swiping to/from at all, so it starts
            // pinned straight on the reward page instead — see _minPage below.
            var isTreasure = data.type == EncounterType.Treasure;
            _canReachRewardPage = false;
            _minPage = isTreasure ? 1 : 0;
            _currentPage = isTreasure ? 1 : 0;
            _isSnapping = false;
            Canvas.ForceUpdateCanvases();
            _pageWidth = _viewport.rect.width;
            _fightPageLayout.minWidth = _pageWidth;
            _fightPageLayout.preferredWidth = _pageWidth;
            _rewardPageLayout.minWidth = _pageWidth;
            _rewardPageLayout.preferredWidth = _pageWidth;
            Canvas.ForceUpdateCanvases();
            _content.anchoredPosition = new Vector2(isTreasure ? -_pageWidth : 0f, 0f);

            if (_revealCoroutine != null)
            {
                StopCoroutine(_revealCoroutine);
            }

            var play = _serverFight ? ServerPlayFight(attempt, pending, loadout) : PlayFight(fight, loadout);
            _revealCoroutine = StartCoroutine(RevealSequence(play, data.baseXpReward, loadout, progression, settings, wallet));
        }

        public void Hide()
        {
            if (_revealCoroutine != null)
            {
                StopCoroutine(_revealCoroutine);
                _revealCoroutine = null;
            }

            gameObject.SetActive(false);
        }

        // Leaving before the fight has finished counts as a loss — same max-HP penalty
        // as actually losing, not a free way to walk away from a bad matchup mid-fight.
        // _revealCoroutine is non-null for exactly that window (set in Show, cleared the
        // instant RevealSequence reaches its own Won/Lost below), so its presence alone
        // tells us whether this is an early leave. Once a fight is won this button is
        // hidden (see RevealSequence), so it's otherwise only ever reachable pre-resolution
        // or after a loss — both of which return immediately, nothing to claim.
        private void OnLeaveClicked()
        {
            if (_revealCoroutine != null)
            {
                StopCoroutine(_revealCoroutine);
                _revealCoroutine = null;
                if (!_serverFight)
                {
                    _health.ApplyDefeatPenalty();
                }
                EncounterLost?.Invoke(_data);
            }

            ReturnToFeedRequested?.Invoke();
        }

        // Boss only: the victory/defeat line, damage dealt and boss HP left. Empty for other fights.
        private string BossSummary(bool won)
        {
            if (_data.type != EncounterType.Boss)
            {
                return "";
            }

            var line = BossText.FightOutcomeLine(_data, won);
            var damage = _lastResult != null ? BossText.DamageSummary(_bossStartHp, _lastResult.finalEnemyHp, _data.enemyHealth) : "";
            return line.Length > 0 && damage.Length > 0 ? line + "\n" + damage : line + damage;
        }

        private IEnumerator PlayFight(CombatResolver.ResolvedFight fight, PlayerLoadout loadout)
        {
            if (fight == null)
            {
                return _playback.Play(null, 0, 0, 0, loadout, _data.foregroundArt, _data.cardColor);
            }

            var startHp = fight.Input.player.startHp;
            return _playback.Play(fight.Result, startHp, fight.Input.enemy.maxHp,
                FightReplay.ReviveHp(startHp, fight.Input.revivePercent), loadout, _data.foregroundArt, _data.cardColor,
                enemyStartHp: fight.Input.enemy.startHp);
        }

        // Offline build: a device-resolved boss fight updates the boss HP kept in the local
        // profile, with the server's rules (BossProgress.RecordLocal).
        private void RecordLocalBoss(CombatResolver.ResolvedFight fight)
        {
            if (fight == null || _data.type != EncounterType.Boss || _profile == null)
            {
                return;
            }

            var gateId = _profile.Regions.Catalog.FindByBoss(_data.Id)?.gate?.Id;
            var won = fight.Result.outcome == FightOutcome.Win;
            _profile.Bosses.RecordLocal(_data, gateId, won, fight.Result.finalEnemyHp);
            if (won)
            {
                _profile.Regions.UnlockGateTarget(_profile.Regions.Catalog.FindByBoss(_data.Id)?.gate);
            }
        }

        private static IEnumerator WaitFor(Task task)
        {
            while (!task.IsCompleted)
            {
                yield return null;
            }
        }

        // Commit (or take the already-committed pending fight), apply the server's profile
        // changes, replay the result, then acknowledge it. A failed commit shows 014's screen
        // and, once the player is reconnected, resends the same fight id.
        private IEnumerator ServerPlayFight(ServerFightAttempt attempt, FightResponse? pending, PlayerLoadout loadout)
        {
            _outcomeText.text = "";
            var accountGuard = new FightAccountGuard(ServerSession.Client?.PlayerId);
            FightResponse response;
            if (pending.HasValue)
            {
                response = pending.Value;
                _fights.MarkAlreadyApplied(attempt.FightId);
                ServerFightService.ApplyUnlockedRegions(response, _profile?.Regions);
                if (response.HasBoss && response.GateOpened && _profile != null)
                {
                    // Recovered boss fight that opened the gate: queue the gate card again.
                    _profile.Bosses.NotifyGateOpened(_profile.Regions.Catalog.FindByBoss(_data.Id)?.gate?.Id);
                }
            }
            else
            {
                while (true)
                {
                    var commit = _fights.CommitAsync(attempt);
                    yield return WaitFor(commit);
                    response = commit.Result;
                    if (response.Ok && response.Result != null)
                    {
                        break;
                    }

                    if (response.Status == 400)
                    {
                        // A boss never falls back to the device online: the server owns its HP.
                        if (_data.type == EncounterType.Boss && ServerSession.Client?.IsOffline != true)
                        {
                            Debug.LogWarning("[ServerFight] Boss fight rejected: " + response.Error);
                            _serverFailed = true;
                            ErrorRaised?.Invoke(string.IsNullOrEmpty(response.Error) ? "The boss fight was rejected." : response.Error);
                            yield break;
                        }

                        // The server can't resolve this card (not in its catalog yet, or a type
                        // it doesn't handle): fall back to a device-resolved fight so the card
                        // still plays, with the usual local defeat penalty.
                        Debug.LogWarning("[ServerFight] Commit rejected, resolving on device: " + response.Error);
                        _serverFight = false;
                        _leaveButtonGo.SetActive(_data.type != EncounterType.Ambush);
                        var local = CombatResolver.ResolveEncounter(loadout, _attributes, _settings, _data, _health.CurrentMaxHealth,
                            null, attempt.EnemyStartHp);
                        _lastResult = local?.Result;
                        RecordLocalBoss(local);
                        yield return StartCoroutine(PlayFight(local, loadout));
                        yield break;
                    }

                    _reconnected = false;
                    _profile.ReportConnectionLost();
                    while (!_reconnected)
                    {
                        yield return null;
                    }

                    if (!accountGuard.ShouldResume(ServerSession.Client?.PlayerId))
                    {
                        // Logged in as someone else: this fight id is the old account's. Drop it.
                        _serverFailed = true;
                        yield break;
                    }
                }

                _fights.ApplyCommitted(attempt, response, _health, loadout, _profile?.Bosses, _profile?.Regions);
            }

            _lastResult = response.Result;
            yield return StartCoroutine(_playback.Play(response.Result, attempt.StartHp, attempt.EnemyMaxHp, attempt.ReviveHp,
                loadout, _data.foregroundArt, _data.cardColor, consumeRevive: false, enemyStartHp: attempt.EnemyStartHp));

            // Fire and forget: if it fails the fight just replays once more next launch.
            _ = _fights.AcknowledgeAsync(attempt.FightId);
        }

        private IEnumerator RevealSequence(IEnumerator play, int xpReward, PlayerLoadout loadout,
            PlayerProgression progression, GameSettings settings, PlayerWallet wallet)
        {
            yield return StartCoroutine(play);

            if (_serverFailed)
            {
                _revealCoroutine = null;
                ReturnToFeedRequested?.Invoke();
                yield break;
            }

            var isVictory = _playback.LastOutcomeWasVictory;
            _outcomeText.text = isVictory ? "VICTORY" : "DEFEAT";
            _outcomeText.color = isVictory ? UiKit.Theme.victory : UiKit.Theme.defeat;
            var bossSummary = BossSummary(isVictory);

            if (isVictory)
            {
                if (_data.type != EncounterType.Treasure)
                {
                    DailyMissionTracker.Board.RecordEnemyDefeated();
                }
                // Rewards shrink with current max HP; scaled once here, the single place a
                // fight win grants them. The base XP still derives the gold fallback.
                var rewardFactor = RewardScaling.Factor(_health);
                var baseXp = xpReward;
                xpReward = RewardScaling.ScaleAmount(baseXp, rewardFactor);
                var previousLevel = progression.Level;
                progression.AddXp(xpReward);

                // Items now come from the encounter's own authored loot table (all-zero
                // on anything created before loot tables existed, which RollLootTable
                // treats as "exactly one, always Plain" — the exact behavior this
                // replaced).
                var items = RewardScaling.KeepItems(RewardGenerator.RollLootTable(_data.lootTable), rewardFactor, new System.Random());
                var keyItem = BossLoot.RollKeyItem(_data, rewardFactor, new System.Random());
                if (keyItem != null)
                {
                    items = items.Append(keyItem).ToArray();
                }

                foreach (var rolledItem in items)
                {
                    loadout.AddToInventory(rolledItem);
                }

                // Not granted here — RewardChestView.Show only stores it, and actually
                // adds it to the wallet once the chest is opened.
                var goldReward = RewardScaling.ScaleAmount(RewardGenerator.ResolveGoldReward(_data.goldReward, baseXp), rewardFactor);

                // A Treasure card's own chest art; a Combat win keeps the generic chest —
                // _data.foregroundArt there is the creature portrait, not a chest.
                var chestSprite = _data.type == EncounterType.Treasure ? _data.foregroundArt : null;
                // First win that opened the way on: tell the player where to go.
                var unlocked = _unlockRegion != null && _profile.Regions.IsUnlocked(_unlockRegion.regionId);
                _rewardChest.Show(xpReward, goldReward, items, progression.Level > previousLevel, progression.Level,
                    _playback.WasCloseCall, wallet, chestSprite, keyItem,
                    unlocked ? BossText.UnlockedMessage(BossText.RegionName(_unlockRegion)) : null);
                _rewardText.text = bossSummary;
                // Already sitting on the reward page for a Treasure card (see Show()) —
                // no swipe needed, so no hint to swipe.
                _hintText.gameObject.SetActive(_data.type != EncounterType.Treasure);
                _canReachRewardPage = true;

                // Opening the chest is now the only way back — see the class comment.
                _leaveButtonGo.SetActive(false);

                EncounterWon?.Invoke(_data);
            }
            else
            {
                if (!_serverFight)
                {
                    _health.ApplyDefeatPenalty();
                }
                _rewardText.text = (bossSummary.Length > 0 ? bossSummary + "\n" : "") + $"No reward this time — your gear held you back. Your max HP drops to " +
                    $"{_health.CurrentMaxHealth}/{_health.TrueMaxHealth}, regenerating over time. " +
                    "This one's lost for good; gear up and look for the next one.";

                // An Ambush hides this button for the whole fight (see Show()) to block
                // an early voluntary loss — but the fight has now actually resolved, so
                // there needs to be a way back to the feed. Without this, a lost Ambush
                // was a soft-lock: no Leave button, and no reward chest to open either.
                _leaveButtonGo.SetActive(true);

                EncounterLost?.Invoke(_data);
            }

            _revealCoroutine = null;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragStart = eventData.position;
            _dragIsHorizontal = null;
            _isSnapping = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            var delta = eventData.position - _dragStart;

            if (_dragIsHorizontal == null)
            {
                if (Mathf.Abs(delta.x) < AxisLockThreshold && Mathf.Abs(delta.y) < AxisLockThreshold)
                {
                    return;
                }

                _dragIsHorizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            }

            if (_dragIsHorizontal == true)
            {
                var pos = _content.anchoredPosition;
                pos.x = ClampDragX(-_currentPage * _pageWidth + delta.x, _minPage, MaxReachablePage(_minPage, _canReachRewardPage), _pageWidth);
                _content.anchoredPosition = pos;
            }
        }

        // Highest page the player may be on. Mathf.Max, not a bare 0/1: for a Treasure
        // card minPage is already 1, and a max below min would invert the clamp range.
        public static int MaxReachablePage(int minPage, bool canReachRewardPage)
        {
            return Mathf.Max(minPage, canReachRewardPage ? 1 : 0);
        }

        // Clamps a live drag offset to the reachable pages: [-maxPage * w, -minPage * w].
        public static float ClampDragX(float rawX, int minPage, int maxPage, float pageWidth)
        {
            maxPage = Mathf.Max(minPage, maxPage);
            return Mathf.Clamp(rawX, -maxPage * pageWidth, -minPage * pageWidth);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragIsHorizontal != true)
            {
                SnapTo(_currentPage);
                return;
            }

            var delta = eventData.position - _dragStart;
            var desired = Mathf.Abs(delta.x) >= HorizontalSwipeThreshold
                ? _currentPage + (delta.x < 0 ? 1 : -1)
                : _currentPage;

            var maxPage = MaxReachablePage(_minPage, _canReachRewardPage);
            SnapTo(Mathf.Clamp(desired, _minPage, maxPage));
        }

        private void SnapTo(int page)
        {
            _currentPage = page;
            _targetX = -page * _pageWidth;
            _isSnapping = true;
        }

        private void LateUpdate()
        {
            if (!_isSnapping)
            {
                return;
            }

            var pos = _content.anchoredPosition;
            pos.x = Mathf.Lerp(pos.x, _targetX, Time.unscaledDeltaTime * SnapSpeed);

            if (Mathf.Abs(pos.x - _targetX) < SnapThreshold)
            {
                pos.x = _targetX;
                _isSnapping = false;
            }

            _content.anchoredPosition = pos;
        }

        private static void CreateSpacer(Transform parent)
        {
            var go = new GameObject("Spacer", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.flexibleHeight = 1;
            layoutElement.minHeight = 0;
            layoutElement.preferredHeight = 0;
        }

        private static Text CreateLabel(Transform parent, string name, int fontSize, FontStyle style, float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            UiKit.Theme.StyleText(text, fontSize, style, UiKit.Theme.text);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = preferredHeight;

            return text;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();

            var layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = 120;

            var button = go.AddComponent<Button>();
            UiKit.Theme.StyleButton(button, image, UiKit.Theme.primary);
            button.onClick.AddListener(() => onClick());

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var labelText = labelGo.AddComponent<Text>();
            UiKit.Theme.StyleText(labelText, 40, FontStyle.Bold, UiKit.Theme.text);
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.text = label;

            return go;
        }
    }
}

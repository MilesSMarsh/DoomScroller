using System;
using DoomScroller.Combat;
using DoomScroller.Progression;
using DoomScroller.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DoomScroller.Feed
{
    // Greybox feed card, built entirely at runtime from EncounterData — no prefab asset yet.
    // Sized to exactly one page's height by FeedController, so each encounter fills the screen.
    // Renders EncounterData.artwork full-bleed behind a bottom caption strip (falls back to
    // a flat EncounterData.cardColor when no artwork is assigned). The whole card (including
    // the action banner/odds strip directly above the caption) is the tap target — only the
    // caption band itself (the text/description) is a safe, non-entering read-only zone
    // (see CaptionArea below).
    public class FeedCardView : MonoBehaviour, IPointerClickHandler
    {
        // Every hand-authored encounter starts at this tier; harder variants are generated
        // at entry time (Phase 3 sideways swipe), not authored per-asset.
        private const string EntryDifficultyLabel = "Standard";

        // How much of the card's own height the caption/scrim region covers, measured up
        // from the bottom — the caption text top-aligns within this band (grows downward
        // from where the scrim starts) rather than bottom-aligning within the whole card.
        private const float CaptionAreaFraction = 0.4f;

        // Height of the caption's top row (action banner + win-odds tier badge).
        private const float TopRowHeight = 76f;

        // A black strip along each card's own bottom edge, so consecutive cards read as
        // visually separated while scrolling. Drawn inside the card's own allotted page
        // height (not as extra spacing between cards) so it doesn't touch the scroll/snap
        // math in FeedController/FeedPager, which assumes each page is exactly one
        // viewport height apart. Bottom (not top of the next card) so the page's own snap
        // target sits at this buffer's bottom edge — any snap rounding slop on a given
        // aspect ratio only ever reveals more black buffer, never the next card's actual
        // artwork, and stays generously sized (not just cosmetic-thin) for that margin.
        private const float BufferHeight = 48f;

        private Image _background;
        private Image _scrimImage;
        private Text _titleText;
        private Text _badgeText;
        private Text _rewardText;
        private Text _rewardDetailText;
        private Image _chanceBadge;
        private Text _chanceText;
        private Image _actionBannerImage;
        private Text _actionBannerText;
        // Boss/Region Gate extras (061): HP bar row and up to three status lines, hidden on other cards.
        private GameObject _bossBarRow;
        private Image _bossBarFill;
        private Image _bossRimImage;
        private Text _bossBarText;
        private Text _bossLineA;
        private Text _bossLineB;
        private Text _bossLineC;
        private BossProgress _bosses;
        private RegionCatalog _catalog;
        private EncounterData _data;
        private Action<FeedCardView> _onTapped;
        private bool _locked;
        private WinOddsTier _tier;

        public EncounterData Data => _data;
        private float _rewardFactor = 1f;

        // Re-renders the reward line with XP and gold scaled by the player's current max HP.
        public void SetRewardFactor(float factor)
        {
            if (Mathf.Approximately(_rewardFactor, factor) && _rewardDetailText != null && _rewardDetailText.text.Length > 0)
            {
                return;
            }

            _rewardFactor = factor;
            if (_data != null && _rewardDetailText != null)
            {
                _rewardDetailText.text = ExpectedRewardText(_data, _rewardFactor);
                RefreshBossExtras();
            }
        }

        // "Locked" covers both outcomes: a win completes the encounter, a loss locks it
        // out too (no infinite retries against the same card) — see SetLocked.
        public bool IsLocked => _locked;

        // Tapped callback receives this card (not just its data): the same EncounterData
        // asset can appear at multiple scroll positions since it's drawn from a reusable
        // hand-authored pool, so only the specific card instance unambiguously identifies
        // "the one the player entered."
        public static FeedCardView Create(Transform parent, EncounterData data, float height, WinOddsResult odds,
            Action<FeedCardView> onTapped = null)
        {
            var go = new GameObject($"Card_{data.title}", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1f);

            var outerLayout = go.AddComponent<LayoutElement>();
            outerLayout.preferredHeight = height;
            outerLayout.minHeight = height;

            var theme = UiKit.Theme;
            var background = go.AddComponent<Image>();

            // Sits behind the caption text, above the artwork, so captions stay legible
            // over busy/bright art without needing per-image color tuning. Exactly
            // matches CaptionArea's own bounds below.
            var scrimRect = CreateStretchChild(rect, "Scrim", new Vector2(0, 0), new Vector2(1, CaptionAreaFraction));
            var scrim = scrimRect.gameObject.AddComponent<Image>();
            UiKitTheme.StyleSliced(scrim, theme.panel, theme.scrim);
            scrimRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var view = go.AddComponent<FeedCardView>();
            view._scrimImage = scrim;
            view._background = background;
            view._onTapped = onTapped;

            // A self-contained caption region matching the scrim's bounds, with its own
            // top-aligned layout group — text starts at the top of the translucent band
            // and grows downward, rather than bottom-anchoring within the whole card.
            //
            // It's also a safe read-only zone: a transparent, full-coverage Image plus a
            // no-op click absorber below means a tap anywhere in this band (not just
            // directly on a glyph — including the gaps between lines) never reaches the
            // card's own OnPointerClick, so players can read the description without
            // risking committing into an encounter they're not ready for. Only the
            // artwork above this band still enters.
            var captionAreaGo = new GameObject("CaptionArea", typeof(RectTransform));
            var captionAreaRect = (RectTransform)captionAreaGo.transform;
            captionAreaRect.SetParent(rect, false);
            captionAreaRect.anchorMin = new Vector2(0, 0);
            captionAreaRect.anchorMax = new Vector2(1, CaptionAreaFraction);
            captionAreaRect.offsetMin = Vector2.zero;
            captionAreaRect.offsetMax = Vector2.zero;

            var captionAreaBlocker = captionAreaGo.AddComponent<Image>();
            captionAreaBlocker.color = new Color(0f, 0f, 0f, 0f);
            captionAreaGo.AddComponent<ClickAbsorber>();

            var captionLayout = captionAreaGo.AddComponent<VerticalLayoutGroup>();
            // Bottom padding clears the BottomBuffer strip (drawn on top, at the very
            // bottom edge), so the caption text doesn't render partly hidden behind it.
            captionLayout.padding = new RectOffset(theme.captionPadding, theme.captionPadding, 16, 16 + (int)BufferHeight);
            captionLayout.spacing = 10;
            captionLayout.childAlignment = TextAnchor.UpperLeft;
            captionLayout.childForceExpandWidth = true;
            captionLayout.childForceExpandHeight = false;
            captionLayout.childControlWidth = true;
            // Must be true: with this false, caption rows all fall back to Unity's
            // untouched 100px default instead of their declared height — the caption
            // block still happened to look fine (all three rows shared the same stale
            // default, so gaps stayed consistent by coincidence), but it's not a real
            // guarantee for longer wrapped text. Same fix as every other view this pass.
            captionLayout.childControlHeight = true;

            // Full-width strip directly above the caption band — deliberately OUTSIDE
            // CaptionArea's safe zone. It looks like a button (the action banner reads
            // as a call-to-action, the badge as a stat chip), so unlike the caption text
            // below it, tapping it should act like one and commit into the encounter —
            // it has no ClickAbsorber, so a tap here bubbles straight up to the card's
            // own OnPointerClick, same as tapping the artwork.
            var topRowGo = new GameObject("TopRow", typeof(RectTransform));
            var topRowRect = (RectTransform)topRowGo.transform;
            topRowRect.SetParent(rect, false);
            topRowRect.anchorMin = new Vector2(0, CaptionAreaFraction);
            topRowRect.anchorMax = new Vector2(1, CaptionAreaFraction);
            topRowRect.pivot = new Vector2(0.5f, 0f);
            topRowRect.sizeDelta = new Vector2(0, TopRowHeight);
            topRowRect.anchoredPosition = Vector2.zero;
            topRowGo.AddComponent<LayoutElement>().ignoreLayout = true;

            var topRowLayout = topRowGo.AddComponent<HorizontalLayoutGroup>();
            topRowLayout.spacing = 12;
            topRowLayout.childAlignment = TextAnchor.MiddleLeft;
            topRowLayout.childForceExpandWidth = false;
            topRowLayout.childForceExpandHeight = true;
            topRowLayout.childControlWidth = true;
            topRowLayout.childControlHeight = true;

            // Names the action a tap on the artwork above takes (Fight/Collect/Enter).
            // Replaces the old per-card button — the artwork itself is the tap target,
            // this is just the label for it. No separate preview/confirm screen either
            // way (that redundant step was EncounterDetailView, since removed).
            var bannerGo = new GameObject("ActionBanner", typeof(RectTransform));
            bannerGo.transform.SetParent(topRowGo.transform, false);
            var bannerLayout = bannerGo.AddComponent<LayoutElement>();
            bannerLayout.flexibleWidth = 1;
            bannerLayout.minWidth = 0;
            bannerLayout.preferredWidth = 0;

            view._actionBannerImage = bannerGo.AddComponent<Image>();

            UiKitTheme.StyleSliced(view._actionBannerImage, theme.button, Color.white); // tinted in Bind

            var bannerTextRect = CreateStretchChild(bannerGo.transform, "Text", Vector2.zero, Vector2.one);
            view._actionBannerText = bannerTextRect.gameObject.AddComponent<Text>();
            theme.StyleText(view._actionBannerText, theme.captionSize, FontStyle.Bold, theme.text);
            view._actionBannerText.alignment = TextAnchor.MiddleCenter;

            // Simulated win-odds tier word (Likely / Risky / Long shot); hidden on non-fight cards.
            var badgeGo = new GameObject("ChanceBadge", typeof(RectTransform));
            badgeGo.transform.SetParent(topRowGo.transform, false);
            var badgeLayout = badgeGo.AddComponent<LayoutElement>();
            badgeLayout.preferredWidth = 150;
            badgeLayout.flexibleWidth = 0;

            view._chanceBadge = badgeGo.AddComponent<Image>();

            UiKitTheme.StyleSliced(view._chanceBadge, theme.button, Color.white); // tinted in SetOdds

            var chanceTextRect = CreateStretchChild(badgeGo.transform, "Text", Vector2.zero, Vector2.one);
            view._chanceText = chanceTextRect.gameObject.AddComponent<Text>();
            theme.StyleText(view._chanceText, theme.chipSize, FontStyle.Bold, theme.text);
            view._chanceText.alignment = TextAnchor.MiddleCenter;

            view._titleText = CreateLabel(captionAreaRect, "Title", theme.cardTitleSize, FontStyle.Bold, theme.accent, true);
            view._badgeText = CreateLabel(captionAreaRect, "Badge", theme.labelSize, FontStyle.Italic, theme.mutedText);
            view._rewardText = CreateLabel(captionAreaRect, "Reward", theme.statSize, FontStyle.Normal, theme.text);
            view._rewardDetailText = CreateLabel(captionAreaRect, "RewardDetail", theme.captionSize, FontStyle.Bold, theme.reward);
            view.BuildBossExtras(captionAreaRect);

            // Added last so it renders on top of the artwork/scrim/badge beneath it.
            var bufferRect = CreateStretchChild(rect, "BottomBuffer", Vector2.zero, new Vector2(1, 0));
            bufferRect.pivot = new Vector2(0.5f, 0f);
            bufferRect.sizeDelta = new Vector2(0, BufferHeight);
            bufferRect.gameObject.AddComponent<Image>().color = theme.cardGap;
            bufferRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // Boss frame: hollow rim above the art, inset by the gap buffer, never a raycast target and
            // not dimmed when the card is locked. Shown only on Boss cards (RefreshBossExtras).
            var rimRect = CreateStretchChild(rect, "BossRim", Vector2.zero, Vector2.one);
            rimRect.offsetMin = new Vector2(0f, BufferHeight);
            view._bossRimImage = rimRect.gameObject.AddComponent<Image>();
            UiKitTheme.StyleSliced(view._bossRimImage, theme.bossRim, theme.bossCardRim);
            view._bossRimImage.raycastTarget = false;
            rimRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            view.Bind(data);
            view.SetOdds(odds);
            return view;
        }

        public void Bind(EncounterData data)
        {
            _data = data;
            _locked = false;

            _background.sprite = data.artwork;
            _background.color = data.artwork != null ? Color.white : data.cardColor;

            _titleText.text = data.title;
            _badgeText.text = BadgeText();
            _rewardText.text = data.description;
            _rewardDetailText.text = ExpectedRewardText(data, _rewardFactor);

            _actionBannerText.text = ActionLabel(data.type).ToUpperInvariant();
            _actionBannerImage.color = ActionColor(data.type);
            RefreshBossExtras();
        }

        // Gives Boss and Region Gate cards the progress they read (HP, times beaten, gate state, region
        // names). Called when the card is made and whenever boss progress changes (FeedController).
        public void SetBossContext(BossProgress bosses, RegionCatalog catalog)
        {
            _bosses = bosses;
            _catalog = catalog;
            if (_data != null)
            {
                RefreshBossExtras();
            }
        }

        private bool IsBoss => _data != null && _data.type == EncounterType.Boss;
        private bool IsGate => _data != null && _data.type == EncounterType.RegionGate;
        private bool IsClosedGate => IsGate && DoomScroller.Encounters.RegionGateService.IsClosed(_data, _catalog ?? new RegionCatalog(null));

        private void BuildBossExtras(Transform parent)
        {
            var theme = UiKit.Theme;
            _bossBarRow = new GameObject("BossHpBar", typeof(RectTransform));
            _bossBarRow.transform.SetParent(parent, false);
            var track = _bossBarRow.AddComponent<Image>();
            track.color = theme.barTrack;
            theme.FitRow(_bossBarRow.AddComponent<LayoutElement>(), 44);

            var fillRect = CreateStretchChild(_bossBarRow.transform, "Fill", Vector2.zero, Vector2.one);
            _bossBarFill = fillRect.gameObject.AddComponent<Image>();
            _bossBarFill.color = theme.bossHpFill;
            _bossBarFill.raycastTarget = false;

            var labelRect = CreateStretchChild(_bossBarRow.transform, "Label", Vector2.zero, Vector2.one);
            _bossBarText = labelRect.gameObject.AddComponent<Text>();
            theme.StyleText(_bossBarText, theme.captionSize, FontStyle.Bold, theme.text);
            _bossBarText.alignment = TextAnchor.MiddleCenter;
            _bossBarText.raycastTarget = false;

            _bossLineA = CreateLabel(parent, "BossRecovers", theme.captionSize, FontStyle.Italic, theme.mutedText);
            _bossLineB = CreateLabel(parent, "BossKeyItem", theme.captionSize, FontStyle.Bold, theme.reward);
            _bossLineC = CreateLabel(parent, "BossUnlock", theme.captionSize, FontStyle.Bold, theme.statusText);
        }

        private void RefreshBossExtras()
        {
            var boss = IsBoss;
            var gate = IsGate;
            _bossBarRow.SetActive(boss);
            _bossRimImage.gameObject.SetActive(boss);
            _bossLineA.gameObject.SetActive(boss);
            _bossLineB.gameObject.SetActive(boss && !string.IsNullOrEmpty(BossText.KeyItemLine(_data)));
            _bossLineC.gameObject.SetActive(false);
            var themed = UiKit.Theme;
            _scrimImage.color = boss ? themed.bossCardFrame
                : gate ? (IsClosedGate ? themed.gateCardClosed : themed.gateCardOpen)
                : themed.scrim;
            if (!_locked)
            {
                _badgeText.text = BadgeText();
            }

            if (boss)
            {
                var max = _data.enemyHealth;
                var hp = _bosses != null ? _bosses.CurrentHp(_data) : max;
                _bossBarFill.rectTransform.anchorMax = new Vector2(BossText.HpFraction(hp, max), 1f);
                _bossBarText.text = BossText.HpLabel(hp, max);
                _bossLineA.text = BossText.RecoversLine;
                _bossLineB.text = BossText.KeyItemLine(_data);
                var unlock = BossText.UnlockLine(_data, _catalog, _bosses?.TimesDefeated(_data.Id) ?? 0);
                _bossLineC.text = unlock;
                _bossLineC.gameObject.SetActive(unlock.Length > 0);
            }
            else if (gate)
            {
                var closed = IsClosedGate;
                var region = BossText.GateRegionName(_data, _catalog);
                _rewardDetailText.text = closed ? BossText.GateClosedLine(region) : BossText.GateDestinationLine(region);
                // A closed gate has no action: the banner (the tap label) is hidden.
                _actionBannerImage.gameObject.SetActive(!closed);
            }
        }

        private string BadgeText()
        {
            var text = BaseBadgeText(_data);
            if (IsBoss)
            {
                var beaten = BossText.TimesBeatenLine(_bosses?.TimesDefeated(_data.Id) ?? 0);
                if (beaten.Length > 0)
                {
                    text += " · " + beaten;
                }
            }

            return text;
        }

        // A concrete, always-accurate expectation on top of the hand-authored flavor
        // description above (whose wording doesn't always spell out the XP number — e.g.
        // Treasure's "guaranteed loot" line never states one). Enemy/Ambush/Treasure pull
        // their odds straight from the encounter's own authored loot table (see
        // RewardGenerator.DescribeLootTable) — an all-zero table (every card authored
        // before loot tables existed) reads identically to the old hardcoded "Plain
        // Gear" default. Dungeon spans Plain up to a guaranteed Runed treasure room (see
        // DungeonGenerator, which keeps its own hardcoded per-depth progression); Tavern
        // never grants anything.
        internal static string ExpectedRewardText(EncounterData data, float factor = 1f)
        {
            var xp = DoomScroller.Progression.RewardScaling.ScaleAmount(data.baseXpReward, factor);
            var gold = DoomScroller.Progression.RewardScaling.ScaleAmount(
                DoomScroller.Progression.RewardGenerator.ResolveGoldReward(data.goldReward, data.baseXpReward), factor);
            return data.type switch
            {
                EncounterType.Tavern => "No combat — shop, chat, and upgrade",
                EncounterType.Dungeon => $"+{xp}+ XP · Plain → Runed Gear",
                EncounterType.Resource => $"Deal damage in {data.resourceTimerSeconds:0}s for resources",
                EncounterType.Landing => "",
                EncounterType.RegionGate => "",
                EncounterType.Enemy or EncounterType.Ambush or EncounterType.Treasure or EncounterType.Boss =>
                    DoomScroller.Progression.RewardGenerator.DescribeLootTable(data.lootTable, xp) + $" · {gold} gold",
                _ => $"+{xp} XP · Plain Gear"
            };
        }

        // What tapping this card actually does, named for the action rather than the
        // encounter type — a fight, a free pickup, or just walking into a place.
        private static string ActionLabel(EncounterType type)
        {
            return type switch
            {
                EncounterType.Enemy or EncounterType.Boss => "Fight",
                EncounterType.Treasure => "Collect",
                EncounterType.Dungeon => "Enter",
                EncounterType.Tavern => "Enter",
                EncounterType.Resource => "Gather",
                EncounterType.Landing => "",
                EncounterType.Ambush => "Ambush!",
                _ => "Enter"
            };
        }

        private static Color ActionColor(EncounterType type)
        {
            var theme = UiKit.Theme;
            return type switch
            {
                EncounterType.Enemy or EncounterType.Boss => theme.fight,
                EncounterType.RegionGate => theme.village,
                EncounterType.Treasure => theme.collect,
                EncounterType.Dungeon => theme.dungeon,
                EncounterType.Tavern => theme.village,
                EncounterType.Resource => theme.gather,
                EncounterType.Landing => theme.surface,
                // More saturated/urgent than Enemy's own combat red — a warning color,
                // distinct at a glance before the player even tries to scroll past it.
                EncounterType.Ambush => theme.ambush,
                _ => theme.primary
            };
        }

        // Dungeon cards have no single upfront difficulty (they're a multi-step run —
        // see DungeonView) so they read as "Dungeon Door" instead of "{type} · Standard".
        // Tavern is a non-combat social hub, so it gets its own plain label too. Shared
        // by Bind and SetLocked so the two never drift out of sync.
        private static string BaseBadgeText(EncounterData data)
        {
            return data.type switch
            {
                EncounterType.Dungeon => "Dungeon Door",
                EncounterType.Tavern => "The Village",
                EncounterType.Resource => "Resource Node",
                EncounterType.Landing => "",
                EncounterType.Boss => BossText.Epithet(data),
                EncounterType.RegionGate => "Region Gate",
                _ => $"{data.type} · {EntryDifficultyLabel}"
            };
        }

        // Simulated win-odds tier (see WinOddsEstimator). Called again by FeedController
        // whenever the loadout changes so already-visible cards don't show stale odds.
        // Non-fight cards hide the badge entirely (FeedBadge.IsVisible).
        public void SetOdds(WinOddsResult odds)
        {
            _tier = odds.Tier;
            var visible = _data == null || FeedBadge.IsVisible(_data.type);
            _chanceBadge.gameObject.SetActive(visible);
            _chanceText.text = FeedBadge.LabelFor(_tier);
            _chanceBadge.color = FeedBadge.ColorFor(_tier) * new Color(1f, 1f, 1f, _locked ? 0.4f : 1f);
        }

        // Greys the card out and blocks re-entry. reasonLabel distinguishes a win
        // ("Completed") from a loss ("Failed") in the badge so a locked-out loss doesn't
        // read as if it were won.
        public void SetLocked(bool locked, string reasonLabel = "Completed")
        {
            _locked = locked;

            var dim = locked ? 0.4f : 1f;
            _background.color = (_data.artwork != null ? Color.white : _data.cardColor) * new Color(dim, dim, dim, 1f);

            var theme = UiKit.Theme;
            var textAlpha = locked ? 0.35f : 1f;
            var fade = new Color(1f, 1f, 1f, textAlpha);
            _titleText.color = theme.accent * fade;
            _rewardText.color = theme.text * fade;
            var rewardColor = theme.reward;
            rewardColor.a = locked ? 0.35f : theme.reward.a;
            _rewardDetailText.color = rewardColor;
            _badgeText.color = theme.mutedText * fade;
            _badgeText.text = locked
                ? $"{BaseBadgeText(_data)} · {reasonLabel}"
                : BadgeText();
            foreach (var line in new[] { _bossLineA, _bossLineB, _bossLineC, _bossBarText })
            {
                var c = line.color;
                c.a = locked ? 0.35f : 1f;
                line.color = c;
            }
            _chanceText.color = theme.text * fade;
            SetOdds(new WinOddsResult(0f, _tier));

            _actionBannerImage.color = ActionColor(_data.type) * new Color(1f, 1f, 1f, locked ? 0.4f : 1f);
            _actionBannerText.color = theme.text * fade;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_locked)
            {
                return;
            }

            _onTapped?.Invoke(this);
        }

        // Catches a click before it bubbles up to the card's own OnPointerClick above —
        // Unity resolves an unhandled IPointerClickHandler by walking up to the nearest
        // ancestor that has one, so simply having this component (even doing nothing)
        // on CaptionArea is enough to make it a dead end for the click. See CaptionArea's
        // creation comment for why this exists.
        private class ClickAbsorber : MonoBehaviour, IPointerClickHandler
        {
            public void OnPointerClick(PointerEventData eventData)
            {
            }
        }

        private static Text CreateLabel(Transform parent, string name, int fontSize, FontStyle style, Color color,
            bool title = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            var theme = UiKit.Theme;
            theme.StyleText(text, fontSize, style, color, title);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;

            var layoutElement = go.AddComponent<LayoutElement>();
            theme.FitRow(layoutElement, fontSize + 16);

            return text;
        }

        private static RectTransform CreateStretchChild(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}

namespace DoomScroller.Feed
{
    // Plain mapping logic for the feed card's win-odds badge (EditMode-tested).
    public static class FeedBadge
    {
        public static string LabelFor(WinOddsTier tier)
        {
            return tier switch
            {
                WinOddsTier.Likely => "Likely",
                WinOddsTier.Risky => "Risky",
                _ => "Long shot"
            };
        }

        // Badge shows only on cards the estimator actually simulates.
        public static bool IsVisible(EncounterType type) => !WinOddsEstimator.IsNonFight(type);

        // Per-tier colours come from the active UI theme.
        public static UnityEngine.Color ColorFor(WinOddsTier tier)
        {
            var theme = DoomScroller.UI.UiKit.Theme;
            return tier switch
            {
                WinOddsTier.Likely => theme.likely,
                WinOddsTier.Risky => theme.risky,
                _ => theme.longShot
            };
        }
    }
}

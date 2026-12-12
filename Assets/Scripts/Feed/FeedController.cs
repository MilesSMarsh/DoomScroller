using System;
using System.Collections.Generic;
using DoomScroller.Combat;
using DoomScroller.Encounters;
using DoomScroller.Inventory;
using DoomScroller.UI;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.Feed
{
    // Builds a vertically scrolling feed (Scroll View: Viewport/Content) at runtime and
    // populates it by drawing from the hand-authored EncounterData pool (any asset under
    // Assets/Resources/Encounters/ — see EncounterData) as the player scrolls (endless
    // feed). Only a sliding window of cards is ever kept alive: the current card, the
    // previous BehindKeep cards (scrollable back to), and a few drawn ahead so the next
    // swipe never hits an empty edge. Anything further behind is destroyed so the feed
    // doesn't grow unbounded.
    public class FeedController : MonoBehaviour
    {
        private const string PoolResourcesPath = "Encounters";
        private const int BehindKeep = 2;
        private const int AheadBuffer = 2;

        [SerializeField] private ProfileController profileController;

        public event Action<EncounterData> EncounterSelected;

        private readonly List<FeedCardView> _liveCards = new();
        private System.Random _rng = new();
        private readonly MaxHealthChangeTracker _healthTracker = new();

        private RegionFeedDrawer _drawer;
        private EncounterData[] _allEncounters;
        private string _feedRegionId;
        private RegionDefinition _feedRegion;
        private EncounterData _landingCard;
        private FeedCardView _activeCard;

        // Cards the player committed to (entered), so passing them later isn't a "swipe past";
        // _cardShownAt is when the current card settled on screen (quick-swipe timing).
        private readonly HashSet<FeedCardView> _committedCards = new();
        private float _cardShownAt;

        private RectTransform _viewport;
        private RectTransform _content;
        private FeedPager _pager;
        private float _pageHeight;

        // Absolute, ever-increasing scroll-order indices. Only [_windowStartIndex, _windowEndIndex)
        // currently have live cards attached to Content.
        private int _windowStartIndex;
        private int _windowEndIndex;

        // Which absolute index the player is currently settled on — tracked explicitly
        // (rather than derived from ScrollRect.content.anchoredPosition.y) so
        // OnPageRequested can tell whether the player is sitting on an unresolved Ambush
        // and scan the path to a requested page for one in between. Initialized in
        // BuildFeed once the initial window exists.
        private int _currentAbsoluteIndex;

        private void Start()
        {
            // Deferred to Start(): BuildFeed() needs profileController.Loadout to compute
            // each card's win-chance badge, and Awake() order between components on
            // different GameObjects isn't guaranteed (same hazard as NavBarController).
            EventSystemBootstrapper.EnsureExists();
            PerformanceBootstrapper.Apply();
            LoadPool();
            BuildFeed();

            profileController.Regions.Changed += OnRegionChanged;
            profileController.Loadout.Changed += RefreshAllChances;
            _healthTracker.ShouldRefresh(profileController.Health.CurrentMaxHealth);
            profileController.Health.Changed += OnHealthChanged;
            profileController.Bosses.Changed += RefreshAllChances;
            profileController.Bosses.GateOpened += OnGateOpened;
            _cardShownAt = Time.unscaledTime;
        }

        // Back from an encounter: time spent inside it isn't time spent looking at this card.
        private void OnEnable()
        {
            _cardShownAt = Time.unscaledTime;
        }

        private void OnDestroy()
        {
            if (profileController == null)
            {
                return;
            }

            profileController.Regions.Changed -= OnRegionChanged;
            profileController.Loadout.Changed -= RefreshAllChances;
            profileController.Health.Changed -= OnHealthChanged;
            profileController.Bosses.Changed -= RefreshAllChances;
            profileController.Bosses.GateOpened -= OnGateOpened;
        }

        // A boss win opened a gate: it becomes the next card drawn. When the feed is on screen
        // (debug button) the cards drawn ahead are replaced now; otherwise MarkWon does it once
        // the player is back on the feed.
        private void OnGateOpened(string gateId)
        {
            var region = profileController.Regions.Catalog.FindByGate(gateId);
            if (region == null)
            {
                return;
            }

            profileController.Placer.QueueGate(region.regionId);
            if (isActiveAndEnabled && _pager != null)
            {
                InsertQueuedGateNext();
            }
        }

        // Replaces the not-yet-seen cards after the current one so the queued gate is drawn next.
        private void InsertQueuedGateNext()
        {
            if (_feedRegion == null || !profileController.Placer.HasPendingGate(_feedRegionId))
            {
                return;
            }

            while (_windowEndIndex - 1 > _currentAbsoluteIndex)
            {
                var last = _liveCards[_liveCards.Count - 1];
                _liveCards.RemoveAt(_liveCards.Count - 1);
                last.transform.SetParent(null);
                Destroy(last.gameObject);
                _windowEndIndex--;
            }

            EnsureFilledThrough(_currentAbsoluteIndex + AheadBuffer);
            Canvas.ForceUpdateCanvases();
            _pager.Configure(_pageHeight, Mathf.Max(_windowEndIndex - _windowStartIndex, 1));
        }

        // Travel is a teleport: when the current region differs from the one the feed was
        // built for (travel, or a loaded save in another region), every card is cleared
        // and the feed is redrawn from the new region.
        private void OnRegionChanged()
        {
            if (_pager == null || profileController.Regions.Current == _feedRegionId)
            {
                return;
            }

            RebuildForRegion();
        }

        private void RebuildForRegion()
        {
            foreach (var card in _liveCards)
            {
                if (card != null)
                {
                    card.transform.SetParent(null);
                    Destroy(card.gameObject);
                }
            }

            _liveCards.Clear();
            _committedCards.Clear();
            _activeCard = null;
            _windowStartIndex = 0;
            _windowEndIndex = 0;
            _currentAbsoluteIndex = 0;
            _content.anchoredPosition = Vector2.zero;
            _pager.StopSnapping();
            SetupDrawer();
            FillInitialWindow(includeLanding: false);
        }

        // Re-estimates only when the HP a fight would start with actually changed.
        private void OnHealthChanged()
        {
            if (_healthTracker.ShouldRefresh(profileController.Health.CurrentMaxHealth))
            {
                RefreshAllChances();
            }
        }

        // Auto-discovery, not a manually-maintained list: drop a new EncounterData asset
        // into Assets/Resources/Encounters/ and list it in a region's cards. The one
        // Landing-type asset (if any) is pulled out and shown once, first open only (see
        // BuildFeed).
        private void LoadPool()
        {
            _allEncounters = Resources.LoadAll<EncounterData>(PoolResourcesPath);
            _landingCard = Array.Find(_allEncounters, e => e.type == EncounterType.Landing);
            SetupDrawer();
        }

        // Builds the drawer for the player's current region. With no region assets every
        // eligible card is drawn at uniform weight (one warning); with regions, encounters
        // in no region are never drawn (one warning listing them).
        private void SetupDrawer()
        {
            var regions = profileController.Regions;
            var catalog = regions.Catalog;
            var region = catalog.Find(regions.Current);
            _feedRegionId = regions.Current;
            _feedRegion = region;

            if (region == null)
            {
                Debug.LogWarning("FeedController: no RegionDefinition under " +
                    $"Assets/Resources/{RegionDefinition.ResourcesPath}/; drawing every non-Landing card at uniform weight.");
                _drawer = new RegionFeedDrawer(_rng, _allEncounters);
            }
            else
            {
                var unassigned = catalog.Unassigned(_allEncounters);
                if (unassigned.Count > 0)
                {
                    Debug.LogWarning("FeedController: encounters in no region are never drawn: " +
                        string.Join(", ", unassigned.ConvertAll(e => e.Id)));
                }

                _drawer = new RegionFeedDrawer(_rng, region.cards ?? Array.Empty<EncounterData>(), region.typeWeights);
            }

            if (!_drawer.HasCards)
            {
                Debug.LogError("FeedController: no drawable EncounterData for region '" +
                    $"{_feedRegionId}'. Create one via Assets > Create > DoomScroller > Encounter Data " +
                    $"under Assets/Resources/{PoolResourcesPath}/ and list it in the region's cards.");
            }
        }

        private void BuildFeed()
        {
            var rect = (RectTransform)transform;

            var scrollRect = gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 0f; // no mouse-wheel scroll: the wheel bypassed the pager snap (WebGL); touch is unaffected

            var viewport = CreateStretchChild(rect, "Viewport");
            _viewport = viewport;
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateStretchChild(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            _content = content;

            // No spacing/padding: each card is sized to exactly one viewport height below,
            // so cards must sit flush against each other to fill the screen with no gaps.
            var layoutGroup = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layoutGroup.spacing = 0;
            layoutGroup.padding = new RectOffset(0, 0, 0, 0);
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = false;
            layoutGroup.childControlWidth = true;
            // Must be true: with this false, the group sizes itself off each card's
            // *current* rect (the untouched 100x100 default) instead of the card's
            // declared LayoutElement.preferredHeight, and never assigns it either.
            layoutGroup.childControlHeight = true;

            var sizeFitter = content.gameObject.AddComponent<ContentSizeFitter>();
            sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;

            // Force an immediate layout pass: viewport.rect wouldn't otherwise be
            // guaranteed to reflect the real screen size this early (same-frame Awake).
            Canvas.ForceUpdateCanvases();
            _pageHeight = viewport.rect.height;

            _pager = gameObject.AddComponent<FeedPager>();
            _pager.SetPageRequestHandler(OnPageRequested);

            FillInitialWindow(includeLanding: true);

            // Content starts scrolled to local page 0, which is always _windowStartIndex
            // in absolute terms.
            _currentAbsoluteIndex = _windowStartIndex;

            // Content's height is only computed lazily by VerticalLayoutGroup/ContentSizeFitter;
            // force it to resolve now so ScrollRect sees the true scrollable range from frame one.
            Canvas.ForceUpdateCanvases();

            _pager.Configure(_pageHeight, Mathf.Max(_windowEndIndex - _windowStartIndex, 1));
        }

        // The blank landing card, if authored, sits at absolute index 0 on first open only;
        // real content then fills AheadBuffer+1 cards.
        private void FillInitialWindow(bool includeLanding)
        {
            if (includeLanding && _landingCard != null)
            {
                var landingCardView = FeedCardView.Create(_content, _landingCard, _pageHeight, new WinOddsResult(1f, WinOddsTier.Likely), OnCardTapped);
                _liveCards.Add(landingCardView);
                _windowEndIndex++;
            }

            if (_drawer.HasCards)
            {
                EnsureFilledThrough(_windowEndIndex + AheadBuffer);
            }

            Canvas.ForceUpdateCanvases();
            _pager.Configure(_pageHeight, Mathf.Max(_windowEndIndex - _windowStartIndex, 1));
        }

        // Recomputes every card's height whenever the actual on-screen viewport size
        // changes — switching device presets in the Editor Simulator without restarting
        // Play Mode, an aspect ratio the game wasn't tested at, or a real device
        // rotation. _pageHeight was otherwise only ever measured once in Start(), so on
        // a viewport taller than whatever was active then, every card stayed sized to
        // the smaller stale height and the next card peeked out from under the buffer at
        // the bottom of the screen — this keeps "one page" matching the real screen
        // instead of a gap sized to whichever device the feed happened to build under.
        private void OnRectTransformDimensionsChange()
        {
            // Fires for this GameObject's own rect only, but guard anyway: Awake/Start
            // ordering means this can fire before BuildFeed has finished (or ever run).
            if (_pager == null || _viewport == null)
            {
                return;
            }

            var newHeight = _viewport.rect.height;
            if (newHeight <= 0f || Mathf.Approximately(newHeight, _pageHeight))
            {
                return;
            }

            // Content's anchoredPosition.y increases as you swipe up toward later pages
            // (see FeedPager) — recover which page that corresponds to before rescaling,
            // then re-place content at the same logical page under the new height so the
            // resize doesn't yank the player mid-page.
            var currentPage = _pageHeight > 0f ? Mathf.RoundToInt(_content.anchoredPosition.y / _pageHeight) : 0;
            _pageHeight = newHeight;

            foreach (var card in _liveCards)
            {
                var layoutElement = card.GetComponent<LayoutElement>();
                layoutElement.preferredHeight = _pageHeight;
                layoutElement.minHeight = _pageHeight;
            }

            Canvas.ForceUpdateCanvases();
            _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, currentPage * _pageHeight);
            _pager.Configure(_pageHeight, Mathf.Max(_windowEndIndex - _windowStartIndex, 1));
        }

        private void OnCardTapped(FeedCardView card)
        {
            // Cards ignore their own taps once locked, but guard here too since this
            // handler is the single source of truth for entering an encounter.
            if (card.IsLocked)
            {
                return;
            }

            // The blank landing card is genuinely inert — scrolling past it is the only
            // way by design (see BuildFeed/LoadPool).
            if (card.Data.type == EncounterType.Landing)
            {
                return;
            }

            // A closed Region Gate (target region not built yet) has no action.
            if (card.Data.type == EncounterType.RegionGate &&
                RegionGateService.IsClosed(card.Data, profileController.Regions.Catalog))
            {
                return;
            }

            // No energy gate any more — you can always enter a fight, however low your
            // current max HP has dropped (see PlayerHealth). A weakened ceiling is
            // already the consequence.
            _activeCard = card;
            _committedCards.Add(card);
            EncounterSelected?.Invoke(card.Data);
        }

        // Locks the currently-entered encounter's card so it greys out and can no longer
        // be entered — on a win ("Completed") or a loss ("Failed"); either way, that card
        // is done. Called by EncounterFlowController on combat resolution (Phase 6 loop).
        // Tracked by card instance, not by EncounterData: the same hand-authored asset can
        // legitimately appear at more than one scroll position over time, so the asset
        // alone can't identify "the specific card the player just played."
        public void MarkWon(EncounterData data)
        {
            _activeCard?.SetLocked(true, "Completed");
            if (data != null && data.type == EncounterType.Boss)
            {
                InsertQueuedGateNext();
            }
        }

        public void MarkLost(EncounterData data)
        {
            _activeCard?.SetLocked(true, "Failed");
        }

        // A dungeon left voluntarily before its treasure room (see DungeonView) still
        // locks the card — otherwise the same run could be re-entered for free, easy
        // rewards from whatever depth was already cleared.
        public void MarkAbandoned(EncounterData data)
        {
            _activeCard?.SetLocked(true, "Abandoned");
        }

        // Invoked by FeedPager with the drag's raw destination page (local to the
        // currently attached window) before it commits to a snap target — whatever this
        // returns is what the pager actually snaps to (see FeedPager.OnEndDrag), which
        // is also how an unresolved Ambush refuses to let the player past it (see
        // ResolveAmbushBlockedDestination). Grows the window ahead and trims it behind
        // for wherever we're actually ending up, then returns the local page to snap to.
        private int OnPageRequested(int desiredLocalPage)
        {
            if (!_drawer.HasCards)
            {
                return 0;
            }

            var desiredAbsolute = _windowStartIndex + desiredLocalPage;

            // Cards between here and there must exist before scanning the path for an
            // ambush — backing up only ever revisits already-live cards, so this only
            // actually grows anything when advancing.
            EnsureFilledThrough(Mathf.Max(desiredAbsolute, _currentAbsoluteIndex) + AheadBuffer);

            var finalAbsolute = ResolveAmbushBlockedDestination(desiredAbsolute);
            RegisterSwipesPast(finalAbsolute);

            TrimBehind(finalAbsolute);

            Canvas.ForceUpdateCanvases();
            _pager.Configure(_pageHeight, _windowEndIndex - _windowStartIndex);

            _currentAbsoluteIndex = finalAbsolute;
            return finalAbsolute - _windowStartIndex;
        }

        // An unresolved Ambush (EncounterType.Ambush, not yet locked by MarkWon/MarkLost)
        // refuses to let the player scroll away in either direction: sitting on one
        // blocks any move at all, and scrolling toward one stops exactly there instead of
        // skipping past it (a multi-page flick can't jump clean over one sitting between
        // the current and requested page).
        private int ResolveAmbushBlockedDestination(int desiredAbsolute)
        {
            if (IsUnresolvedAmbush(_currentAbsoluteIndex))
            {
                return _currentAbsoluteIndex;
            }

            var step = desiredAbsolute.CompareTo(_currentAbsoluteIndex);
            for (var i = _currentAbsoluteIndex + step; step != 0 && i != desiredAbsolute + step; i += step)
            {
                if (IsUnresolvedAmbush(i))
                {
                    return i;
                }
            }

            return desiredAbsolute;
        }

        // Forward swipes only: each card left behind that wasn't committed to adds swipe pressure.
        // The first card is timed from when it settled; cards flicked over in one go count as quick.
        private void RegisterSwipesPast(int finalAbsolute)
        {
            if (finalAbsolute > _currentAbsoluteIndex)
            {
                for (var i = _currentAbsoluteIndex; i < finalAbsolute; i++)
                {
                    var local = i - _windowStartIndex;
                    if (local < 0 || local >= _liveCards.Count)
                    {
                        continue;
                    }

                    var card = _liveCards[local];
                    if (card.Data.type == EncounterType.Landing || card.IsLocked || _committedCards.Contains(card))
                    {
                        continue;
                    }

                    profileController.Pressure.RegisterSwipePast(i == _currentAbsoluteIndex ? Time.unscaledTime - _cardShownAt : 0f);
                }
            }

            if (finalAbsolute != _currentAbsoluteIndex)
            {
                _cardShownAt = Time.unscaledTime;
            }
        }

        private bool IsUnresolvedAmbush(int absoluteIndex)
        {
            var localIndex = absoluteIndex - _windowStartIndex;
            if (localIndex < 0 || localIndex >= _liveCards.Count)
            {
                return false;
            }

            var card = _liveCards[localIndex];
            return card.Data.type == EncounterType.Ambush && !card.IsLocked;
        }

        private void EnsureFilledThrough(int absoluteIndexInclusive)
        {
            while (_windowEndIndex <= absoluteIndexInclusive)
            {
                var encounter = DrawNext();
                if (encounter.type == EncounterType.WanderingMerchant)
                {
                    // A fresh runtime instance per sighting — WanderingMerchantView keys
                    // its generated stock by this reference, so two different sightings
                    // (even clones of the same static template asset, redrawn later from
                    // the shuffle bag) never accidentally share a "same merchant" stock
                    // cache. This card's Data reference never changes for its lifetime
                    // (see TrimBehind), so leaving and returning to THIS sighting still
                    // round-trips the same instance and its stock survives.
                    encounter = Instantiate(encounter);
                }

                var card = FeedCardView.Create(_content, encounter, _pageHeight, EstimateOdds(encounter), OnCardTapped);
                card.SetRewardFactor(DoomScroller.Progression.RewardScaling.Factor(profileController.Health));
                card.SetBossContext(profileController.Bosses, profileController.Regions.Catalog);
                _liveCards.Add(card);
                _windowEndIndex++;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public ProfileController DebugProfile => profileController;

        // Unlocked fight cards in the live window, top to bottom.
        public List<EncounterData> DebugVisibleFightCards()
        {
            var result = new List<EncounterData>();
            foreach (var card in _liveCards)
            {
                if (!card.IsLocked && !WinOddsEstimator.IsNonFight(card.Data.type))
                {
                    result.Add(card.Data);
                }
            }

            return result;
        }
#endif

        // Re-predicts every currently-visible card's odds so equip/unequip changes made in
        // Profile (between plays) don't leave stale percentages on cards already in the window.
        private void RefreshAllChances()
        {
            foreach (var card in _liveCards)
            {
                card.SetOdds(EstimateOdds(card.Data));
                card.SetRewardFactor(DoomScroller.Progression.RewardScaling.Factor(profileController.Health));
                card.SetBossContext(profileController.Bosses, profileController.Regions.Catalog);
            }
        }

        // Each estimate gets its own Random seeded from the feed-owned _rng, so cards don't
        // share a seed. Start HP is the HP the fight would begin with.
        private WinOddsResult EstimateOdds(EncounterData data)
        {
            return WinOddsEstimator.Estimate(profileController.Loadout, profileController.Attributes,
                profileController.Health.CurrentMaxHealth, data, new System.Random(_rng.Next()),
                enemyStartHp: data.type == EncounterType.Boss ? profileController.Bosses.CurrentHp(data) : 0);
        }

        // Region draw: weighted type, then that type's shuffle bag (see RegionFeedDrawer).
        private EncounterData DrawNext()
        {
            var card = profileController.Placer.Next(_feedRegion, IsLive, DrawRegular);
            profileController.AmbushGrace.RegisterCardShown();
            return card;
        }

        private bool IsLive(EncounterData data)
        {
            foreach (var card in _liveCards)
            {
                if (card.Data == data)
                {
                    return true;
                }
            }

            return false;
        }

        private EncounterData DrawRegular()
        {
            if (_drawer.TryDraw(profileController.Health.IsAtFloor, out var card, profileController.Pressure,
                    profileController.AmbushGrace.IsActive))
            {
                return card;
            }

            Debug.LogWarning("FeedController: no drawable encounter in the region for the " +
                "current player state; drawing an undrawable one to avoid hanging.");
            return _drawer.DrawAny();
        }

        private void TrimBehind(int currentAbsoluteIndex)
        {
            while (currentAbsoluteIndex - _windowStartIndex > BehindKeep)
            {
                var oldest = _liveCards[0];
                _liveCards.RemoveAt(0);

                // Unparent immediately (rather than relying on deferred Destroy) so the
                // layout group's next reflow no longer counts this card.
                oldest.transform.SetParent(null);
                _committedCards.Remove(oldest);
                Destroy(oldest.gameObject);
                _windowStartIndex++;

                // Removing a card from the front shifts every remaining child up by one
                // page height in Content's local space; compensate so nothing visually jumps.
                var pos = _content.anchoredPosition;
                pos.y -= _pageHeight;
                _content.anchoredPosition = pos;
            }
        }

        private static RectTransform CreateStretchChild(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}

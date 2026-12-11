using DoomScroller.Feed;
using System.Threading.Tasks;
using DoomScroller.Inventory;
using DoomScroller.Network;
using System.Linq;
using UnityEngine;

namespace DoomScroller.Encounters
{
    // Coordinates the feed <-> encounter screens. A tap on a feed card (or its own
    // action button — see FeedCardView) commits straight into the encounter; there's no
    // separate preview/confirm step any more (that was EncounterDetailView, removed —
    // the card itself, plus its per-type action button, is the entire "are you sure").
    // Dungeon-type cards resolve in DungeonView (a multi-step, horizontally-paged run),
    // Tavern in VillageView (a swipeable hub of establishments — no combat, never
    // locks), everything else in the plain single-fight CombatResolutionView.
    public class EncounterFlowController : MonoBehaviour
    {
        [SerializeField] private FeedController feedController;
        [SerializeField] private ProfileController profileController;

        private CombatResolutionView _resolutionView;
        private DungeonView _dungeonView;
        private VillageView _villageView;
        private ResourceEncounterView _resourceEncounterView;
        private WanderingMerchantView _wanderingMerchantView;

        private ServerFightService _fights;
        private bool _pendingChecked;
        private bool _pendingChecking;
        private TaskCompletionSource<bool> _reloaded;

        // Created on first use: ServerSession.Client appears just after scene load.
        private ServerFightService Fights
        {
            get
            {
                if (_fights == null && ServerSession.Client != null)
                {
                    _fights = new ServerFightService(ServerSession.Client,
                        () => profileController.Settings.AutoConsumeRevivePotions, profileController.TakeServerRevision);
                    _resolutionView.BindServer(_fights, profileController);
                }

                return _fights;
            }
        }

        private void OnProfileLoaded()
        {
            _reloaded?.TrySetResult(true);
            if (!_pendingChecked && !_pendingChecking)
            {
                _ = CheckPendingFightAsync();
            }
        }

        // After the profile loads, replay a committed-but-unacknowledged fight before the
        // feed is usable (the feed stays hidden until it is shown and acknowledged).
        private async Task CheckPendingFightAsync()
        {
            var fights = Fights;
            if (fights == null)
            {
                return;
            }

            _pendingChecking = true;
            feedController.gameObject.SetActive(false);
            FightResponse pending;
            while (true)
            {
                pending = await fights.GetPendingAsync();
                if (pending.Ok)
                {
                    break;
                }

                // Reachable only through 014's Retry, which reloads the profile and raises Loaded.
                _reloaded = new TaskCompletionSource<bool>();
                profileController.ReportConnectionLost();
                await _reloaded.Task;
            }

            _pendingChecking = false;
            _pendingChecked = true;

            if (!pending.HasPending || pending.Result == null)
            {
                feedController.gameObject.SetActive(true);
                return;
            }

            var data = Resources.LoadAll<EncounterData>("Encounters").FirstOrDefault(e => e.Id == pending.EncounterId);
            if (data == null || (data.type != EncounterType.Enemy && data.type != EncounterType.Ambush && data.type != EncounterType.Boss))
            {
                Debug.LogWarning("[ServerFight] Pending fight for unknown encounter " + pending.EncounterId + "; acknowledging.");
                await fights.AcknowledgeAsync(pending.FightId);
                feedController.gameObject.SetActive(true);
                return;
            }

            _resolutionView.ShowPending(data, pending, profileController.Loadout, profileController.Progression,
                profileController.Health, profileController.Attributes, profileController.Settings, profileController.Wallet);
        }

        private void Awake()
        {
            var rect = (RectTransform)transform;
            _resolutionView = CombatResolutionView.Create(rect);
            _dungeonView = DungeonView.Create(rect);
            _villageView = VillageView.Create(rect);
            _resourceEncounterView = ResourceEncounterView.Create(rect);
            _wanderingMerchantView = WanderingMerchantView.Create(rect);

            feedController.EncounterSelected += OnEncounterSelected;
            profileController.Loaded += OnProfileLoaded;

            _resolutionView.ReturnToFeedRequested += OnBackToFeed;
            _resolutionView.ErrorRaised += ShowMessage;
            _resolutionView.EncounterWon += feedController.MarkWon;
            _resolutionView.EncounterLost += feedController.MarkLost;

            _dungeonView.ReturnToFeedRequested += OnBackToFeed;
            _dungeonView.EncounterWon += feedController.MarkWon;
            _dungeonView.EncounterLost += feedController.MarkLost;
            _dungeonView.EncounterAbandoned += feedController.MarkAbandoned;

            // The Village never fires Won/Lost/Abandoned — it's never locked, and
            // there's nothing to mark it with.
            _villageView.ReturnToFeedRequested += OnBackToFeed;

            _resourceEncounterView.ReturnToFeedRequested += OnBackToFeed;
            _resourceEncounterView.EncounterWon += feedController.MarkWon;

            // Never locked (no Won/Lost/Abandoned wiring), same as the Village — the
            // whole point is you can leave and come back.
            _wanderingMerchantView.ReturnToFeedRequested += OnBackToFeed;
        }

        private bool _enteringGate;
        private UnityEngine.UI.Text _toast;
        private float _toastUntil;

        // Region Gate cards are not a screen: Enter asks the server, then the feed teleports.
        private async Task EnterGateAsync(EncounterData gate)
        {
            if (_enteringGate)
            {
                return;
            }

            _enteringGate = true;
            try
            {
                var service = new RegionGateService(ServerSession.Client, profileController.Regions, profileController.Bosses,
                    profileController.TakeServerRevision);
                var result = await service.EnterAsync(gate);
                if (result.Status == GateEntryStatus.Error || result.Status == GateEntryStatus.NotOpen)
                {
                    ShowMessage(result.Message);
                }
            }
            finally
            {
                _enteringGate = false;
            }
        }

        // A short plain message over the feed (gate and boss errors). Styling is 062's.
        private void ShowMessage(string message)
        {
            Debug.LogWarning("[060] " + message);
            if (_toast == null)
            {
                var go = new GameObject("Message", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = new Vector2(0f, 0.85f);
                rect.anchorMax = new Vector2(1f, 0.95f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                _toast = go.AddComponent<UnityEngine.UI.Text>();
                _toast.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _toast.fontSize = 36;
                _toast.alignment = TextAnchor.MiddleCenter;
                _toast.color = Color.white;
                _toast.raycastTarget = false;
            }

            _toast.text = message;
            _toast.gameObject.SetActive(true);
            _toastUntil = Time.unscaledTime + 4f;
        }

        private void Update()
        {
            if (_toast != null && _toast.gameObject.activeSelf && Time.unscaledTime > _toastUntil)
            {
                _toast.gameObject.SetActive(false);
            }
        }

        private void OnEncounterSelected(EncounterData data)
        {
            if (data.type == EncounterType.RegionGate)
            {
                _ = EnterGateAsync(data);
                return;
            }

            // Committing: a real fight clears swipe pressure; the no-risk streak grows on
            // Treasure/Resource (rarer chests) or resets on a fight/Dungeon. Rewards are unaffected.
            profileController.Pressure.OnCommit(data);
            profileController.Streak.OnCommit(data.type);

            feedController.gameObject.SetActive(false);

            if (data.type == EncounterType.Dungeon)
            {
                _dungeonView.Show(data, profileController.Loadout, profileController.Progression,
                    profileController.Health, profileController.Attributes, profileController.Settings, profileController.Wallet);
            }
            else if (data.type == EncounterType.Tavern)
            {
                _villageView.Show(data, profileController.Loadout, profileController.Health, profileController.Wallet,
                    profileController.Attributes,
                    new UI.CrossroadsModel(profileController.Regions, profileController.Bosses));
            }
            else if (data.type == EncounterType.Resource)
            {
                _resourceEncounterView.Show(data, profileController.Loadout, profileController.Attributes, profileController.Settings, profileController.Health);
            }
            else if (data.type == EncounterType.WanderingMerchant)
            {
                _wanderingMerchantView.Show(data, profileController.Loadout, profileController.Wallet, profileController.Attributes);
            }
            else
            {
                _ = Fights; // binds the server to the resolution view before an Enemy/Ambush fight
                _resolutionView.Show(data, profileController.Loadout, profileController.Progression,
                    profileController.Health, profileController.Attributes, profileController.Settings, profileController.Wallet);
            }
        }

        private void OnBackToFeed()
        {
            _resolutionView.Hide();
            _dungeonView.Hide();
            _villageView.Hide();
            _resourceEncounterView.Hide();
            _wanderingMerchantView.Hide();
            feedController.gameObject.SetActive(true);
        }
    }
}

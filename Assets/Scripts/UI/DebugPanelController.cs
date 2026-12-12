#if UNITY_EDITOR || DEVELOPMENT_BUILD
using DoomScroller.Feed;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.UI
{
    // Dev-only in-game panel (Editor + development builds): a small "Debug" button on the
    // canvas that opens two buttons and a result line. Self-installs after scene load, so no
    // scene edit is needed and release builds never contain it. Logic is in
    // BorderlineOddsDebugActions; this only builds placeholder UI and calls it.
    public class DebugPanelController : MonoBehaviour
    {
        private FeedController _feed;
        private GameObject _panel;
        private Text _result;
        private Text _pressureLine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var feed = FindFirstObjectByType<FeedController>();
            var canvas = feed != null ? feed.GetComponentInParent<Canvas>() : null;
            if (canvas == null)
            {
                canvas = FindFirstObjectByType<Canvas>();
            }

            if (feed == null || canvas == null)
            {
                return;
            }

            var go = new GameObject("DebugPanel", typeof(RectTransform));
            go.transform.SetParent(canvas.rootCanvas.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.AddComponent<DebugPanelController>().Build(feed);
            rect.SetAsLastSibling();
        }

        private void Build(FeedController feed)
        {
            _feed = feed;
            var root = (RectTransform)transform;

            // Small toggle button, bottom-left, above the feed's bottom edge.
            MakeButton(root, "DebugButton", "Debug", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(24, 24), new Vector2(180, 90), TogglePanel);

            _panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var panelRect = (RectTransform)_panel.transform;
            panelRect.SetParent(root, false);
            panelRect.anchorMin = new Vector2(0, 0);
            panelRect.anchorMax = new Vector2(0, 0);
            panelRect.pivot = new Vector2(0, 0);
            panelRect.anchoredPosition = new Vector2(24, 130);
            panelRect.sizeDelta = new Vector2(700, 1000);
            _panel.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.07f, 0.95f);

            MakeButton(panelRect, "BorderlineButton", "Borderline Odds HP", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(640, 100), OnBorderline);
            MakeButton(panelRect, "PenaltyButton", "Apply Defeat Penalty", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -144), new Vector2(640, 100), OnPenalty);

            MakeButton(panelRect, "BossHpButton", "Set boss HP 10%", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -264), new Vector2(640, 100), () => _ = OnBossDebugAsync(false));
            MakeButton(panelRect, "DefeatBossButton", "Defeat boss (open gate)", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -384), new Vector2(640, 100), () => _ = OnBossDebugAsync(true));
            MakeButton(panelRect, "TravelNextButton", "Travel: next region", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -504), new Vector2(640, 100), OnTravelNext);

            MakeButton(panelRect, "ResetPressureButton", "Reset pressure", new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -624), new Vector2(640, 100), OnResetPressure);

            _pressureLine = MakeLabel(panelRect, "PressureLine", "", 30);
            var pressureRect = (RectTransform)_pressureLine.transform;
            pressureRect.anchorMin = new Vector2(0, 1);
            pressureRect.anchorMax = new Vector2(1, 1);
            pressureRect.pivot = new Vector2(0.5f, 1);
            pressureRect.anchoredPosition = new Vector2(0, -744);
            pressureRect.sizeDelta = new Vector2(-48, 50);

            _result = MakeLabel(panelRect, "Result", "", 30);
            var resultRect = (RectTransform)_result.transform;
            resultRect.anchorMin = Vector2.zero;
            resultRect.anchorMax = Vector2.one;
            resultRect.offsetMin = new Vector2(24, 24);
            resultRect.offsetMax = new Vector2(-24, -804);
            _result.alignment = TextAnchor.UpperLeft;

            _panel.SetActive(false);
        }

        private void Update()
        {
            if (_panel == null || !_panel.activeSelf)
            {
                return;
            }

            var profile = _feed.DebugProfile;
            _pressureLine.text = $"Pressure {profile.Pressure.Pressure} · quick {profile.Pressure.QuickPressure} · streak {profile.Streak.Count}"
                + $" · grace {profile.AmbushGrace.LifetimeCardsShown} life / {profile.AmbushGrace.SessionCardsShown} session, reset in {profile.AmbushGrace.MinutesUntilSessionReset():0} min";
        }

        private void OnResetPressure()
        {
            _feed.DebugProfile.Pressure.Reset();
            _result.text = "Swipe pressure cleared.";
        }

        private void TogglePanel() => _panel.SetActive(!_panel.activeSelf);

        private void OnBorderline()
        {
            var message = BorderlineOddsDebugActions.SetBorderlineHp(_feed, out _);
            _result.text = message;
            Debug.Log("Borderline Odds HP: " + message);
        }

        private void OnPenalty()
        {
            var message = BorderlineOddsDebugActions.ApplyPenalty(_feed);
            _result.text = message;
            Debug.Log("Apply Defeat Penalty: " + message);
        }

        // Online: the server's dev endpoints, then re-read the profile. Offline: the local boss
        // state. Targets the current region's boss.
        private async System.Threading.Tasks.Task OnBossDebugAsync(bool defeat)
        {
            var profile = _feed.DebugProfile;
            var boss = profile.Regions.Catalog.Find(profile.Regions.Current)?.boss;
            if (boss == null)
            {
                _result.text = "This region has no boss.";
                return;
            }

            var client = Network.ServerSession.Client;
            if (client == null)
            {
                _result.text = "Not connected.";
                return;
            }

            if (client.IsOffline)
            {
                if (defeat)
                {
                    var gateId = profile.Regions.Catalog.FindByBoss(boss.Id)?.gate?.Id;
                    profile.Regions.UnlockGateTarget(profile.Regions.Catalog.FindByBoss(boss.Id)?.gate);
                    profile.Bosses.RecordLocal(boss, gateId, true, 0);
                }
                else
                {
                    profile.Bosses.DebugSetHp(boss, Mathf.Max(1, boss.enemyHealth / 10));
                }

                _result.text = defeat ? "Boss defeated locally; gate open." : "Boss HP set to 10%.";
                return;
            }

            var ok = defeat
                ? await client.DebugDefeatBossAsync(boss.Id)
                : await client.DebugSetBossHpAsync(boss.Id, Mathf.Max(1, boss.enemyHealth / 10));
            if (!ok)
            {
                _result.text = "Server debug endpoint unavailable (needs DEBUG_ENDPOINTS=true).";
                return;
            }

            var wasOpen = profile.Bosses.IsGateOpen(profile.Regions.Catalog.Find(profile.Regions.Current).gate?.Id);
            await profile.RefreshBossStateAsync();
            var gate = profile.Regions.Catalog.Find(profile.Regions.Current).gate;
            if (defeat && gate != null && !wasOpen)
            {
                profile.Bosses.NotifyGateOpened(gate.Id);
            }

            _result.text = defeat ? "Boss defeated on the server; gate open." : "Boss HP set to 10%.";
        }

        private void OnTravelNext()
        {
            var regions = _feed.DebugProfile.Regions;
            _result.text = regions.TravelToNext()
                ? "Travelled to " + regions.Current
                : "No other unlocked region (use Unlock all regions).";
        }

        private static Text MakeLabel(Transform parent, string name, string content, int size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static void MakeButton(Transform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(1, 1, 1, 0.25f);
            go.GetComponent<Button>().onClick.AddListener(onClick);

            var text = MakeLabel(rect, "Label", label, 34);
            var labelRect = (RectTransform)text.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
        }
    }
}
#endif

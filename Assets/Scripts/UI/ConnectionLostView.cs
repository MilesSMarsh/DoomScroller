using DoomScroller.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.UI
{
    // Greybox full-screen blocker shown when the server can't be reached. Built at
    // runtime on the existing canvas; it is a sibling overlay, so the feed (and its
    // scroll position) is never touched, only covered. Retry re-runs the profile startup.
    public class ConnectionLostView : MonoBehaviour
    {
        private ConnectionLostModel _model;
        private Text _message;
        private GameObject _retryButton;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var profile = Object.FindFirstObjectByType<ProfileController>();
            if (profile == null)
            {
                return;
            }

            var canvas = profile.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var go = new GameObject("ConnectionLost", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var view = go.AddComponent<ConnectionLostView>();
            view.Build(profile);
        }

        private void Build(ProfileController profile)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var background = gameObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            background.raycastTarget = true; // swallows taps meant for the feed/Village

            var layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 40;
            layout.padding = new RectOffset(60, 60, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            _message = CreateLabel(rect, "Message", "Can't reach the server", 56, FontStyle.Bold);
            _retryButton = CreateButton(rect, "RetryButton", "Retry", Retry);

            _model = new ConnectionLostModel(profile.RunStartupAsync, () => profile.IsLoaded);
            _model.Changed += Refresh;
            profile.ConnectionLost += _model.OnConnectionLost;
            Refresh();
        }

        private async void Retry()
        {
            await _model.RetryAsync();
        }

        private void Refresh()
        {
            var state = _model.State;
            var visible = state != ConnectionLostState.Hidden;
            GetComponent<Image>().enabled = visible;
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(visible);
            }

            _message.text = state == ConnectionLostState.Connecting ? "Connecting..." : "Can't reach the server";
            _retryButton.SetActive(state == ConnectionLostState.Lost);
            if (visible)
            {
                transform.SetAsLastSibling();
            }
        }

        private static Text CreateLabel(Transform parent, string name, string content, int fontSize, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = content;
            go.AddComponent<LayoutElement>().preferredHeight = fontSize + 40;
            return text;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = new Color(1, 1, 1, 0.15f);
            go.AddComponent<LayoutElement>().preferredHeight = 120;
            go.AddComponent<Button>().onClick.AddListener(() => onClick());

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var text = labelGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 40;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
            return go;
        }
    }
}

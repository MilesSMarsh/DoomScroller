using DoomScroller.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.UI
{
    // Persistent top bar, parented directly on the Canvas (not nested inside Feed or any
    // other screen's own runtime-built hierarchy) so its render/raycast order can't lose a
    // sibling-index race with whatever those screens construct in their own Awake(). Always
    // on top and always visible, including while scrolling the feed.
    public class NavBarController : MonoBehaviour
    {
        // Bumped from 120 for mobile legibility (bigger progression/health text needs more
        // vertical room), then from 148 to fold in the 20px of top-padding every screen
        // used to add beyond this — that gap exposed a sliver of each screen's own
        // background color as a visibly separate, slightly-lighter grey band under the
        // bar instead of reading as one solid nav bar. Every other screen reads this
        // constant for its own top padding, so they all pick up the room automatically.
        public const int Height = 168;

        [SerializeField] private ProfileController profileController;

        private Text _progressionText;
        private Text _healthText;
        private string _lastHealthText;

        private void Awake()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0, Height);
            rect.anchoredPosition = Vector2.zero;

            var background = gameObject.AddComponent<Image>();
            UiKitTheme.StyleSliced(background, UiKit.Theme.panel, UiKit.Theme.navBar);

            _progressionText = CreateLabel(rect, "Progression", "", TextAnchor.MiddleLeft, new Vector2(0, 0.5f),
                new Vector2(0.6f, 1), new Vector2(32, 0), Vector2.zero);

            _healthText = CreateLabel(rect, "Health", "", TextAnchor.MiddleLeft, new Vector2(0, 0),
                new Vector2(0.6f, 0.5f), new Vector2(32, 0), Vector2.zero);
            _healthText.fontSize = UiKit.Theme.captionSize;

            CreateButton(rect, "ProfileButton", "Profile", () => profileController.Open(), 0);

            // Guarantee top rendering regardless of what other controllers do in their own
            // Awake() (this is exactly the ordering bug that hid the old corner button).
            rect.SetAsLastSibling();
        }

        private void Start()
        {
            // Deferred to Start(): Awake() order between components on different GameObjects
            // isn't guaranteed, so reading profileController.Progression here could run before
            // ProfileController.Awake() has created it. Start() is guaranteed to run only after
            // every component's Awake() in the scene has completed.
            profileController.Progression.Changed += RefreshProgressionText;
            profileController.Health.Changed += RefreshHealthText;
            profileController.Wallet.Changed += RefreshProgressionText;
            RefreshProgressionText();
            RefreshHealthText();
        }

        private void Update()
        {
            // Health regenerates purely from real time (ProfileController.Update() drives
            // the actual tick); keep the always-visible countdown live without needing an
            // explicit event for every passing second.
            RefreshHealthText();
        }

        private void RefreshProgressionText()
        {
            var progression = profileController.Progression;
            var gold = profileController.Wallet.Gold;
            _progressionText.text = $"Lv.{progression.Level} · {progression.CurrentXp}/{progression.XpToNextLevel} XP · {gold}g";
        }

        private void RefreshHealthText()
        {
            // This is the persistent max-HP ceiling only — never touched mid-fight
            // (see CombatSimulator/CombatPlaybackView), so it only ever changes right
            // after a fight ends (a defeat penalty or a max-health potion) or on its
            // own regen tick, not live while one is playing out.
            // A percent, not a fraction — this is what you'll actually walk into the
            // next encounter with, relative to your true ceiling.
            var health = profileController.Health;
            var percent = health.TrueMaxHealth > 0
                ? Mathf.RoundToInt(100f * health.CurrentMaxHealth / health.TrueMaxHealth)
                : 0;

            string text;
            Color color;
            if (health.CurrentMaxHealth < health.TrueMaxHealth)
            {
                var seconds = Mathf.CeilToInt(health.SecondsUntilFullHealth());
                text = $"HP {percent}% · full in {seconds / 60}:{seconds % 60:D2}";
                color = UiKit.Theme.hpLow;
            }
            else
            {
                text = $"HP {percent}%";
                color = UiKit.Theme.text;
            }

            // This runs every Update() (the countdown needs to tick live) — but Text.text/
            // color assignment always dirties the Canvas for a rebuild regardless of
            // whether the value actually changed, so skip it entirely on the (vast
            // majority of) frames where the displayed string is identical to last frame.
            if (text == _lastHealthText)
            {
                return;
            }

            _lastHealthText = text;
            _healthText.text = text;
            _healthText.color = color;
        }

        private static Text CreateLabel(Transform parent, string name, string content, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var text = go.AddComponent<Text>();
            var theme = UiKit.Theme;
            theme.StyleText(text, 36, FontStyle.Bold, theme.text);
            text.alignment = alignment;
            // A wider face must never drop the line in these fixed-height halves of the bar.
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = content;
            return text;
        }

        // index 0 sits flush against the right edge; each higher index sits one
        // button-width-plus-gap further left, so buttons read left-to-right in call
        // order without needing a layout group for just two fixed-size items.
        private static void CreateButton(Transform parent, string name, string label, System.Action onClick, int index)
        {
            const float width = 200f;
            const float gap = 16f;

            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(1, 0.5f);
            rect.anchorMax = new Vector2(1, 0.5f);
            rect.pivot = new Vector2(1, 0.5f);
            rect.anchoredPosition = new Vector2(-24 - index * (width + gap), 0);
            rect.sizeDelta = new Vector2(width, 104);

            var image = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            var theme = UiKit.Theme;
            theme.StyleButton(button, image, theme.primary);
            button.onClick.AddListener(() => onClick());

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(rect, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var labelText = labelGo.AddComponent<Text>();
            theme.StyleText(labelText, theme.labelSize, FontStyle.Bold, theme.text);
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.text = label;
        }
    }
}

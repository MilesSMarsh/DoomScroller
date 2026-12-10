using DoomScroller.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.UI
{
    // Greybox blocking account screen (register / log in), built at runtime on the canvas
    // like ConnectionLostView. A sibling overlay: the feed is only covered, never touched,
    // so its scroll position survives. No Close or skip. Elements are plain and named so the
    // kit pass (042) can restyle them without changing behaviour.
    public class AccountScreenView : MonoBehaviour
    {
        private AccountScreenModel _model;
        private InputField _username;
        private InputField _password;
        private Text _error;
        private Button _registerButton;
        private Button _loginButton;
        private Image _background;
        private GameObject _content;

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

            var go = new GameObject("AccountScreen", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.AddComponent<AccountScreenView>().Build(profile);
        }

        private void Build(ProfileController profile)
        {
            Stretch((RectTransform)transform);
            _background = gameObject.AddComponent<Image>();
            _background.color = UiKit.Theme.background;
            _background.raycastTarget = true; // swallows taps meant for the feed

            // Content lives inside the safe area, anchored to the upper part so a phone
            // keyboard (which rises from the bottom) doesn't cover the fields.
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(transform, false);
            Stretch((RectTransform)contentGo.transform);
            contentGo.AddComponent<SafeAreaController>();
            _content = contentGo;

            var layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 28;
            layout.padding = new RectOffset(60, 60, 220, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var root = (RectTransform)contentGo.transform;
            var theme = UiKit.Theme;
            var title = CreateLabel(root, "Title", "Doom Scroller", theme.titleSize, FontStyle.Bold, 110);
            theme.StyleText(title, theme.titleSize, FontStyle.Bold, theme.accent, true);
            _username = CreateInput(root, "UsernameField", "Username", false);
            _password = CreateInput(root, "PasswordField", "Password", true);
            _error = CreateLabel(root, "ErrorText", "", theme.labelSize, FontStyle.Normal, 100);
            _error.color = theme.danger;
            _registerButton = CreateButton(root, "RegisterButton", "Create account", Register);
            _loginButton = CreateButton(root, "LoginButton", "Log in", Login);
            var notice = CreateLabel(root, "NoticeText", "Password reset isn't available during testing. Remember your password.", theme.captionSize, FontStyle.Italic, 110);
            notice.color = theme.mutedText;

            _model = new AccountScreenModel(profile.RegisterAsync, profile.LoginAsync);
            _model.Changed += Refresh;
            profile.AccountStateChanged += _model.OnAccountState;
            _model.OnAccountState(profile.AccountState);
        }

        private async void Register()
        {
            await _model.RegisterAsync(_username.text, _password.text);
        }

        private async void Login()
        {
            await _model.LoginAsync(_username.text, _password.text);
        }

        private void Refresh()
        {
            _background.enabled = _model.Visible;
            _content.SetActive(_model.Visible);
            _error.text = _model.Error;
            _registerButton.interactable = !_model.Busy;
            _loginButton.interactable = !_model.Busy;
            _username.interactable = !_model.Busy;
            _password.interactable = !_model.Busy;
            if (_model.Visible)
            {
                transform.SetAsLastSibling();
            }
            else
            {
                _password.text = "";
            }
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Text CreateLabel(Transform parent, string name, string content, int fontSize, FontStyle style, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            var theme = UiKit.Theme;
            theme.StyleText(text, fontSize, style, theme.text);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            theme.FitRow(go.AddComponent<LayoutElement>(), height);
            return text;
        }

        private static InputField CreateInput(Transform parent, string name, string placeholder, bool password)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var theme = UiKit.Theme;
            UiKitTheme.StyleSliced(go.AddComponent<Image>(), theme.inputField, theme.input);
            go.AddComponent<LayoutElement>().preferredHeight = 120;

            var textRect = CreateChildText(go.transform, "Text", "", theme.text, FontStyle.Normal);
            var placeholderRect = CreateChildText(go.transform, "Placeholder", placeholder, theme.placeholderText, FontStyle.Italic);

            var field = go.AddComponent<InputField>();
            field.textComponent = textRect;
            field.placeholder = placeholderRect;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 64;
            if (password)
            {
                field.contentType = InputField.ContentType.Password;
            }
            else
            {
                field.contentType = InputField.ContentType.Standard;
            }

            return field;
        }

        private static Text CreateChildText(Transform parent, string name, string content, Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            Stretch(rect);
            rect.offsetMin = new Vector2(24, 8);
            rect.offsetMax = new Vector2(-24, -8);
            var text = go.AddComponent<Text>();
            var theme = UiKit.Theme;
            theme.StyleText(text, theme.buttonSize, style, color);
            text.alignment = TextAnchor.MiddleLeft;
            text.text = content;
            text.supportRichText = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            go.AddComponent<LayoutElement>().preferredHeight = 120;
            var button = go.AddComponent<Button>();
            var theme = UiKit.Theme;
            theme.StyleButton(button, image, theme.primary);
            button.onClick.AddListener(() => onClick());

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)labelGo.transform);
            var text = labelGo.AddComponent<Text>();
            theme.StyleText(text, theme.buttonSize, FontStyle.Bold, theme.text);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = label;
            return button;
        }
    }
}

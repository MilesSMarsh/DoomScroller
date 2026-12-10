using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.UI
{
    // Styles a kit prefab from the active theme when it is instantiated.
    public class UiKitElement : MonoBehaviour
    {
        public enum Role { Button, Panel, Card, InputField, Header }

        public Role role;

        private void Awake() => Apply(UiKit.Theme);

        public void Apply(UiKitTheme theme)
        {
            var image = GetComponent<Image>();
            switch (role)
            {
                case Role.Button:
                    theme.StyleButton(GetComponent<Button>(), image, theme.primary);
                    theme.StyleText(GetComponentInChildren<Text>(true), theme.buttonSize, FontStyle.Bold, theme.text);
                    break;
                case Role.Panel:
                    UiKitTheme.StyleSliced(image, theme.panel, theme.surface);
                    break;
                case Role.Card:
                    UiKitTheme.StyleSliced(image, theme.card, theme.surface);
                    break;
                case Role.InputField:
                    UiKitTheme.StyleSliced(image, theme.inputField, theme.input);
                    var field = GetComponent<InputField>();
                    theme.StyleText((Text)field.textComponent, theme.buttonSize, FontStyle.Normal, theme.text);
                    theme.StyleText((Text)field.placeholder, theme.buttonSize, FontStyle.Italic, theme.placeholderText);
                    break;
                case Role.Header:
                    theme.StyleText(GetComponent<Text>(), theme.titleSize, FontStyle.Bold, theme.accent, true);
                    break;
            }
        }
    }
}

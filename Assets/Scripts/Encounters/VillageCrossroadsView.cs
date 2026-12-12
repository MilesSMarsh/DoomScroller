using System;
using DoomScroller.Progression;
using DoomScroller.UI;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.Encounters
{
    // One establishment in the Village (see VillageView): lists every region and travels to
    // any unlocked one. VillageView hides the whole page until CrossroadsModel.IsAvailable.
    // Rows come from CrossroadsModel; this view only renders them.
    public class VillageCrossroadsView : MonoBehaviour
    {
        private RectTransform _rows;
        private CrossroadsModel _model;

        // Raised after a successful travel; VillageView closes itself and returns to the feed.
        public event Action Travelled;

        public static VillageCrossroadsView Create(Transform parent)
        {
            var go = new GameObject("Crossroads", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var view = go.AddComponent<VillageCrossroadsView>();
            view._rows = (RectTransform)go.transform;

            return view;
        }

        public void Show(CrossroadsModel model)
        {
            _model = model;
            Rebuild();
        }

        private void Rebuild()
        {
            for (var i = _rows.childCount - 1; i >= 0; i--)
            {
                var child = _rows.GetChild(i);
                child.SetParent(null);
                Destroy(child.gameObject);
            }

            var subtitle = CreateText(_rows, "Subtitle", UiKit.Theme.labelSize, FontStyle.Italic,
                UiKit.Theme.subtitleText, TextAnchor.MiddleCenter);
            subtitle.text = "Where to next?";
            UiKit.Theme.FitRow(subtitle.gameObject.AddComponent<LayoutElement>(), 60);

            foreach (var row in _model.Rows())
            {
                BuildRow(row);
            }
        }

        private void BuildRow(RegionRow row)
        {
            var theme = UiKit.Theme;
            var go = new GameObject("Row_" + row.Id, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_rows, false);
            UiKitTheme.StyleSliced(go.AddComponent<Image>(), theme.card,
                row.State == RegionRowState.Locked ? theme.crossroadsLockedRow : theme.rowSurface);
            theme.FitRow(go.AddComponent<LayoutElement>(), 130);

            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(28, 20, 12, 12);
            h.spacing = 16;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            var textGo = new GameObject("Texts", typeof(RectTransform));
            textGo.transform.SetParent(rect, false);
            textGo.AddComponent<LayoutElement>().flexibleWidth = 1;
            var v = textGo.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var locked = row.State == RegionRowState.Locked;
            var name = CreateText((RectTransform)textGo.transform, "Name", theme.labelSize, FontStyle.Bold,
                locked ? theme.captionText : theme.text, TextAnchor.MiddleLeft);
            name.text = row.Name;
            if (!string.IsNullOrEmpty(row.Label))
            {
                var label = CreateText((RectTransform)textGo.transform, "Label", theme.captionSize, FontStyle.Normal,
                    theme.captionText, TextAnchor.MiddleLeft);
                label.text = row.Label;
            }

            if (!string.IsNullOrEmpty(row.Extra))
            {
                var extra = CreateText((RectTransform)textGo.transform, "Extra", theme.captionSize, FontStyle.Normal,
                    theme.statusText, TextAnchor.MiddleLeft);
                extra.text = row.Extra;
            }

            if (row.State == RegionRowState.Current)
            {
                var marker = CreateText(rect, "CurrentMarker", theme.captionSize, FontStyle.Bold, theme.crossroadsCurrentMarker,
                    TextAnchor.MiddleRight);
                marker.text = "You are here";
                marker.gameObject.AddComponent<LayoutElement>().minWidth = 220;
            }
            else if (row.CanTravel)
            {
                var id = row.Id;
                var button = CreateButton(rect, "TravelButton", "Travel", () => Travel(id));
                var le = button.gameObject.AddComponent<LayoutElement>();
                le.minWidth = 220;
                le.preferredWidth = 220;
            }
        }

        private void Travel(string id)
        {
            if (_model.Travel(id))
            {
                Travelled?.Invoke();
            }
        }

        private static Text CreateText(RectTransform parent, string name, int size, FontStyle style, Color color,
            TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            UiKit.Theme.StyleText(text, size, style, color);
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Button CreateButton(RectTransform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
        {
            var theme = UiKit.Theme;
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            theme.StyleButton(button, image, theme.primary);
            button.onClick.AddListener(onClick);
            var text = CreateText((RectTransform)go.transform, "Label", theme.buttonSize, FontStyle.Bold,
                theme.text, TextAnchor.MiddleCenter);
            text.text = label;
            var tr = (RectTransform)text.transform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            return button;
        }
    }
}

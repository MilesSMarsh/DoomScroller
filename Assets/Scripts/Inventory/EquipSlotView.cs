using System;
using DoomScroller.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DoomScroller.Inventory
{
    // One equip-slot cell in the cluster: a square icon (item color, or empty) with the
    // slot name / item title / stat stacked beside it. Tapping opens EquipSlotDetailView
    // for this slot (equipping itself happens there, via tap-to-equip — see that view).
    public class EquipSlotView : MonoBehaviour, IPointerClickHandler
    {
        private const float IconSize = 112f;

        private Image _background;
        private GearRowFactory.Row _row;

        public EquipmentSlotType SlotType { get; private set; }
        public event Action<EquipmentSlotType> Tapped;

        public static EquipSlotView Create(Transform parent, EquipmentSlotType slotType)
        {
            var go = new GameObject($"EquipSlot_{slotType}", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);

            var view = go.AddComponent<EquipSlotView>();
            view.SlotType = slotType;

            view._background = go.AddComponent<Image>();
            UiKitTheme.StyleSliced(view._background, UiKit.Theme.panel, EmptyBackgroundColor);

            view._row = GearRowFactory.Create(rect, IconSize, 24, 32, 26);
            view._row.CaptionText.text = ItemCategoryInfo.SlotLabel(slotType);

            view.Refresh(null, null);
            return view;
        }

        private static Color EmptyBackgroundColor => UiKit.Theme.surface;
        private static Color EmptyIconColor => UiKit.Theme.portraitPlaceholder;
        private static Color LockedBackgroundColor => UiKit.Theme.slotLocked;
        private static Color LockedIconColor => UiKit.Theme.slotLockedIcon;

        // lockedBy is the two-handed weapon equipped in the OTHER hand, if any — non-null
        // means this slot can't hold anything right now (see PlayerLoadout.GetLockingTwoHandedWeapon).
        public void Refresh(ItemData equipped, ItemData lockedBy)
        {
            if (lockedBy != null)
            {
                GearRowFactory.SetIcon(_row, null, LockedIconColor, null);
                _row.TitleText.text = "Locked";
                _row.StatText.text = $"{lockedBy.title} (2H)";
                _background.color = LockedBackgroundColor;
            }
            else if (equipped == null)
            {
                GearRowFactory.SetIcon(_row, null, EmptyIconColor, null);
                _row.TitleText.text = "Empty";
                _row.StatText.text = "tap to equip";
                _background.color = EmptyBackgroundColor;
            }
            else
            {
                GearRowFactory.SetIcon(_row, equipped.icon, equipped.itemColor, equipped.rarity);
                _row.TitleText.text = equipped.title;
                _row.StatText.text = equipped.isTwoHanded
                    ? $"{equipped.StatLabel} {equipped.powerValue} (2H)"
                    : $"{equipped.StatLabel} {equipped.powerValue}";
                var tint = equipped.itemColor;
                tint.a = 0.25f;
                _background.color = tint;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Tapped?.Invoke(SlotType);
        }
    }
}

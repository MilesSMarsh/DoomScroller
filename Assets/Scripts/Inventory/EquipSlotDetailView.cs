using System;
using System.Linq;
using DoomScroller.UI;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.Inventory
{
    // Full-screen "pick gear for one slot" panel — replaces the earlier bottom-sheet
    // overlay, which covered and blocked the lower equip slots and had a drag-and-drop
    // ghost-icon cleanup bug. Shows the currently-equipped item at the top (with an
    // Unequip button — a slot can be left empty) and every other item for just this slot
    // below as a tap-to-equip list, each with its own Delete button (confirmed via a
    // dialog before anything is actually removed).
    public class EquipSlotDetailView : MonoBehaviour
    {
        private const float IconSize = 130f;

        public event Action BackRequested;

        private PlayerLoadout _loadout;
        private EquipmentSlotType _slotType;
        private Text _titleText;
        private GearRowFactory.Row _equippedRow;
        private GameObject _unequipButton;
        private RectTransform _listContainer;
        private GameObject _confirmDialogGo;
        private Text _confirmMessageText;
        private Action _pendingConfirmAction;

        public static EquipSlotDetailView Create(Transform parent, PlayerLoadout loadout)
        {
            var go = new GameObject("EquipSlotDetail", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var background = go.AddComponent<Image>();
            background.color = UiKit.Theme.background;

            var layoutGroup = go.AddComponent<VerticalLayoutGroup>();
            // Left/right/bottom padding moves onto the scroll Content below — only the
            // nav-bar clearance belongs on the root, since that's fixed regardless of
            // scroll position.
            layoutGroup.padding = new RectOffset(0, 0, NavBarController.Height, 0);
            layoutGroup.spacing = 12;
            layoutGroup.childAlignment = TextAnchor.UpperCenter;
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = false;
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;

            var view = go.AddComponent<EquipSlotDetailView>();
            view._loadout = loadout;

            // Scrollable body: the "Other Options" list grows without bound as more items
            // land in this slot over time (rewards etc.), so this panel scrolls instead of
            // clipping. Back stays pinned below, outside the scroll area.
            var content = ScrollAreaFactory.Create(rect, new RectOffset(40, 40, 0, 40), 12);

            view._titleText = CreateLabel(content, "Title", "", 60, FontStyle.Bold);
            UiKit.Theme.StyleText(view._titleText, 60, FontStyle.Bold, UiKit.Theme.accent, true);

            var equippedHeight = GearRowFactory.RowHeight(208, 244);

            CreateLabel(content, "EquippedHeader", "Equipped", 30, FontStyle.Italic);

            var equippedRowGo = new GameObject("EquippedRow", typeof(RectTransform));
            equippedRowGo.transform.SetParent(content, false);
            SetFixedSize(equippedRowGo.AddComponent<LayoutElement>(), -1, equippedHeight);
            var equippedRowLayout = equippedRowGo.AddComponent<HorizontalLayoutGroup>();
            equippedRowLayout.spacing = 12;
            equippedRowLayout.childForceExpandWidth = false;
            equippedRowLayout.childForceExpandHeight = false;
            equippedRowLayout.childControlWidth = true;
            equippedRowLayout.childControlHeight = true;

            var equippedContentGo = new GameObject("EquippedContent", typeof(RectTransform));
            equippedContentGo.transform.SetParent(equippedRowGo.transform, false);
            UiKitTheme.StyleSliced(equippedContentGo.AddComponent<Image>(), UiKit.Theme.panel, UiKit.Theme.surfaceRaised);
            var equippedContentLayout = equippedContentGo.AddComponent<LayoutElement>();
            equippedContentLayout.minWidth = 0;
            equippedContentLayout.preferredWidth = 0;
            equippedContentLayout.flexibleWidth = 1;
            equippedContentLayout.minHeight = equippedHeight;
            equippedContentLayout.preferredHeight = equippedHeight;
            equippedContentLayout.flexibleHeight = 0;
            view._equippedRow = GearRowFactory.Create(equippedContentGo.transform, IconSize, 26, 40, 32);

            view._unequipButton = CreateActionButton(equippedRowGo.transform, "UnequipButton", "Unequip", 200, equippedHeight,
                UiKit.Theme.unequipButton, () =>
                {
                    view._loadout.Unequip(view._slotType);
                    view.Refresh();
                });

            CreateLabel(content, "ListHeader", "Other Options", 30, FontStyle.Italic);

            var listGo = new GameObject("List", typeof(RectTransform));
            view._listContainer = (RectTransform)listGo.transform;
            view._listContainer.SetParent(content, false);
            var listLayout = listGo.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 10;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;

            CreateButton(rect, "BackButton", "Back", () => view.BackRequested?.Invoke());

            // Created last so it renders on top of everything else in this screen.
            view._confirmDialogGo = CreateConfirmDialog(rect, view);

            go.SetActive(false);
            return view;
        }

        public void Show(EquipmentSlotType slotType)
        {
            _slotType = slotType;
            gameObject.SetActive(true);
            HideConfirmDialog();
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Refresh()
        {
            _titleText.text = ItemCategoryInfo.SlotLabel(_slotType);

            var lockedBy = _loadout.GetLockingTwoHandedWeapon(_slotType);
            var equipped = _loadout.GetEquipped(_slotType);
            _equippedRow.CaptionText.text = ItemCategoryInfo.SlotLabel(_slotType);

            if (lockedBy != null)
            {
                GearRowFactory.SetIcon(_equippedRow, null, UiKit.Theme.slotLockedIcon, null);
                _equippedRow.TitleText.text = "Locked";
                _equippedRow.StatText.text = $"{lockedBy.title} needs both hands";
                _unequipButton.SetActive(false);
            }
            else if (equipped == null)
            {
                GearRowFactory.SetIcon(_equippedRow, null, UiKit.Theme.portraitPlaceholder, null);
                _equippedRow.TitleText.text = "Empty";
                _equippedRow.StatText.text = "pick one below";
                _unequipButton.SetActive(false);
            }
            else
            {
                GearRowFactory.SetIcon(_equippedRow, equipped.icon, equipped.itemColor, equipped.rarity);
                GearRowFactory.SetWeaponDetail(_equippedRow, equipped);
                _equippedRow.TitleText.text = equipped.title;
                _equippedRow.StatText.text = equipped.isTwoHanded
                    ? $"{equipped.StatLabel} {equipped.powerValue} (2H)"
                    : $"{equipped.StatLabel} {equipped.powerValue}";
                _unequipButton.SetActive(true);
            }

            RebuildList(equipped, lockedBy);
        }

        private void RebuildList(ItemData equipped, ItemData lockedBy)
        {
            for (var i = _listContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_listContainer.GetChild(i).gameObject);
            }

            if (lockedBy != null)
            {
                CreateLabel(_listContainer, "LockedMessage",
                    $"Unequip \"{lockedBy.title}\" to free this hand — it's a two-handed weapon.",
                    28, FontStyle.Normal);
                return;
            }

            // Only items for this exact slot — the earlier universal grid showing
            // everything was confusing and made drops easy to misfire. The one
            // exception is a hand slot, where GetInventory itself already returns
            // every owned weapon/shield regardless of which hand it's nominally in —
            // see PlayerLoadout.GetInventory.
            var options = _loadout.GetInventory(_slotType).Where(i => i != equipped).ToList();
            if (options.Count == 0)
            {
                CreateLabel(_listContainer, "NoOptions", "No other items for this slot yet", 28, FontStyle.Normal);
                return;
            }

            foreach (var item in options)
            {
                CreateOptionRow(_listContainer, item);
            }
        }

        private void CreateOptionRow(Transform parent, ItemData item)
        {
            var rowGo = new GameObject($"Option_{item.title}", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var optionHeight = GearRowFactory.RowHeight(186, 222);
            SetFixedSize(rowGo.AddComponent<LayoutElement>(), -1, optionHeight);
            var rowLayout = rowGo.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 12;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;

            // Every item shown here is, by construction, not equipped in *this* slot
            // (RebuildList already excludes the equipped one) — but for a hand slot it
            // may still be equipped in the *other* hand, in which case Delete silently
            // no-ops via RemoveFromInventory's own "refuse if equipped anywhere" guard.
            var equipAreaGo = new GameObject("EquipArea", typeof(RectTransform));
            equipAreaGo.transform.SetParent(rowGo.transform, false);
            UiKitTheme.StyleSliced(equipAreaGo.AddComponent<Image>(), UiKit.Theme.panel, UiKit.Theme.rowSurface);
            var equipAreaLayout = equipAreaGo.AddComponent<LayoutElement>();
            equipAreaLayout.minWidth = 0;
            equipAreaLayout.preferredWidth = 0;
            equipAreaLayout.flexibleWidth = 1;
            equipAreaLayout.minHeight = optionHeight;
            equipAreaLayout.preferredHeight = optionHeight;
            equipAreaLayout.flexibleHeight = 0;
            var equipButton = equipAreaGo.AddComponent<Button>();
            equipButton.onClick.AddListener(() =>
            {
                // Tap to equip, then refresh in place — this item moves to the top,
                // whatever was equipped before reappears in the list below. Always
                // targets this screen's own slot explicitly — for a hand slot, the
                // item's own slotType is no longer a reliable "where" (see
                // PlayerLoadout.Equip).
                _loadout.Equip(item, _slotType);
                Refresh();
            });

            var row = GearRowFactory.Create(equipAreaGo.transform, IconSize, 24, 32, 28);
            GearRowFactory.SetIcon(row, item.icon, item.itemColor, item.rarity);
            GearRowFactory.SetWeaponDetail(row, item);
            // A weapon/shield's own slotType no longer means anything until equipped
            // (both hands browse the same pool — see GetInventory), so its caption
            // shows handedness instead; every other category is still genuinely pinned
            // to one slot, so its caption keeps naming that slot.
            row.CaptionText.text = item.category == ItemCategory.Weapon || item.category == ItemCategory.Shield
                ? (item.isTwoHanded ? "Two-Handed" : "One-Handed")
                : ItemCategoryInfo.SlotLabel(item.slotType);
            row.TitleText.text = item.title;
            row.StatText.text = item.isTwoHanded
                ? $"{item.StatLabel} {item.powerValue} (2H) — tap to equip"
                : $"{item.StatLabel} {item.powerValue} — tap to equip";

            CreateActionButton(rowGo.transform, "DeleteButton", "Delete", 160, optionHeight,
                UiKit.Theme.deleteButton, () => ShowDeleteConfirm(item));
        }

        private void ShowDeleteConfirm(ItemData item)
        {
            _pendingConfirmAction = () =>
            {
                _loadout.RemoveFromInventory(item);
                Refresh();
            };
            _confirmMessageText.text = $"Delete \"{item.title}\"?\nThis can't be undone.";
            _confirmDialogGo.SetActive(true);
        }

        private void HideConfirmDialog()
        {
            _pendingConfirmAction = null;
            _confirmDialogGo.SetActive(false);
        }

        private static GameObject CreateConfirmDialog(Transform parent, EquipSlotDetailView view)
        {
            var overlayGo = new GameObject("ConfirmDialog", typeof(RectTransform));
            var overlayRect = (RectTransform)overlayGo.transform;
            overlayRect.SetParent(parent, false);
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            // The root panel's VerticalLayoutGroup (childControlHeight/Width=true) would
            // otherwise seize this child on activation and collapse it into the vertical
            // stack instead of leaving it as a full-screen overlay — verified live via
            // RectTransform dump (anchors collapsed to a zero-height point after Show()).
            overlayGo.AddComponent<LayoutElement>().ignoreLayout = true;
            // Opaque enough to read as a modal, and its own raycastTarget blocks taps on
            // whatever's behind it while the dialog is up.
            overlayGo.AddComponent<Image>().color = UiKit.Theme.dialogScrim;

            var boxGo = new GameObject("Box", typeof(RectTransform));
            var boxRect = (RectTransform)boxGo.transform;
            boxRect.SetParent(overlayRect, false);
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.sizeDelta = new Vector2(760, 340);
            UiKitTheme.StyleSliced(boxGo.AddComponent<Image>(), UiKit.Theme.panel, UiKit.Theme.dialog);

            var boxLayout = boxGo.AddComponent<VerticalLayoutGroup>();
            boxLayout.padding = new RectOffset(32, 32, 28, 28);
            boxLayout.spacing = 20;
            boxLayout.childAlignment = TextAnchor.MiddleCenter;
            boxLayout.childForceExpandWidth = true;
            boxLayout.childForceExpandHeight = false;
            boxLayout.childControlWidth = true;
            boxLayout.childControlHeight = true;

            view._confirmMessageText = CreateLabel(boxRect, "Message", "", 34, FontStyle.Normal);
            SetFixedSize(view._confirmMessageText.GetComponent<LayoutElement>(), -1, 120);

            var buttonRowGo = new GameObject("ButtonRow", typeof(RectTransform));
            buttonRowGo.transform.SetParent(boxRect, false);
            SetFixedSize(buttonRowGo.AddComponent<LayoutElement>(), -1, 90);
            var buttonRowLayout = buttonRowGo.AddComponent<HorizontalLayoutGroup>();
            buttonRowLayout.spacing = 16;
            buttonRowLayout.childForceExpandWidth = false;
            buttonRowLayout.childForceExpandHeight = false;
            buttonRowLayout.childControlWidth = true;
            buttonRowLayout.childControlHeight = true;

            CreateActionButton(buttonRowGo.transform, "CancelButton", "Cancel", 340, 90,
                UiKit.Theme.primary, () => view.HideConfirmDialog());
            CreateActionButton(buttonRowGo.transform, "ConfirmButton", "Delete", 340, 90,
                UiKit.Theme.confirmDeleteButton, () =>
                {
                    view._pendingConfirmAction?.Invoke();
                    view.HideConfirmDialog();
                });

            overlayGo.SetActive(false);
            return overlayGo;
        }

        private static void SetFixedSize(LayoutElement layoutElement, float width, float height)
        {
            if (width >= 0)
            {
                layoutElement.minWidth = width;
                layoutElement.preferredWidth = width;
                layoutElement.flexibleWidth = 0;
            }

            if (height >= 0)
            {
                layoutElement.minHeight = height;
                layoutElement.preferredHeight = height;
                layoutElement.flexibleHeight = 0;
            }
        }

        private static Text CreateLabel(Transform parent, string name, string content, int fontSize, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            UiKit.Theme.StyleText(text, fontSize, style, UiKit.Theme.text);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;

            GearRowFactory.FitTextRow(go.AddComponent<LayoutElement>(), fontSize + 24, fontSize);

            return text;
        }

        // Small labeled action button (Unequip / Delete / Cancel / Confirm) — a fixed
        // size, colored background, and a centered label.
        private static GameObject CreateActionButton(Transform parent, string name, string label,
            float width, float height, Color backgroundColor, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            SetFixedSize(go.AddComponent<LayoutElement>(), width, height);

            var image = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            GearRowFactory.StyleActionButton(button, image, backgroundColor);
            button.onClick.AddListener(() => onClick());

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var labelText = labelGo.AddComponent<Text>();
            UiKit.Theme.StyleText(labelText, UiKit.Theme.captionSize, FontStyle.Bold, UiKit.Theme.text);
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.text = label;
            labelText.raycastTarget = false;

            return go;
        }

        private static void CreateButton(Transform parent, string name, string label, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            SetFixedSize(go.AddComponent<LayoutElement>(), -1, 120);

            var button = go.AddComponent<Button>();
            GearRowFactory.StyleActionButton(button, image, UiKit.Theme.primary);
            button.onClick.AddListener(() => onClick());

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var labelText = labelGo.AddComponent<Text>();
            UiKit.Theme.StyleText(labelText, UiKit.Theme.buttonSize, FontStyle.Bold, UiKit.Theme.text);
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.text = label;
        }
    }
}

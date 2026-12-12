using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.UI
{
    // One look: colour tokens, font sizes, fonts and a sprite set. The field defaults are the
    // greybox look. Views read the active one through UiKit.Theme; appearance only.
    [CreateAssetMenu(menuName = "Doom Scroller/UI Kit Theme", fileName = "UiKitTheme")]
    public class UiKitTheme : ScriptableObject
    {
        [Header("Colours")]
        public Color background = new(0.08f, 0.08f, 0.1f, 1f);
        public Color surface = new(1f, 1f, 1f, 0.08f);
        public Color primary = new(1f, 1f, 1f, 0.15f);
        public Color accent = Color.white; // titles
        public Color text = Color.white;
        public Color mutedText = Color.white;
        public Color placeholderText = new(1f, 1f, 1f, 0.45f);
        public Color danger = new(1f, 0.55f, 0.55f, 1f);
        public Color reward = new(0.75f, 0.95f, 0.6f, 0.9f);
        public Color hp = Color.white;
        public Color input = new(1f, 1f, 1f, 0.12f);
        public Color tabSelected = new(1f, 1f, 1f, 0.25f);
        public Color tabUnselected = new(1f, 1f, 1f, 0.08f);
        public Color scrim = new(0f, 0f, 0f, 0.55f);
        public Color overlay = new(0f, 0f, 0f, 0.8f);
        public Color cardGap = Color.black;
        public Color portraitPlaceholder = new(1f, 1f, 1f, 0.15f); // no player sprite
        public Color passiveIcon = new(0.5f, 0.55f, 0.6f, 1f);

        [Header("Profile, gear rows, nav bar")]
        public Color navBar = new(0.05f, 0.05f, 0.07f, 0.95f);
        public Color hpLow = new(0.95f, 0.4f, 0.35f, 1f);
        public Color rowSurface = new(1f, 1f, 1f, 0.06f);
        public Color surfaceRaised = new(1f, 1f, 1f, 0.1f);
        public Color slotLocked = new(0f, 0f, 0f, 0.35f);
        public Color slotLockedIcon = new(1f, 1f, 1f, 0.06f);
        public Color captionText = new(1f, 1f, 1f, 0.55f);
        public Color statText = new(1f, 1f, 1f, 0.7f);
        public Color descriptionText = new(1f, 1f, 1f, 0.65f);
        public Color detailText = new(0.75f, 0.9f, 1f, 0.85f);
        public Color pointsText = new(0.6f, 0.9f, 1f, 1f);
        public Color allocateButton = new(0.25f, 0.6f, 0.3f, 0.85f);
        public Color drinkButton = new(0.2f, 0.55f, 0.3f, 0.7f);
        public Color unequipButton = new(0.5f, 0.2f, 0.2f, 0.5f);
        public Color deleteButton = new(0.5f, 0.15f, 0.15f, 0.6f);
        public Color confirmDeleteButton = new(0.55f, 0.15f, 0.15f, 0.85f);
        public Color dialogScrim = new(0f, 0f, 0f, 0.75f);
        public Color dialog = new(0.14f, 0.14f, 0.16f, 1f);

        [Header("Village, shops, merchant")]
        public Color villageBackground = new(0.05f, 0.05f, 0.06f, 1f);
        public Color merchantBackground = new(0.06f, 0.05f, 0.04f, 1f);
        public Color establishmentStrip = new(0.22f, 0.16f, 0.1f, 1f);
        public Color stripText = new(1f, 1f, 1f, 0.4f);
        public Color stripCurrentText = new(0.4f, 0.85f, 1f, 1f);
        public Color subtitleText = new(1f, 1f, 1f, 0.6f);
        public Color statusText = new(0.6f, 0.9f, 1f, 0.95f);
        public Color buyButton = new(0.2f, 0.55f, 0.3f, 0.7f);
        public Color sellButton = new(0.55f, 0.4f, 0.15f, 0.7f);
        public Color rowLocked = new(1f, 1f, 1f, 0.02f);

        [Header("Combat, reward chest")]
        public Color combatBackground = new(0.05f, 0.05f, 0.06f, 1f);
        public Color hintText = new(0.4f, 0.85f, 1f, 0.95f);
        public Color victory = new(0.4f, 0.9f, 0.4f, 1f);
        public Color defeat = new(0.9f, 0.4f, 0.4f, 1f);
        public Color playerHpFill = new(0.3f, 0.75f, 0.35f, 1f);
        public Color enemyHpFill = new(0.8f, 0.3f, 0.25f, 1f);
        public Color barOutline = new(1f, 1f, 1f, 0.85f);
        public Color barTrack = new(0f, 0f, 0f, 0.6f);
        public Color chestClosed = new(0.45f, 0.28f, 0.12f, 1f);
        public Color chestOpen = new(0.85f, 0.65f, 0.2f, 1f);
        public Color goldText = new(1f, 0.85f, 0.4f, 1f);

        [Header("Boss, Region Gate, Crossroads")]
        public Color bossCardFrame = new(0f, 0f, 0f, 0.55f); // caption panel tint on Boss cards
        public Color bossCardRim = new(1f, 0.85f, 0.4f, 1f); // rim frame around the whole Boss card
        public Color bossHpFill = new(0.8f, 0.3f, 0.25f, 1f);
        public Color gateCardOpen = new(0f, 0f, 0f, 0.55f); // caption panel tint, open Region Gate
        public Color gateCardClosed = new(0f, 0f, 0f, 0.55f); // caption panel tint, closed Region Gate
        public Color crossroadsLockedRow = new(1f, 1f, 1f, 0.02f);
        public Color crossroadsCurrentMarker = new(0.6f, 0.9f, 1f, 0.95f); // "You are here"

        [Header("Damage numbers")]
        public Font damageFont; // empty = Unity's built-in font, synthetic bold
        public int damageHitSize = 50;
        public int damageMissSize = 36;
        public int damageDotSize = 32;
        public int damageStatusSize = 44;
        public Color damagePlayerHit = Color.white;
        public Color damageEnemyHit = new(1f, 0.35f, 0.3f, 1f);
        public Color damageMiss = new(1f, 1f, 1f, 0.7f);
        public Color damageDotTick = new(0.55f, 0.85f, 0.35f, 1f);
        public Color damageStatus = new(0.4f, 0.9f, 1f, 1f);

        [Header("Rarity")]
        public Color rarityPlain = new(0.7f, 0.7f, 0.7f, 1f);
        public Color rarityTempered = new(0.35f, 0.75f, 0.4f, 1f);
        public Color rarityRuned = new(0.3f, 0.55f, 0.95f, 1f);
        public Color rarityRelic = new(0.65f, 0.4f, 0.9f, 1f);
        public Color rarityExalted = new(0.95f, 0.65f, 0.2f, 1f);

        [Header("Win-odds badge")]
        public Color likely = new(0.2f, 0.68f, 0.3f, 0.9f);
        public Color risky = new(0.8f, 0.68f, 0.15f, 0.9f);
        public Color longShot = new(0.75f, 0.2f, 0.18f, 0.9f);

        [Header("Card action banner")]
        public Color fight = new(0.7f, 0.25f, 0.2f, 0.9f);
        public Color collect = new(0.8f, 0.65f, 0.15f, 0.9f);
        public Color dungeon = new(0.4f, 0.3f, 0.65f, 0.9f);
        public Color village = new(0.5f, 0.35f, 0.2f, 0.9f);
        public Color gather = new(0.35f, 0.55f, 0.25f, 0.9f);
        public Color ambush = new(0.85f, 0.15f, 0.1f, 0.95f);

        [Header("Font sizes")]
        public int titleSize = 64;
        public int cardTitleSize = 52;
        public int promptSize = 44;
        public int buttonSize = 40;
        public int statSize = 38;
        public int labelSize = 34;
        public int bodySize = 32;
        public int captionSize = 30;
        public int chipSize = 26;

        [Header("Spacing")]
        public int captionPadding = 24;
        // Let text rows grow to the font's own line height (never below the greybox height).
        public bool autoRowHeight;

        [Header("Fonts (empty = Unity's built-in font)")]
        public Font bodyFont;
        public Font boldFont;
        public Font titleFont;

        [Header("Sprites (9-sliced)")]
        public Sprite panel;
        public Sprite card;
        public Sprite button;
        public Sprite buttonPressed;
        public Sprite buttonDisabled;
        public Sprite buttonSelected;
        public Sprite inputField;
        public Sprite toggleOn;
        public Sprite toggleOff;
        public Sprite divider;
        public Sprite iconFrame;
        public Sprite bossRim; // hollow 9-sliced frame, Boss cards

        public void StyleText(Text label, int size, FontStyle style, Color color, bool title = false)
        {
            var bold = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
            var face = title && titleFont != null ? titleFont : bold && boldFont != null ? boldFont : null;
            if (face != null)
            {
                // A real bold face replaces Unity's synthetic bold.
                style = style == FontStyle.BoldAndItalic || style == FontStyle.Italic ? FontStyle.Italic : FontStyle.Normal;
            }
            else
            {
                face = bodyFont != null ? bodyFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            label.font = face;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
        }

        public void StyleDamageNumber(Text label, int size, Color color)
        {
            var face = damageFont != null ? damageFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.font = face;
            label.fontSize = size;
            // A real bold face replaces Unity's synthetic bold.
            label.fontStyle = damageFont != null ? FontStyle.Normal : FontStyle.Bold;
            label.color = color;
        }

        public void FitRow(LayoutElement row, float height)
        {
            row.minHeight = autoRowHeight ? height : -1f;
            row.preferredHeight = autoRowHeight ? -1f : height;
        }

        public static void StyleSliced(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
        }

        // Sets look only. Sprite swap is used only when the set has distinct state art;
        // otherwise the button keeps Unity's default colour tint.
        public void StyleButton(Button target, Image image, Color color)
        {
            StyleSliced(image, button, color);
            target.targetGraphic = image;
            if (buttonPressed == null || buttonPressed == button)
            {
                target.transition = Selectable.Transition.ColorTint;
                return;
            }

            target.transition = Selectable.Transition.SpriteSwap;
            target.spriteState = new SpriteState
            {
                highlightedSprite = buttonSelected,
                pressedSprite = buttonPressed,
                disabledSprite = buttonDisabled
            };
        }
    }
}

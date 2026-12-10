using UnityEngine;

namespace DoomScroller.UI
{
    // Assets/Resources/UI/UiKit.asset: the kit's prefabs and the one field that picks the theme.
    [CreateAssetMenu(menuName = "Doom Scroller/UI Kit", fileName = "UiKit")]
    public class UiKit : ScriptableObject
    {
        public const string ResourcePath = "UI/UiKit";

        public UiKitTheme activeTheme;

        public GameObject buttonPrefab;
        public GameObject panelPrefab;
        public GameObject cardPrefab;
        public GameObject inputFieldPrefab;
        public GameObject headerPrefab;

        private static UiKitTheme _fallback;

        // Falls back to the greybox defaults if the asset or its theme is missing.
        public static UiKitTheme Theme
        {
            get
            {
                var kit = Resources.Load<UiKit>(ResourcePath);
                if (kit != null && kit.activeTheme != null)
                {
                    return kit.activeTheme;
                }

                if (_fallback == null)
                {
                    _fallback = CreateInstance<UiKitTheme>();
                }

                return _fallback;
            }
        }
    }
}

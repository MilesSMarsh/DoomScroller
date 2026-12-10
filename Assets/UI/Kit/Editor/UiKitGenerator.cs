using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.UI.Kit
{
    // Writes the kit's sprites and prefabs. Themes and UiKit.asset are only created when
    // missing, so hand edits to colours and the active theme survive a regenerate.
    public static class UiKitGenerator
    {
        private const string Root = "Assets/UI/Kit";
        private const string ThemeDir = "Assets/Resources/UI/Themes";
        private const string KitPath = "Assets/Resources/UI/UiKit.asset";
        private const int Size = 96;
        private const int Border = 32;

        private enum Shape { Square, Chamfer, Rounded, Carved }

        private struct Look
        {
            public float Fill, Rim, RimWidth, Alpha;
            public Look(float fill, float rim, float rimWidth, float alpha = 1f)
            {
                Fill = fill; Rim = rim; RimWidth = rimWidth; Alpha = alpha;
            }
        }

        [MenuItem("Doom Scroller/UI Kit/Regenerate")]
        public static void Generate()
        {
            foreach (Shape shape in Enum.GetValues(typeof(Shape)))
            {
                WriteSet(shape);
            }

            ConfigureFonts();
            Directory.CreateDirectory(ThemeDir);
            AssetDatabase.Refresh();

            CreateTheme("Greybox", Shape.Square, _ => { });
            var hearth = CreateTheme("Hearth", Shape.Chamfer, t =>
            {
                UseFonts(t, "NotoSerif-Bold");
                t.background = Hex("1B1410");
                t.surface = Hex("3A2C22");
                t.primary = Hex("8A5A24");
                t.accent = Hex("F2C46D");
                t.text = Hex("FBF3E4");
                t.mutedText = Hex("D6C6AE");
                t.placeholderText = Hex("B5A48C");
                t.danger = Hex("FF9C8A");
                t.reward = Hex("C6E58B");
                t.hp = Hex("FF9C8A");
                t.input = Hex("453428");
                t.tabSelected = Hex("A66E2C");
                t.tabUnselected = Hex("3A2C22");
                t.scrim = Hex("1B1410", 0.84f);
                t.overlay = Hex("0D0907", 0.9f);
                t.cardGap = Hex("0D0907");
                t.likely = Hex("2F7A3A");
                t.risky = Hex("8F6410");
                t.longShot = Hex("A3302A");
                t.fight = Hex("A8402F");
                t.collect = Hex("8F6A14");
                t.dungeon = Hex("5E4A8C");
                t.village = Hex("7A5230");
                t.gather = Hex("4D7032");
                t.ambush = Hex("C0261A");
            });
            CreateTheme("Moonlit", Shape.Rounded, t =>
            {
                UseFonts(t, "NotoSans-Bold");
                t.background = Hex("0E1424");
                t.surface = Hex("222E4A");
                t.primary = Hex("2D5FA8");
                t.accent = Hex("8FD3E8");
                t.text = Hex("F1F5FF");
                t.mutedText = Hex("B4C0DA");
                t.placeholderText = Hex("97A5C4");
                t.danger = Hex("FF9AA2");
                t.reward = Hex("9FE6C4");
                t.hp = Hex("FF9AA2");
                t.input = Hex("2A3757");
                t.tabSelected = Hex("3874C8");
                t.tabUnselected = Hex("222E4A");
                t.scrim = Hex("0E1424", 0.84f);
                t.overlay = Hex("060A14", 0.9f);
                t.cardGap = Hex("060A14");
                t.likely = Hex("1F7A5C");
                t.risky = Hex("8A650F");
                t.longShot = Hex("A8324A");
                t.fight = Hex("A93A48");
                t.collect = Hex("8A6A18");
                t.dungeon = Hex("5648A0");
                t.village = Hex("6E5440");
                t.gather = Hex("2F6E58");
                t.ambush = Hex("C22038");
            });
            CreateTheme("Wildwood", Shape.Carved, t =>
            {
                UseFonts(t, "NotoSerif-Bold");
                t.background = Hex("101A14");
                t.surface = Hex("24362A");
                t.primary = Hex("3F6B46");
                t.accent = Hex("DDB778");
                t.text = Hex("F4F1E6");
                t.mutedText = Hex("C2CBB8");
                t.placeholderText = Hex("9FAD98");
                t.danger = Hex("FFA38F");
                t.reward = Hex("D5E88F");
                t.hp = Hex("FFA38F");
                t.input = Hex("2C4033");
                t.tabSelected = Hex("4E8256");
                t.tabUnselected = Hex("24362A");
                t.scrim = Hex("101A14", 0.84f);
                t.overlay = Hex("080E0A", 0.9f);
                t.cardGap = Hex("080E0A");
                t.likely = Hex("37763A");
                t.risky = Hex("866316");
                t.longShot = Hex("9E3B2C");
                t.fight = Hex("9E4430");
                t.collect = Hex("866718");
                t.dungeon = Hex("55497C");
                t.village = Hex("72522F");
                t.gather = Hex("46702F");
                t.ambush = Hex("B82C1C");
            });

            var kit = AssetDatabase.LoadAssetAtPath<UiKit>(KitPath);
            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<UiKit>();
                kit.activeTheme = hearth;
                AssetDatabase.CreateAsset(kit, KitPath);
            }

            CreatePrefabs(kit, hearth);
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
            Debug.Log("UI kit regenerated.");
        }

        private static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            color.a = alpha;
            return color;
        }

        private static Font LoadFont(string name) => AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Fonts/{name}.ttf");

        private static void UseFonts(UiKitTheme theme, string titleFont)
        {
            theme.bodyFont = LoadFont("NotoSans-Regular");
            theme.boldFont = LoadFont("NotoSans-Bold");
            theme.titleFont = LoadFont(titleFont);
            theme.autoRowHeight = true;
        }

        // The Latin faces have no arrow glyph, and WebGL has no OS fonts to fall back on.
        private static void ConfigureFonts()
        {
            AssetDatabase.Refresh();
            var fallback = LoadFont("NotoSansMono-Regular");
            foreach (var name in new[] { "NotoSans-Regular", "NotoSans-Bold", "NotoSerif-Bold" })
            {
                var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath($"{Root}/Fonts/{name}.ttf");
                importer.includeFontData = true;
                importer.fontNames = new[] { importer.fontTTFName, "Noto Sans Mono" };
                importer.fontReferences = new[] { fallback };
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }
        }

        private static UiKitTheme CreateTheme(string name, Shape shape, Action<UiKitTheme> setup)
        {
            var path = $"{ThemeDir}/{name}.asset";
            var theme = AssetDatabase.LoadAssetAtPath<UiKitTheme>(path);
            if (theme != null)
            {
                return theme;
            }

            theme = ScriptableObject.CreateInstance<UiKitTheme>();
            // Greybox keeps today's font; variants overwrite it in setup.
            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            theme.bodyFont = builtin;
            setup(theme);

            theme.panel = LoadSprite(shape, "panel");
            theme.card = LoadSprite(shape, "card");
            theme.button = LoadSprite(shape, "button");
            var flat = shape == Shape.Square; // one image for every state keeps the colour-tint press
            theme.buttonPressed = flat ? theme.button : LoadSprite(shape, "button_pressed");
            theme.buttonDisabled = flat ? theme.button : LoadSprite(shape, "button_disabled");
            theme.buttonSelected = flat ? theme.button : LoadSprite(shape, "button_selected");
            theme.inputField = LoadSprite(shape, "input");
            theme.toggleOn = LoadSprite(shape, "toggle_on");
            theme.toggleOff = LoadSprite(shape, "toggle_off");
            theme.divider = LoadSprite(shape, "divider");
            theme.iconFrame = LoadSprite(shape, "icon_frame");
            AssetDatabase.CreateAsset(theme, path);
            return theme;
        }

        private static Sprite LoadSprite(Shape shape, string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Sprites/{shape}/{name}.png");

        private static void WriteSet(Shape shape)
        {
            Directory.CreateDirectory($"{Root}/Sprites/{shape}");
            var rim = shape == Shape.Square ? 0f : 3f;
            Write(shape, "panel", new Look(0.8f, 1f, rim));
            Write(shape, "card", new Look(0.8f, 1f, rim * 2f));
            Write(shape, "button", new Look(0.82f, 1f, rim));
            Write(shape, "button_pressed", new Look(0.6f, 0.85f, rim));
            Write(shape, "button_disabled", new Look(0.55f, 0.6f, rim, 0.55f));
            Write(shape, "button_selected", new Look(0.95f, 1f, rim * 2f));
            Write(shape, "input", new Look(0.75f, 1f, rim * 0.7f));
            Write(shape, "toggle_off", new Look(0.5f, 1f, 6f));
            Write(shape, "toggle_on", new Look(0.5f, 1f, 6f), innerMark: true);
            Write(shape, "icon_frame", new Look(0f, 1f, 6f), hollow: true);
            WriteDivider(shape);
        }

        private static float Depth(Shape shape, float x, float y)
        {
            var dx = Mathf.Min(x, Size - x);
            var dy = Mathf.Min(y, Size - y);
            switch (shape)
            {
                case Shape.Chamfer:
                    return Mathf.Min(Mathf.Min(dx, dy), (dx + dy - 20f) * 0.7071f);
                case Shape.Rounded:
                    return RoundedDepth(dx, dy, 28f);
                case Shape.Carved:
                    return RoundedDepth(dx, dy, 10f);
                default:
                    return Mathf.Min(dx, dy);
            }
        }

        private static float RoundedDepth(float dx, float dy, float radius)
        {
            if (dx >= radius || dy >= radius)
            {
                return Mathf.Min(dx, dy);
            }

            return radius - new Vector2(radius - dx, radius - dy).magnitude;
        }

        private static void Write(Shape shape, string name, Look look, bool innerMark = false, bool hollow = false)
        {
            var pixels = new Color[Size * Size];
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    var depth = Depth(shape, x + 0.5f, y + 0.5f);
                    var coverage = Mathf.Clamp01(depth + 0.5f);
                    var rimMix = look.RimWidth > 0f ? Mathf.Clamp01(look.RimWidth - depth + 0.5f) : 0f;
                    // Carved adds a second thin line inside the rim.
                    if (shape == Shape.Carved && look.RimWidth > 0f)
                    {
                        rimMix = Mathf.Max(rimMix, Mathf.Clamp01(1.5f - Mathf.Abs(depth - look.RimWidth - 6f)));
                    }

                    var lum = Mathf.Lerp(look.Fill, look.Rim, rimMix);
                    var alpha = look.Alpha * coverage * (hollow ? rimMix : 1f);
                    // The mark is stretched with the centre slice, so it stays proportional.
                    if (innerMark && depth > 16f)
                    {
                        lum = 1f;
                    }

                    pixels[y * Size + x] = new Color(lum, lum, lum, alpha);
                }
            }

            SaveSprite($"{Root}/Sprites/{shape}/{name}.png", pixels, Size, Size, Vector4.one * Border);
        }

        private static void WriteDivider(Shape shape)
        {
            const int width = 32;
            const int height = 4;
            var pixels = new Color[width * height];
            for (var i = 0; i < pixels.Length; i++)
            {
                var x = i % width;
                var alpha = shape == Shape.Square ? 1f : Mathf.Clamp01(Mathf.Min(x + 0.5f, width - x - 0.5f) / 8f);
                pixels[i] = new Color(1f, 1f, 1f, alpha);
            }

            SaveSprite($"{Root}/Sprites/{shape}/divider.png", pixels, width, height, new Vector4(8, 0, 8, 0));
        }

        private static void SaveSprite(string path, Color[] pixels, int width, int height, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            settings.spritePixelsPerUnit = 100f;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void CreatePrefabs(UiKit kit, UiKitTheme preview)
        {
            kit.buttonPrefab = SavePrefab("Button", UiKitElement.Role.Button, preview, go =>
            {
                go.AddComponent<Image>();
                go.AddComponent<Button>();
                go.AddComponent<LayoutElement>().preferredHeight = 120;
                AddText(go.transform, "Label", "Button", TextAnchor.MiddleCenter, 0);
            });
            kit.panelPrefab = SavePrefab("Panel", UiKitElement.Role.Panel, preview, go => go.AddComponent<Image>());
            kit.cardPrefab = SavePrefab("Card", UiKitElement.Role.Card, preview, go => go.AddComponent<Image>());
            kit.inputFieldPrefab = SavePrefab("InputField", UiKitElement.Role.InputField, preview, go =>
            {
                go.AddComponent<Image>();
                go.AddComponent<LayoutElement>().preferredHeight = 120;
                var field = go.AddComponent<InputField>();
                field.textComponent = AddText(go.transform, "Text", "", TextAnchor.MiddleLeft, 24);
                field.placeholder = AddText(go.transform, "Placeholder", "Text", TextAnchor.MiddleLeft, 24);
            });
            kit.headerPrefab = SavePrefab("Header", UiKitElement.Role.Header, preview, go =>
            {
                var text = go.AddComponent<Text>();
                text.text = "Header";
                text.alignment = TextAnchor.MiddleCenter;
                go.AddComponent<LayoutElement>().minHeight = 88;
            });
        }

        private static Text AddText(Transform parent, string name, string content, TextAnchor anchor, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, 0);
            rect.offsetMax = new Vector2(-inset, 0);
            var text = go.AddComponent<Text>();
            text.text = content;
            text.alignment = anchor;
            return text;
        }

        private static GameObject SavePrefab(string name, UiKitElement.Role role, UiKitTheme preview, Action<GameObject> build)
        {
            var go = new GameObject(name, typeof(RectTransform));
            build(go);
            var element = go.AddComponent<UiKitElement>();
            element.role = role;
            element.Apply(preview);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Root}/Prefabs/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }
    }
}

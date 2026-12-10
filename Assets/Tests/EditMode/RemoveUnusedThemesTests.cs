using System.Collections.Generic;
using System.IO;
using System.Linq;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // Acceptance coverage for docs/tasks/043-remove-unused-ui-themes.md: only Hearth and Greybox
    // ship, their sprite sets are Chamfer and Square, the generator and THEMES.md no longer
    // mention the removed themes, and no asset still points at a deleted GUID.
    public class RemoveUnusedThemesTests
    {
        private const string ThemesFolder = "Assets/Resources/UI/Themes";
        private const string SpritesFolder = "Assets/UI/Kit/Sprites";
        private const string HearthPath = ThemesFolder + "/Hearth.asset";
        private const string GreyboxPath = ThemesFolder + "/Greybox.asset";

        // GUIDs of the deleted Moonlit/Wildwood theme assets, the Rounded/Carved folders,
        // and every file that lived in those sprite folders (from the .meta files at HEAD).
        private static readonly string[] DeletedGuids =
        {
            "1d87993a81b412a3998d39720cf2b000", // Moonlit.asset.meta
            "fea07ed2912872a51916565ba819f88f", // Wildwood.asset.meta
            "3fcf6351b726968e8a963976c5dd172f", // Sprites/Rounded.meta
            "1dd245db2efdc6e8c93560b6755619ff", // Sprites/Carved.meta
            "02d2ce2e6d8e0e347999ef81651883aa", "0450c655524fe70acaf6969509823627",
            "071b27a9a0ae3a6a7b46163fd82891ca", "2bac8950cb8d86ac4ad6938facc592f4",
            "2df7e34d205c84e78ac576a62a95b3e4", "2f9753df1d3c1d323a65c18f279260f1",
            "3b000ae2174ba1bf7bf6315e504a1c1f", "41298278d4b12f78e8898eef41401f68",
            "46c75cb4f7cd294a6b520d1ca8368f4e", "4af04d8a978a4fde99a59030e85f2694",
            "547fc9bdc4c1e908ab93465ba8758347", "595cda59675f63eccb356b3eb2a1f48c",
            "88729557798d20735a79aa6c82e2ce1a", "922533b0316cece54b973d2f73f47b64",
            "9e08cc042158cd2d98ed89ab53f8b7c0", "aad0686a7c6c9a15ab8443f4cbd02534",
            "aafa8e0d03b7ef35483a0d219a8b91c4", "acc7394892204ce5db13aa51c7371f66",
            "b5a70609db22b2a55b865201b2fe47f2", "bd82423690211c4a9aed79c245379aa8",
            "cd42b0cbc1e0b7ec3b76ba3ef1f9e95d", "fd969eed648c488658c74f8389c1a971",
        };

        private static readonly string[] RemovedNames = { "Moonlit", "Wildwood", "Rounded", "Carved" };

        private static readonly string[] AssetExtensions =
        {
            ".asset", ".prefab", ".unity", ".meta", ".mat", ".controller", ".anim", ".playable", ".spriteatlas", ".cs", ".json",
        };

        private static string ProjectFile(string relative) => Path.Combine(Application.dataPath, "..", relative);

        // ---- Theme and sprite folders ----

        [Test]
        public void ThemesFolder_HoldsOnlyHearthAndGreybox()
        {
            var names = Directory.GetFiles(Path.Combine(Application.dataPath, "Resources/UI/Themes"))
                .Select(Path.GetFileName)
                .OrderBy(n => n, System.StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEquivalent(
                new[] { "Greybox.asset", "Greybox.asset.meta", "Hearth.asset", "Hearth.asset.meta" }, names);
        }

        [Test]
        public void RemovedThemeAssets_AreGone()
        {
            foreach (var name in new[] { "Moonlit", "Wildwood" })
            {
                var asset = $"{ThemesFolder}/{name}.asset";
                Assert.IsNull(AssetDatabase.LoadAssetAtPath<UiKitTheme>(asset), name);
                Assert.IsFalse(File.Exists(ProjectFile(asset)), asset);
                Assert.IsFalse(File.Exists(ProjectFile(asset + ".meta")), asset + ".meta");
            }
        }

        [Test]
        public void SpriteFolders_AreChamferAndSquareOnly()
        {
            var folders = Directory.GetDirectories(Path.Combine(Application.dataPath, "UI/Kit/Sprites"))
                .Select(Path.GetFileName)
                .OrderBy(n => n, System.StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEqual(new[] { "Chamfer", "Square" }, folders);
            Assert.IsFalse(Directory.Exists(ProjectFile($"{SpritesFolder}/Rounded")));
            Assert.IsFalse(Directory.Exists(ProjectFile($"{SpritesFolder}/Carved")));
            Assert.IsFalse(File.Exists(ProjectFile($"{SpritesFolder}/Rounded.meta")));
            Assert.IsFalse(File.Exists(ProjectFile($"{SpritesFolder}/Carved.meta")));
        }

        [Test]
        public void SpriteFolders_KeepTheirMetaFiles()
        {
            foreach (var set in new[] { "Chamfer", "Square" })
            {
                Assert.IsTrue(File.Exists(ProjectFile($"{SpritesFolder}/{set}.meta")), set);
                var pngs = Directory.GetFiles(Path.Combine(Application.dataPath, "UI/Kit/Sprites", set), "*.png");
                Assert.IsNotEmpty(pngs, set);
                foreach (var png in pngs)
                {
                    Assert.IsTrue(File.Exists(png + ".meta"), png);
                }
            }
        }

        // ---- Active theme and what the themes use ----

        [Test]
        public void UiKitAsset_ActiveThemeIsHearth()
        {
            var kit = Resources.Load<UiKit>(UiKit.ResourcePath);
            Assert.IsNotNull(kit);
            Assert.AreEqual(HearthPath, AssetDatabase.GetAssetPath(kit.activeTheme));
        }

        [Test]
        public void Hearth_UsesChamferSprites_AndGreybox_UsesSquare()
        {
            var hearth = AssetDatabase.LoadAssetAtPath<UiKitTheme>(HearthPath);
            var greybox = AssetDatabase.LoadAssetAtPath<UiKitTheme>(GreyboxPath);
            Assert.IsNotNull(hearth);
            Assert.IsNotNull(greybox);

            foreach (var sprite in new[] { hearth.panel, hearth.card, hearth.button, hearth.divider, hearth.iconFrame })
            {
                StringAssert.Contains("/Sprites/Chamfer/", AssetDatabase.GetAssetPath(sprite), sprite.name);
            }

            foreach (var sprite in new[] { greybox.panel, greybox.card, greybox.button, greybox.divider, greybox.iconFrame })
            {
                StringAssert.Contains("/Sprites/Square/", AssetDatabase.GetAssetPath(sprite), sprite.name);
            }
        }

        [Test]
        public void NoAsset_ReferencesADeletedGuid()
        {
            var deleted = new HashSet<string>(DeletedGuids);
            var self = Path.GetFileName(GetThisFilePath());
            var hits = new List<string>();

            foreach (var file in Directory.GetFiles(Application.dataPath, "*.*", SearchOption.AllDirectories))
            {
                if (!AssetExtensions.Contains(Path.GetExtension(file)) || Path.GetFileName(file) == self)
                {
                    continue;
                }

                var text = File.ReadAllText(file);
                foreach (var guid in deleted)
                {
                    if (text.Contains(guid))
                    {
                        hits.Add($"{Path.GetFileName(file)} -> {guid}");
                    }
                }
            }

            CollectionAssert.IsEmpty(hits);
        }

        // ---- Generator and docs no longer describe the removed themes ----

        [Test]
        public void UiKitGenerator_NoLongerMakesRemovedThemesOrShapes()
        {
            var source = File.ReadAllText(Path.Combine(Application.dataPath, "UI/Kit/Editor/UiKitGenerator.cs"));

            foreach (var name in RemovedNames)
            {
                StringAssert.DoesNotContain(name, source, "UiKitGenerator.cs");
            }

            StringAssert.Contains("enum Shape { Square, Chamfer }", source);
            StringAssert.Contains("CreateTheme(\"Hearth\"", source);
            StringAssert.Contains("CreateTheme(\"Greybox\"", source);
        }

        [Test]
        public void ThemesDoc_DescribesHearthAndGreyboxOnly()
        {
            var doc = File.ReadAllText(Path.Combine(Application.dataPath, "UI/Kit/THEMES.md"));

            StringAssert.DoesNotContain("Moonlit", doc);
            StringAssert.DoesNotContain("Wildwood", doc);
            StringAssert.Contains("Active: Hearth", doc);
            StringAssert.Contains("Hearth", doc);
            StringAssert.Contains("Greybox", doc);
        }

        private static string GetThisFilePath([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;
    }
}

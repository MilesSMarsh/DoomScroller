using System.IO;
using DoomScroller.Social;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace DoomScroller.Tests.EditMode
{
    // docs/tasks/048: the resource encounter screen and message board read the kit.
    public class UiKitRestyle048Tests
    {
        [Test]
        public void ResourceAndBoard_HaveNoLegacyFontOrColourLiterals()
        {
            var scripts = Application.dataPath + "/Scripts/";
            foreach (var file in new[] { "Encounters/ResourceEncounterView.cs", "Social/MessageBoardView.cs" })
            {
                var source = File.ReadAllText(Path.Combine(scripts, file));
                Assert.IsFalse(source.Contains("LegacyRuntime.ttf"), file);
                Assert.IsFalse(source.Contains("new Color("), file);
            }
        }

        [Test]
        public void MessageBoard_UsesActiveThemeFont()
        {
            var root = new GameObject("Root", typeof(RectTransform));
            try
            {
                var board = MessageBoardView.Create(root.transform);
                var expected = UiKit.Theme.bodyFont != null
                    ? UiKit.Theme.bodyFont
                    : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var texts = board.GetComponentsInChildren<Text>(true);
                Assert.IsNotEmpty(texts);
                foreach (var t in texts)
                {
                    if (t.name == "Header" || t.name == "Label") continue; // bold faces
                    Assert.AreEqual(expected, t.font, t.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}

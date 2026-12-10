using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // docs/tasks/047: the dungeon run screens read the kit.
    public class UiKitRestyle047Tests
    {
        [Test]
        public void DungeonScreens_HaveNoLegacyFontOrColourLiterals()
        {
            foreach (var file in new[] { "DungeonView.cs", "DungeonStepPageView.cs" })
            {
                var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Encounters", file));
                Assert.IsFalse(source.Contains("LegacyRuntime.ttf"), file);
                Assert.IsFalse(source.Contains("new Color("), file);
            }
        }
    }
}

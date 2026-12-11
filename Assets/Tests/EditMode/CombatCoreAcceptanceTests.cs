using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DoomScroller.Combat;
using DoomScroller.CombatCore;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // Acceptance checks for spec 008 (Unity-free shared combat library). The CombatCore
    // types don't exist yet, so these look them up by name via reflection instead of
    // naming them directly: the assembly keeps compiling, and each check goes green once
    // the matching piece lands. Until then the red results are the point.
    public class CombatCoreAcceptanceTests
    {
        private const string CoreNamespace = "DoomScroller.CombatCore";

        private static string CoreFolder => Path.Combine(Application.dataPath, "Scripts", "CombatCore");

        private static Type FindType(string fullName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(fullName, throwOnError: false))
                .FirstOrDefault(t => t != null);
        }

        // Criterion 1: the assembly exists, has no engine references, and nothing in it
        // touches UnityEngine or the Unity-side data types (criterion 2's ban list).
        [Test]
        public void CombatCore_AsmdefExistsWithNoEngineReferences()
        {
            var asmdef = Path.Combine(CoreFolder, "DoomScroller.CombatCore.asmdef");
            Assert.IsTrue(File.Exists(asmdef), "missing " + asmdef);
            var text = File.ReadAllText(asmdef);
            StringAssert.Contains("\"noEngineReferences\": true", text);
        }

        [Test]
        public void CombatCore_SourceHasNoUnityOrScriptableObjectReferences()
        {
            Assert.IsTrue(Directory.Exists(CoreFolder), "Assets/Scripts/CombatCore does not exist yet");
            var banned = new[] { "UnityEngine", "ItemData", "PlayerLoadout", "GameSettings", "ScriptableObject" };
            var offenders = Directory.GetFiles(CoreFolder, "*.cs", SearchOption.AllDirectories)
                .Where(f => banned.Any(b => File.ReadAllText(f).Contains(b)))
                .Select(Path.GetFileName)
                .ToArray();
            Assert.IsEmpty(offenders, "CombatCore files reference banned types: " + string.Join(", ", offenders));
        }

    }
}

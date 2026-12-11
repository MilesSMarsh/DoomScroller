using DoomScroller.Feed;
using UnityEditor;

namespace DoomScroller.Editor
{
    // Inspector for EncounterData: boss fields only for Boss, gate fields only for RegionGate.
    [CustomEditor(typeof(EncounterData))]
    public class EncounterDataEditor : UnityEditor.Editor
    {
        private static readonly string[] BossFields =
        {
            "bossHpRegenPercentPerHour", "epithet", "introLine", "victoryLine", "defeatLine",
            "keyItem", "keyItemDropChance", "keyItemRarity"
        };

        private static readonly string[] GateFields = { "targetRegionId", "targetRegionName" };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var type = (EncounterType)serializedObject.FindProperty("type").enumValueIndex;
            var prop = serializedObject.GetIterator();
            for (var enter = true; prop.NextVisible(enter); enter = false)
            {
                var name = prop.name;
                if ((System.Array.IndexOf(BossFields, name) >= 0 && type != EncounterType.Boss) ||
                    (System.Array.IndexOf(GateFields, name) >= 0 && type != EncounterType.RegionGate))
                {
                    continue;
                }

                using (new EditorGUI.DisabledScope(name == "m_Script"))
                {
                    EditorGUILayout.PropertyField(prop, true);
                }
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}

using UnityEditor;
using UnityEngine.AI;

/// <summary>Vehicle size for path planning. Lives in ProjectSettings/NavMeshAreas.asset; rebuild the scenes afterwards.</summary>
public static class ConfigureNavigation
{
    const float Radius = 2.2f, Height = 2.6f, SlopeDeg = 30, Climb = .6f;

    public static string Run()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]);
        var agent = settings.FindProperty("m_Settings").GetArrayElementAtIndex(0);
        agent.FindPropertyRelative("agentRadius").floatValue = Radius;
        agent.FindPropertyRelative("agentHeight").floatValue = Height;
        agent.FindPropertyRelative("agentSlope").floatValue = SlopeDeg;
        agent.FindPropertyRelative("agentClimb").floatValue = Climb;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return "agent radius " + NavMesh.GetSettingsByID(0).agentRadius;
    }
}

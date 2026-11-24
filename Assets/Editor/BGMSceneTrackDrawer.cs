using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(BGMController.SceneTrack))]
public sealed class BGMSceneTrackDrawer : PropertyDrawer
{
    private static List<SceneAsset> sceneAssets;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
            return EditorGUIUtility.singleLineHeight;

        return EditorGUIUtility.singleLineHeight * 5f + EditorGUIUtility.standardVerticalSpacing * 4f;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;
        Rect row = new Rect(position.x, position.y, position.width, lineHeight);
        property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            row.y += lineHeight + spacing;

            SerializedProperty sceneName = property.FindPropertyRelative("sceneName");
            SceneAsset sceneAsset = FindSceneAsset(sceneName.stringValue);
            EditorGUI.BeginChangeCheck();
            SceneAsset selectedScene = (SceneAsset)EditorGUI.ObjectField(
                row,
                "Scene Asset",
                sceneAsset,
                typeof(SceneAsset),
                false);
            if (EditorGUI.EndChangeCheck() && selectedScene != null)
                sceneName.stringValue = selectedScene.name;

            row.y += lineHeight + spacing;
            EditorGUI.PropertyField(row, sceneName, new GUIContent("Scene Name"));

            row.y += lineHeight + spacing;
            EditorGUI.PropertyField(row, property.FindPropertyRelative("introClip"));

            row.y += lineHeight + spacing;
            EditorGUI.PropertyField(row, property.FindPropertyRelative("loopClip"));
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private static SceneAsset FindSceneAsset(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return null;

        if (sceneAssets == null)
        {
            sceneAssets = new List<SceneAsset>();
            foreach (string guid in AssetDatabase.FindAssets("t:SceneAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                SceneAsset asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (asset != null)
                    sceneAssets.Add(asset);
            }
        }

        return sceneAssets.Find(asset => string.Equals(asset.name, sceneName, StringComparison.OrdinalIgnoreCase));
    }
}
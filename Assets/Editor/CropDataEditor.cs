using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CropData))]
public class CropDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        CropData crop = (CropData)target;

        serializedObject.Update();

        EditorGUILayout.PropertyField(serializedObject.FindProperty("toolType"), new GUIContent("Tool Type"));
        EditorGUILayout.Space(4);

        EditorGUILayout.LabelField("Info Tanaman", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("plantName"), new GUIContent("Plant Name"));

        if (crop.toolType != ToolType.None)
        {
            EditorGUILayout.HelpBox("Data ini dipakai sebagai alat. Isi satu gambar alat saja.", MessageType.Info);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("toolIcon"), new GUIContent("Tool Icon"));
        }
        else
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("seedName"), new GUIContent("Seed Name"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("harvestName"), new GUIContent("Harvest Name"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Ekonomi", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("seedPrice"), new GUIContent("Harga Bibit"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("harvestPrice"), new GUIContent("Harga Panen"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Pertumbuhan", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("growthDuration"), new GUIContent("Growth Duration"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuSensitivity"), new GUIContent("ISPU Sensitivity"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Pengurangan ISPU", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuReductionWhenWatered"), new GUIContent("Saat Disiram"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuReductionOnHarvest"), new GUIContent("Saat Panen"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuIncreaseWhenNotWatered"), new GUIContent("Naik Jika Tidak Disiram"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Sprite per Stage (di atas tanah)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage1"), new GUIContent("Sprite Stage 1"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage2"), new GUIContent("Sprite Stage 2"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage3"), new GUIContent("Sprite Stage 3"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteHarvest"), new GUIContent("Sprite Harvest"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Icon Hasil Panen", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("inventoryIcon"), new GUIContent("Inventory Icon"));
        }

        serializedObject.ApplyModifiedProperties();
    }
}
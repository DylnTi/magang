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

        EditorGUILayout.LabelField(crop.IsFertilizerProduct ? "Info Pupuk" : "Info Tanaman", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("plantName"), new GUIContent("Plant Name"));

        if (crop.IsFertilizerProduct)
        {
            EditorGUILayout.HelpBox("Data ini dipakai sebagai pupuk. Isi satu gambar pupuk saja.", MessageType.Info);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("fertilizerLevel"), new GUIContent("Kualitas Pupuk"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("harvestInventoryIcon"), new GUIContent("Gambar Pupuk"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("fertilizerBuyPrice"), new GUIContent("Harga Beli Pupuk"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("fertilizerSellPrice"), new GUIContent("Harga Jual Pupuk"));
        }
        else if (crop.toolType.IsTool())
        {
            EditorGUILayout.HelpBox("Data ini dipakai sebagai alat. Isi satu gambar alat saja.", MessageType.Info);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("toolIcon"), new GUIContent("Tool Icon"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("toolSellPrice"), new GUIContent("Harga Jual Alat"));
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
            DrawStageDurations();

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Ketahanan Air", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("soilWetDurationHours"), new GUIContent("Wet Soil Duration (Jam Game)"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maxDryHours"), new GUIContent("Max Dry Hours (Jam Game)"));
            EditorGUILayout.HelpBox(
                "Tanah mengering setelah Wet Soil Duration. Max Dry Hours mulai dihitung setelah tanah kering; siram lagi sebelum batas itu untuk mencegah tanaman layu.",
                MessageType.Info);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Dampak ISPU", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuSensitivity"), new GUIContent("ISPU Sensitivity"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuTolerance"), new GUIContent("ISPU Tolerance"));
            EditorGUILayout.HelpBox(
                $"ISPU efektif = ISPU global x sensitivity. Contoh: 100 x {crop.ispuSensitivity:0.###} = {100f * crop.ispuSensitivity:0.###}. Tanaman mati jika nilai efektif melewati tolerance.",
                MessageType.Info);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Kontribusi ISPU Harian", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuReductionPerWater"), new GUIContent("ISPU Reduction When Watered"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuIncreasePerDryDay"), new GUIContent("ISPU Increase Per Dry Day"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuReductionPerHarvest"), new GUIContent("ISPU Reduction Per Harvest"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Sprite per Stage (di atas tanah)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage1"), new GUIContent("Sprite Stage 1"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage2"), new GUIContent("Sprite Stage 2"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage3"), new GUIContent("Sprite Stage 3"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteMature"), new GUIContent("Sprite Mature (Opsional)"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteHarvest"), new GUIContent("Sprite Harvest"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("deadSprite"), new GUIContent("Sprite Tanaman Mati"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Icon Inventory", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("seedInventoryIcon"), new GUIContent("Icon Bibit"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("harvestInventoryIcon"), new GUIContent("Icon Hasil Panen"));
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawStageDurations()
    {
        SerializedProperty durations = serializedObject.FindProperty("stageDurationsHours");
        EditorGUILayout.PropertyField(durations, new GUIContent("Durasi Transisi (Jam Game)"), false);
        if (!durations.isExpanded)
            return;

        EditorGUI.indentLevel++;
        durations.arraySize = Mathf.Max(1, EditorGUILayout.IntField("Jumlah Transisi", durations.arraySize));
        for (int i = 0; i < durations.arraySize; i++)
        {
            string fromStage = i == 0 ? "Seed" : $"Stage {i}";
            string toStage = i == durations.arraySize - 1 ? "Harvest" : $"Stage {i + 1}";
            EditorGUILayout.PropertyField(
                durations.GetArrayElementAtIndex(i),
                new GUIContent($"{fromStage} -> {toStage}"));
        }
        EditorGUI.indentLevel--;
    }
}
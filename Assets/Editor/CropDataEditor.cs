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
            EditorGUILayout.PropertyField(serializedObject.FindProperty("growthDuration"), new GUIContent("Growth Duration (Detik)"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuSensitivity"), new GUIContent("ISPU Sensitivity"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Perubahan ISPU", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuReductionWhenWatered"), new GUIContent("Saat Disiram"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ispuIncreaseWhenNotWatered"), new GUIContent("Naik Jika Tidak Disiram"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Ketahanan Tanpa Air", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("unwateredTimeLimit"), new GUIContent("Batas Waktu"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("unwateredTimeUnit"), new GUIContent("Satuan Waktu"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maxWaterings"), new GUIContent("Maks. Siram (kali)"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Sprite per Stage (di atas tanah)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage1"), new GUIContent("Sprite Stage 1"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage2"), new GUIContent("Sprite Stage 2"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteStage3"), new GUIContent("Sprite Stage 3"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteHarvest"), new GUIContent("Sprite Harvest"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("deadSprite"), new GUIContent("Sprite Tanaman Mati"));

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Icon Inventory", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("seedInventoryIcon"), new GUIContent("Icon Bibit"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("harvestInventoryIcon"), new GUIContent("Icon Hasil Panen"));
        }

        serializedObject.ApplyModifiedProperties();
    }
}
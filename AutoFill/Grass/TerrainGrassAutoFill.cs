using UnityEngine;
using UnityEditor;

namespace ZombieSurvival
{
    /// <summary>
    /// Editor tool to automatically fill terrain with grass details
    /// </summary>
    public class TerrainGrassAutoFill : EditorWindow
    {
        private Terrain terrain;

        [Header("Base Grass (First 2 layers)")]
        private int baseGrassMinDensity = 500;
        private int baseGrassMaxDensity = 1000;

        [Header("Flowers (Remaining layers)")]
        private int flowerMinDensity = 100;
        private int flowerMaxDensity = 300;

        [Header("Advanced")]
        private int clumpSize = 1; // 1 = no clumping, 2+ = clumps
        private float clumpChance = 100f; // Percentage chance to place grass
        private bool randomizeDensity = true;

        [MenuItem("Tools/Terrain Grass Auto Fill")]
        public static void ShowWindow()
        {
            GetWindow<TerrainGrassAutoFill>("Grass Auto Fill");
        }

        private void OnGUI()
        {
            GUILayout.Label("Terrain Grass Auto Fill", EditorStyles.boldLabel);
            GUILayout.Space(10);

            terrain = (Terrain)EditorGUILayout.ObjectField("Terrain", terrain, typeof(Terrain), true);

            GUILayout.Space(10);
            GUILayout.Label("Base Grass Density (First 2 layers)", EditorStyles.boldLabel);
            baseGrassMinDensity = EditorGUILayout.IntSlider("Min Density", baseGrassMinDensity, 1, 2000);
            baseGrassMaxDensity = EditorGUILayout.IntSlider("Max Density", baseGrassMaxDensity, 1, 2000);

            GUILayout.Space(10);
            GUILayout.Label("Flower Density (Remaining layers)", EditorStyles.boldLabel);
            flowerMinDensity = EditorGUILayout.IntSlider("Min Density", flowerMinDensity, 0, 1000);
            flowerMaxDensity = EditorGUILayout.IntSlider("Max Density", flowerMaxDensity, 0, 1000);

            GUILayout.Space(10);
            GUILayout.Label("Advanced Settings", EditorStyles.boldLabel);
            clumpSize = EditorGUILayout.IntSlider("Clump Size", clumpSize, 1, 5);
            clumpChance = EditorGUILayout.Slider("Coverage %", clumpChance, 10f, 100f);
            randomizeDensity = EditorGUILayout.Toggle("Randomize Density", randomizeDensity);

            GUILayout.Space(10);
            EditorGUILayout.HelpBox("🌿 INSANE DENSITY MODE! 🌿\nRange: 1-2000 for grass\nHigher = MORE grass!\n\nUse MEGA DENSE or MAXIMUM presets for huge terrains!", MessageType.Info);

            GUILayout.Space(10);

            if (terrain == null)
            {
                EditorGUILayout.HelpBox("Please assign a Terrain!", MessageType.Warning);
            }
            else
            {
                TerrainData terrainData = terrain.terrainData;
                int detailLayerCount = terrainData.detailPrototypes.Length;

                EditorGUILayout.HelpBox($"Found {detailLayerCount} grass types on terrain", MessageType.Info);

                if (detailLayerCount == 0)
                {
                    EditorGUILayout.HelpBox("No grass details found on terrain! Add grass in Paint Details first.", MessageType.Error);
                }
            }

            GUILayout.Space(10);

            GUILayout.Space(10);
            GUILayout.Label("Quick Presets", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("MEGA DENSE", GUILayout.Height(30)))
            {
                baseGrassMinDensity = 800;
                baseGrassMaxDensity = 1500;
                flowerMinDensity = 200;
                flowerMaxDensity = 500;
                clumpSize = 1;
                clumpChance = 100f;
            }
            if (GUILayout.Button("Dense Clumps", GUILayout.Height(30)))
            {
                baseGrassMinDensity = 600;
                baseGrassMaxDensity = 1000;
                flowerMinDensity = 100;
                flowerMaxDensity = 300;
                clumpSize = 3;
                clumpChance = 80f;
            }
            if (GUILayout.Button("MAXIMUM", GUILayout.Height(30)))
            {
                baseGrassMinDensity = 1500;
                baseGrassMaxDensity = 2000;
                flowerMinDensity = 500;
                flowerMaxDensity = 1000;
                clumpSize = 1;
                clumpChance = 100f;
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);

            GUI.enabled = terrain != null && terrain.terrainData.detailPrototypes.Length > 0;

            if (GUILayout.Button("FILL ENTIRE TERRAIN WITH GRASS", GUILayout.Height(40)))
            {
                FillTerrainWithGrass();
            }

            GUI.enabled = true;

            GUILayout.Space(10);

            if (GUILayout.Button("Clear All Grass", GUILayout.Height(30)))
            {
                if (EditorUtility.DisplayDialog("Clear Grass", "Remove all grass from terrain?", "Yes", "Cancel"))
                {
                    ClearAllGrass();
                }
            }
        }

        private void FillTerrainWithGrass()
        {
            if (terrain == null) return;

            TerrainData terrainData = terrain.terrainData;
            int detailWidth = terrainData.detailWidth;
            int detailHeight = terrainData.detailHeight;
            int detailLayerCount = terrainData.detailPrototypes.Length;

            if (detailLayerCount == 0)
            {
                Debug.LogError("No detail layers found on terrain!");
                return;
            }

            EditorUtility.DisplayProgressBar("Filling Terrain with Grass", "Processing...", 0f);

            try
            {
                // For each grass type
                for (int layer = 0; layer < detailLayerCount; layer++)
                {
                    EditorUtility.DisplayProgressBar(
                        "Filling Terrain with Grass",
                        $"Processing layer {layer + 1}/{detailLayerCount}",
                        (float)layer / detailLayerCount
                    );

                    // Create detail map for this layer
                    int[,] detailMap = new int[detailHeight, detailWidth];

                    // Determine if this is base grass or flower layer
                    bool isBaseGrass = (layer < 2); // First 2 layers are base grass
                    int minDens = isBaseGrass ? baseGrassMinDensity : flowerMinDensity;
                    int maxDens = isBaseGrass ? baseGrassMaxDensity : flowerMaxDensity;

                    // Fill with grass
                    for (int y = 0; y < detailHeight; y++)
                    {
                        for (int x = 0; x < detailWidth; x++)
                        {
                            // Check coverage percentage
                            if (Random.Range(0f, 100f) > clumpChance)
                            {
                                detailMap[y, x] = 0; // Skip this spot
                                continue;
                            }

                            // Calculate density
                            int density = 0;
                            if (randomizeDensity)
                            {
                                // Random density for natural look
                                density = Random.Range(minDens, maxDens + 1);
                            }
                            else
                            {
                                // Fixed density
                                density = maxDens;
                            }

                            // Apply clumping
                            if (clumpSize > 1)
                            {
                                // Fill surrounding area (clump)
                                for (int cy = -clumpSize + 1; cy < clumpSize; cy++)
                                {
                                    for (int cx = -clumpSize + 1; cx < clumpSize; cx++)
                                    {
                                        int ny = y + cy;
                                        int nx = x + cx;

                                        if (ny >= 0 && ny < detailHeight && nx >= 0 && nx < detailWidth)
                                        {
                                            // Reduce density at edges of clump for natural look
                                            float edgeFactor = 1f - (Mathf.Abs(cy) + Mathf.Abs(cx)) / (float)(clumpSize * 2);
                                            int clumpDensity = Mathf.RoundToInt(density * edgeFactor);
                                            detailMap[ny, nx] = Mathf.Max(detailMap[ny, nx], clumpDensity);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                // No clumping, just place single grass
                                detailMap[y, x] = density;
                            }
                        }
                    }

                    // Apply to terrain
                    terrainData.SetDetailLayer(0, 0, layer, detailMap);
                }

                Debug.Log($"✅ Successfully filled terrain with {detailLayerCount} grass types!");
                EditorUtility.DisplayDialog("Success", $"Filled entire terrain with {detailLayerCount} grass types!", "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void ClearAllGrass()
        {
            if (terrain == null) return;

            TerrainData terrainData = terrain.terrainData;
            int detailWidth = terrainData.detailWidth;
            int detailHeight = terrainData.detailHeight;
            int detailLayerCount = terrainData.detailPrototypes.Length;

            EditorUtility.DisplayProgressBar("Clearing Grass", "Removing all grass...", 0f);

            try
            {
                int[,] emptyMap = new int[detailHeight, detailWidth];

                for (int layer = 0; layer < detailLayerCount; layer++)
                {
                    terrainData.SetDetailLayer(0, 0, layer, emptyMap);
                }

                Debug.Log("✅ Cleared all grass from terrain");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}

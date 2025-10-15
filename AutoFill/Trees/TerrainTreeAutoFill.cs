using UnityEngine;
using UnityEditor;

namespace ZombieSurvival
{
    /// <summary>
    /// Editor tool to automatically fill terrain with trees
    /// </summary>
    public class TerrainTreeAutoFill : EditorWindow
    {
        private Terrain terrain;

        [Header("Tree Density")]
        private int totalTrees = 500; // Total trees to place
        private float minSpacing = 5f; // Minimum distance between trees

        [Header("Tree Scale")]
        private float minScale = 0.8f;
        private float maxScale = 1.5f;

        [Header("Advanced")]
        private int placementAttempts = 1000; // Attempts to place trees
        private bool randomRotation = true;
        private bool avoidSteepSlopes = true;
        private float maxSlopeAngle = 30f;

        [MenuItem("Tools/Terrain Tree Auto Fill")]
        public static void ShowWindow()
        {
            GetWindow<TerrainTreeAutoFill>("Tree Auto Fill");
        }

        private void OnGUI()
        {
            GUILayout.Label("Terrain Tree Auto Fill", EditorStyles.boldLabel);
            GUILayout.Space(10);

            terrain = (Terrain)EditorGUILayout.ObjectField("Terrain", terrain, typeof(Terrain), true);

            GUILayout.Space(10);
            GUILayout.Label("Tree Density", EditorStyles.boldLabel);
            totalTrees = EditorGUILayout.IntSlider("Total Trees", totalTrees, 10, 5000);
            minSpacing = EditorGUILayout.Slider("Min Spacing (m)", minSpacing, 1f, 20f);

            GUILayout.Space(10);
            GUILayout.Label("Tree Scale Variation", EditorStyles.boldLabel);
            minScale = EditorGUILayout.Slider("Min Scale", minScale, 0.3f, 2f);
            maxScale = EditorGUILayout.Slider("Max Scale", maxScale, 0.3f, 3f);

            GUILayout.Space(10);
            GUILayout.Label("Advanced Settings", EditorStyles.boldLabel);
            placementAttempts = EditorGUILayout.IntSlider("Placement Attempts", placementAttempts, 100, 10000);
            randomRotation = EditorGUILayout.Toggle("Random Rotation", randomRotation);
            avoidSteepSlopes = EditorGUILayout.Toggle("Avoid Steep Slopes", avoidSteepSlopes);
            if (avoidSteepSlopes)
            {
                maxSlopeAngle = EditorGUILayout.Slider("Max Slope Angle", maxSlopeAngle, 0f, 90f);
            }

            GUILayout.Space(10);
            EditorGUILayout.HelpBox("🌲 TREE PLANTING MODE! 🌲\nTotal Trees: Exact number to plant\nMin Spacing: Prevents overlap\n\nRange: 10-5000 trees (much more reasonable!)", MessageType.Info);

            GUILayout.Space(10);

            if (terrain == null)
            {
                EditorGUILayout.HelpBox("Please assign a Terrain!", MessageType.Warning);
            }
            else
            {
                TerrainData terrainData = terrain.terrainData;
                int treePrototypeCount = terrainData.treePrototypes.Length;

                EditorGUILayout.HelpBox($"Found {treePrototypeCount} tree types on terrain", MessageType.Info);

                if (treePrototypeCount == 0)
                {
                    EditorGUILayout.HelpBox("No tree prototypes found! Add trees in terrain settings first.", MessageType.Error);
                }
            }

            GUILayout.Space(10);
            GUILayout.Label("Quick Presets", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Light Forest", GUILayout.Height(30)))
            {
                totalTrees = 200;
                minSpacing = 8f;
                minScale = 0.8f;
                maxScale = 1.3f;
            }
            if (GUILayout.Button("Dense Forest", GUILayout.Height(30)))
            {
                totalTrees = 800;
                minSpacing = 5f;
                minScale = 0.7f;
                maxScale = 1.5f;
            }
            if (GUILayout.Button("JUNGLE", GUILayout.Height(30)))
            {
                totalTrees = 2000;
                minSpacing = 3f;
                minScale = 0.6f;
                maxScale = 2f;
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);

            GUI.enabled = terrain != null && terrain.terrainData.treePrototypes.Length > 0;

            if (GUILayout.Button("FILL ENTIRE TERRAIN WITH TREES", GUILayout.Height(40)))
            {
                FillTerrainWithTrees();
            }

            GUI.enabled = true;

            GUILayout.Space(10);

            if (GUILayout.Button("Clear All Trees", GUILayout.Height(30)))
            {
                if (EditorUtility.DisplayDialog("Clear Trees", "Remove all trees from terrain?", "Yes", "Cancel"))
                {
                    ClearAllTrees();
                }
            }
        }

        private void FillTerrainWithTrees()
        {
            if (terrain == null) return;

            TerrainData terrainData = terrain.terrainData;
            int treePrototypeCount = terrainData.treePrototypes.Length;

            if (treePrototypeCount == 0)
            {
                Debug.LogError("No tree prototypes found on terrain!");
                return;
            }

            // Get terrain size for spacing calculations
            Vector3 terrainSize = terrainData.size;

            EditorUtility.DisplayProgressBar("Planting Trees", "Calculating positions...", 0f);

            try
            {
                System.Collections.Generic.List<TreeInstance> newTrees = new System.Collections.Generic.List<TreeInstance>();

                float minSpacingNormalized = minSpacing / terrainSize.x; // Normalize to 0-1 range

                int treesPlaced = 0;
                int attempts = 0;
                int maxAttempts = placementAttempts * totalTrees;

                while (treesPlaced < totalTrees && attempts < maxAttempts)
                {
                    attempts++;

                    // Random position on terrain (0-1 range)
                    Vector3 position = new Vector3(
                        Random.Range(0f, 1f),
                        0f,
                        Random.Range(0f, 1f)
                    );

                    // Get terrain height at this position
                    float height = terrainData.GetInterpolatedHeight(position.x, position.z);
                    position.y = height / terrainData.size.y; // Normalize height

                    // Check slope if enabled
                    if (avoidSteepSlopes)
                    {
                        float steepness = terrainData.GetSteepness(position.x, position.z);
                        if (steepness > maxSlopeAngle)
                        {
                            continue; // Too steep, skip
                        }
                    }

                    // Check spacing from other trees
                    bool tooClose = false;
                    foreach (TreeInstance existingTree in newTrees)
                    {
                        float distance = Vector3.Distance(
                            new Vector3(position.x, 0, position.z),
                            new Vector3(existingTree.position.x, 0, existingTree.position.z)
                        );

                        if (distance < minSpacingNormalized)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (tooClose) continue;

                    // Create tree instance
                    TreeInstance tree = new TreeInstance();
                    tree.position = position;
                    tree.prototypeIndex = Random.Range(0, treePrototypeCount);
                    tree.widthScale = Random.Range(minScale, maxScale);
                    tree.heightScale = Random.Range(minScale, maxScale);
                    tree.rotation = randomRotation ? Random.Range(0f, 2f * Mathf.PI) : 0f;
                    tree.color = Color.white;
                    tree.lightmapColor = Color.white;

                    newTrees.Add(tree);
                    treesPlaced++;

                    // Update progress bar
                    if (treesPlaced % 100 == 0)
                    {
                        EditorUtility.DisplayProgressBar(
                            "Planting Trees",
                            $"Planted {treesPlaced}/{totalTrees} trees...",
                            (float)treesPlaced / totalTrees
                        );
                    }
                }

                // Apply trees to terrain
                terrainData.treeInstances = newTrees.ToArray();
                terrain.Flush(); // Update terrain

                Debug.Log($"✅ Successfully planted {treesPlaced} trees on terrain!");
                EditorUtility.DisplayDialog("Success", $"Planted {treesPlaced} trees on terrain!", "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void ClearAllTrees()
        {
            if (terrain == null) return;

            TerrainData terrainData = terrain.terrainData;
            terrainData.treeInstances = new TreeInstance[0];
            terrain.Flush();

            Debug.Log("✅ Cleared all trees from terrain");
        }
    }
}

using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace ZombieSurvival
{
    /// <summary>
    /// Editor tool to scatter props (rocks, debris, etc.) on surfaces
    /// </summary>
    public class PropScatterTool : EditorWindow
    {
        private Terrain terrain;
        private GameObject targetMesh; // For scattering on meshes
        private List<GameObject> propPrefabs = new List<GameObject>();

        [Header("Scatter Settings")]
        private int totalProps = 100;
        private float minSpacing = 2f;
        private float scatterRadius = 50f; // Area to scatter in
        private Vector3 centerPosition = Vector3.zero;

        [Header("Scale Variation")]
        private float minScale = 0.8f;
        private float maxScale = 1.5f;
        private bool uniformScale = true;

        [Header("Rotation")]
        private bool randomRotation = true;
        private bool alignToSurface = true;
        private float maxRotationOffset = 15f; // Degrees to deviate from surface normal

        [Header("Advanced")]
        private bool avoidSteepSlopes = true;
        private float maxSlopeAngle = 45f;
        private int placementAttempts = 1000;
        private bool usePhysicsCheck = false;
        private LayerMask collisionMask = -1;
        private string parentObjectName = "ScatteredProps";

        private Vector2 scrollPosition;

        [MenuItem("Tools/Prop Scatter Tool")]
        public static void ShowWindow()
        {
            GetWindow<PropScatterTool>("Prop Scatter");
        }

        private void OnGUI()
        {
            GUILayout.Label("Prop Scatter Tool", EditorStyles.boldLabel);
            GUILayout.Space(10);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            GUILayout.Label("Surface", EditorStyles.boldLabel);
            terrain = (Terrain)EditorGUILayout.ObjectField("Terrain", terrain, typeof(Terrain), true);
            targetMesh = (GameObject)EditorGUILayout.ObjectField("Or Target Mesh", targetMesh, typeof(GameObject), true);

            if (terrain == null && targetMesh == null)
            {
                EditorGUILayout.HelpBox("Please assign either a Terrain or a Target Mesh!", MessageType.Warning);
            }

            GUILayout.Space(10);
            GUILayout.Label("Props to Scatter", EditorStyles.boldLabel);

            // Prop list
            for (int i = 0; i < propPrefabs.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                propPrefabs[i] = (GameObject)EditorGUILayout.ObjectField($"Prop {i + 1}", propPrefabs[i], typeof(GameObject), false);
                if (GUILayout.Button("X", GUILayout.Width(25)))
                {
                    propPrefabs.RemoveAt(i);
                    i--;
                }
                EditorGUILayout.EndHorizontal();
            }

            if (GUILayout.Button("Add Prop Slot"))
            {
                propPrefabs.Add(null);
            }

            if (propPrefabs.Count == 0)
            {
                EditorGUILayout.HelpBox("Add at least one prop prefab to scatter!", MessageType.Warning);
            }

            GUILayout.Space(10);
            GUILayout.Label("Scatter Settings", EditorStyles.boldLabel);
            totalProps = EditorGUILayout.IntSlider("Total Props", totalProps, 1, 5000);
            scatterRadius = EditorGUILayout.Slider("Scatter Radius (m)", scatterRadius, 5f, 500f);
            centerPosition = EditorGUILayout.Vector3Field("Center Position", centerPosition);

            if (GUILayout.Button("Use Scene View Center"))
            {
                SceneView sceneView = SceneView.lastActiveSceneView;
                if (sceneView != null)
                {
                    centerPosition = sceneView.pivot;
                }
            }

            minSpacing = EditorGUILayout.Slider("Min Spacing (m)", minSpacing, 0.1f, 20f);

            GUILayout.Space(10);
            GUILayout.Label("Scale Variation", EditorStyles.boldLabel);
            minScale = EditorGUILayout.Slider("Min Scale", minScale, 0.1f, 5f);
            maxScale = EditorGUILayout.Slider("Max Scale", maxScale, 0.1f, 5f);
            uniformScale = EditorGUILayout.Toggle("Uniform Scale", uniformScale);

            GUILayout.Space(10);
            GUILayout.Label("Rotation", EditorStyles.boldLabel);
            randomRotation = EditorGUILayout.Toggle("Random Y Rotation", randomRotation);
            alignToSurface = EditorGUILayout.Toggle("Align to Surface Normal", alignToSurface);
            if (alignToSurface)
            {
                maxRotationOffset = EditorGUILayout.Slider("Max Offset (degrees)", maxRotationOffset, 0f, 45f);
            }

            GUILayout.Space(10);
            GUILayout.Label("Advanced Settings", EditorStyles.boldLabel);
            avoidSteepSlopes = EditorGUILayout.Toggle("Avoid Steep Slopes", avoidSteepSlopes);
            if (avoidSteepSlopes)
            {
                maxSlopeAngle = EditorGUILayout.Slider("Max Slope Angle", maxSlopeAngle, 0f, 90f);
            }
            placementAttempts = EditorGUILayout.IntSlider("Placement Attempts", placementAttempts, 100, 10000);
            usePhysicsCheck = EditorGUILayout.Toggle("Physics Collision Check", usePhysicsCheck);
            if (usePhysicsCheck)
            {
                collisionMask = LayerMaskField("Collision Mask", collisionMask);
            }
            parentObjectName = EditorGUILayout.TextField("Parent Object Name", parentObjectName);

            GUILayout.Space(10);

            EditorGUILayout.HelpBox(
                $"Will scatter {totalProps} props within a {scatterRadius}m radius.\n" +
                $"Props will be placed as children of '{parentObjectName}'",
                MessageType.Info
            );

            GUILayout.Space(10);
            GUILayout.Label("Quick Presets", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Light Scatter", GUILayout.Height(30)))
            {
                totalProps = 50;
                minSpacing = 5f;
                scatterRadius = 50f;
            }
            if (GUILayout.Button("Dense Scatter", GUILayout.Height(30)))
            {
                totalProps = 200;
                minSpacing = 2f;
                scatterRadius = 50f;
            }
            if (GUILayout.Button("MAXIMUM", GUILayout.Height(30)))
            {
                totalProps = 1000;
                minSpacing = 1f;
                scatterRadius = 100f;
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);

            bool canScatter = (terrain != null || targetMesh != null) && propPrefabs.Count > 0 && propPrefabs.TrueForAll(p => p != null);
            GUI.enabled = canScatter;

            if (GUILayout.Button("SCATTER PROPS", GUILayout.Height(40)))
            {
                ScatterProps();
            }

            GUI.enabled = true;

            if (!canScatter)
            {
                EditorGUILayout.HelpBox("Configure all settings and add props before scattering!", MessageType.Warning);
            }

            GUILayout.Space(10);

            // Clear/Remove section
            GameObject existingParent = GameObject.Find(parentObjectName);
            if (existingParent != null)
            {
                int childCount = existingParent.transform.childCount;
                EditorGUILayout.HelpBox($"Found '{parentObjectName}' with {childCount} prop(s)", MessageType.Info);

                GUI.backgroundColor = new Color(1f, 0.5f, 0.5f); // Light red
                if (GUILayout.Button($"Clear All Props from '{parentObjectName}'", GUILayout.Height(35)))
                {
                    if (EditorUtility.DisplayDialog(
                        "Clear Scattered Props?",
                        $"This will delete '{parentObjectName}' and all {childCount} scattered prop(s).\n\nThis can be undone with Ctrl+Z.",
                        "Clear",
                        "Cancel"))
                    {
                        ClearScatteredProps();
                    }
                }
                GUI.backgroundColor = Color.white;
            }
            else
            {
                EditorGUILayout.HelpBox($"No '{parentObjectName}' object found in scene", MessageType.None);
            }

            EditorGUILayout.EndScrollView();
        }

        private void ScatterProps()
        {
            EditorUtility.DisplayProgressBar("Scattering Props", "Placing props...", 0f);

            try
            {
                // Create parent object
                GameObject parent = GameObject.Find(parentObjectName);
                if (parent == null)
                {
                    parent = new GameObject(parentObjectName);
                    Undo.RegisterCreatedObjectUndo(parent, "Create Prop Parent");
                }

                List<Vector3> placedPositions = new List<Vector3>();
                int propsPlaced = 0;
                int attempts = 0;
                int maxAttempts = placementAttempts * totalProps;

                while (propsPlaced < totalProps && attempts < maxAttempts)
                {
                    attempts++;

                    // Random position within radius
                    Vector2 randomCircle = Random.insideUnitCircle * scatterRadius;
                    Vector3 testPosition = centerPosition + new Vector3(randomCircle.x, 0, randomCircle.y);

                    // Raycast to find surface
                    RaycastHit hit;
                    bool foundSurface = false;
                    Vector3 surfacePosition = Vector3.zero;
                    Vector3 surfaceNormal = Vector3.up;

                    if (terrain != null)
                    {
                        // Terrain mode
                        TerrainData terrainData = terrain.terrainData;
                        Vector3 terrainPos = terrain.transform.position;

                        // Check if position is within terrain bounds
                        if (testPosition.x >= terrainPos.x && testPosition.x <= terrainPos.x + terrainData.size.x &&
                            testPosition.z >= terrainPos.z && testPosition.z <= terrainPos.z + terrainData.size.z)
                        {
                            // Get terrain height
                            float terrainHeight = terrain.SampleHeight(testPosition);
                            surfacePosition = new Vector3(testPosition.x, terrainHeight, testPosition.z);

                            // Get terrain normal
                            float x = (testPosition.x - terrainPos.x) / terrainData.size.x;
                            float z = (testPosition.z - terrainPos.z) / terrainData.size.z;
                            surfaceNormal = terrainData.GetInterpolatedNormal(x, z);

                            // Check slope
                            if (avoidSteepSlopes)
                            {
                                float angle = Vector3.Angle(surfaceNormal, Vector3.up);
                                if (angle > maxSlopeAngle)
                                {
                                    continue;
                                }
                            }

                            foundSurface = true;
                        }
                    }
                    else if (targetMesh != null)
                    {
                        // Mesh mode - raycast from above
                        Vector3 rayStart = testPosition + Vector3.up * 1000f;
                        if (Physics.Raycast(rayStart, Vector3.down, out hit, 2000f, collisionMask))
                        {
                            surfacePosition = hit.point;
                            surfaceNormal = hit.normal;

                            // Check slope
                            if (avoidSteepSlopes)
                            {
                                float angle = Vector3.Angle(surfaceNormal, Vector3.up);
                                if (angle > maxSlopeAngle)
                                {
                                    continue;
                                }
                            }

                            foundSurface = true;
                        }
                    }

                    if (!foundSurface) continue;

                    // Check spacing
                    bool tooClose = false;
                    foreach (Vector3 placedPos in placedPositions)
                    {
                        if (Vector3.Distance(surfacePosition, placedPos) < minSpacing)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    // Physics overlap check
                    if (usePhysicsCheck)
                    {
                        if (Physics.CheckSphere(surfacePosition, minSpacing * 0.5f, collisionMask))
                        {
                            continue;
                        }
                    }

                    // Choose random prop
                    GameObject prefab = propPrefabs[Random.Range(0, propPrefabs.Count)];

                    // Calculate rotation
                    Quaternion rotation = Quaternion.identity;
                    if (alignToSurface)
                    {
                        rotation = Quaternion.FromToRotation(Vector3.up, surfaceNormal);
                        if (maxRotationOffset > 0)
                        {
                            rotation *= Quaternion.Euler(
                                Random.Range(-maxRotationOffset, maxRotationOffset),
                                0,
                                Random.Range(-maxRotationOffset, maxRotationOffset)
                            );
                        }
                    }
                    if (randomRotation)
                    {
                        rotation *= Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    }

                    // Calculate scale
                    Vector3 scale;
                    if (uniformScale)
                    {
                        float s = Random.Range(minScale, maxScale);
                        scale = new Vector3(s, s, s);
                    }
                    else
                    {
                        scale = new Vector3(
                            Random.Range(minScale, maxScale),
                            Random.Range(minScale, maxScale),
                            Random.Range(minScale, maxScale)
                        );
                    }

                    // Instantiate prop
                    GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    prop.transform.position = surfacePosition;
                    prop.transform.rotation = rotation;
                    prop.transform.localScale = scale;
                    prop.transform.parent = parent.transform;

                    Undo.RegisterCreatedObjectUndo(prop, "Scatter Prop");

                    placedPositions.Add(surfacePosition);
                    propsPlaced++;

                    // Update progress
                    if (propsPlaced % 10 == 0)
                    {
                        EditorUtility.DisplayProgressBar(
                            "Scattering Props",
                            $"Placed {propsPlaced}/{totalProps} props...",
                            (float)propsPlaced / totalProps
                        );
                    }
                }

                Debug.Log($"✅ Successfully scattered {propsPlaced} props!");
                EditorUtility.DisplayDialog("Success", $"Scattered {propsPlaced} props!", "OK");

                Selection.activeGameObject = parent;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void ClearScatteredProps()
        {
            GameObject parent = GameObject.Find(parentObjectName);
            if (parent != null)
            {
                int childCount = parent.transform.childCount;
                Undo.DestroyObjectImmediate(parent);
                Debug.Log($"✅ Cleared {childCount} scattered props from '{parentObjectName}'");
                EditorUtility.DisplayDialog("Props Cleared", $"Deleted '{parentObjectName}' and {childCount} prop(s)", "OK");
            }
            else
            {
                Debug.LogWarning($"Could not find '{parentObjectName}' in scene");
            }
        }

        private LayerMask LayerMaskField(string label, LayerMask layerMask)
        {
            List<string> layers = new List<string>();
            for (int i = 0; i < 32; i++)
            {
                string layerName = LayerMask.LayerToName(i);
                if (layerName.Length > 0)
                {
                    layers.Add(layerName);
                }
            }

            int maskWithoutEmpty = 0;
            for (int i = 0; i < layers.Count; i++)
            {
                if (((1 << LayerMask.NameToLayer(layers[i])) & layerMask.value) > 0)
                {
                    maskWithoutEmpty |= (1 << i);
                }
            }

            maskWithoutEmpty = EditorGUILayout.MaskField(label, maskWithoutEmpty, layers.ToArray());

            int mask = 0;
            for (int i = 0; i < layers.Count; i++)
            {
                if ((maskWithoutEmpty & (1 << i)) > 0)
                {
                    mask |= (1 << LayerMask.NameToLayer(layers[i]));
                }
            }

            layerMask.value = mask;
            return layerMask;
        }
    }
}

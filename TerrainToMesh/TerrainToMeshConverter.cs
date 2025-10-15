using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace ZombieSurvival
{
    /// <summary>
    /// Editor tool to convert terrain to optimized mesh
    /// </summary>
    public class TerrainToMeshConverter : EditorWindow
    {
        private Terrain terrain;
        private int resolution = 512; // Mesh resolution (lower = more optimized)
        private bool generateCollider = true;
        private bool preserveTextures = false;
        private string savePath = "Assets/GeneratedMeshes/";
        private string meshName = "TerrainMesh";

        [MenuItem("Tools/Terrain to Mesh Converter")]
        public static void ShowWindow()
        {
            GetWindow<TerrainToMeshConverter>("Terrain to Mesh");
        }

        private void OnGUI()
        {
            GUILayout.Label("Terrain to Mesh Converter", EditorStyles.boldLabel);
            GUILayout.Space(10);

            terrain = (Terrain)EditorGUILayout.ObjectField("Terrain", terrain, typeof(Terrain), true);

            GUILayout.Space(10);
            GUILayout.Label("Mesh Settings", EditorStyles.boldLabel);

            resolution = EditorGUILayout.IntSlider("Resolution", resolution, 32, 2048);

            int totalVerts = resolution * resolution;
            if (totalVerts > 65535)
            {
                EditorGUILayout.HelpBox($"Mesh will have {totalVerts:N0} vertices\n(Using 32-bit indices - exceeds 16-bit limit)", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox($"Mesh will have {totalVerts:N0} vertices", MessageType.Info);
            }

            meshName = EditorGUILayout.TextField("Mesh Name", meshName);
            savePath = EditorGUILayout.TextField("Save Path", savePath);

            GUILayout.Space(10);
            GUILayout.Label("Options", EditorStyles.boldLabel);
            generateCollider = EditorGUILayout.Toggle("Generate Mesh Collider", generateCollider);
            preserveTextures = EditorGUILayout.Toggle("Copy Material (Beta)", preserveTextures);

            GUILayout.Space(10);

            if (terrain == null)
            {
                EditorGUILayout.HelpBox("Please assign a Terrain!", MessageType.Warning);
            }
            else
            {
                TerrainData terrainData = terrain.terrainData;
                Vector3 size = terrainData.size;
                EditorGUILayout.HelpBox(
                    $"Terrain Size: {size.x}x{size.z}m\nHeight: {size.y}m\n" +
                    $"Original Resolution: {terrainData.heightmapResolution}x{terrainData.heightmapResolution}",
                    MessageType.Info
                );

                // Calculate approximate poly count
                int polyCount = (resolution - 1) * (resolution - 1) * 2;
                EditorGUILayout.HelpBox($"Approximate Poly Count: {polyCount:N0} triangles", MessageType.None);
            }

            GUILayout.Space(10);

            GUI.enabled = terrain != null;

            if (GUILayout.Button("Convert to Mesh", GUILayout.Height(40)))
            {
                ConvertTerrainToMesh();
            }

            GUI.enabled = true;

            GUILayout.Space(10);
            EditorGUILayout.HelpBox(
                "This tool converts terrain to a static mesh for better performance.\n\n" +
                "Lower resolution = better performance but less detail.\n" +
                "Recommended: 256-512 for most cases.",
                MessageType.Info
            );
        }

        private void ConvertTerrainToMesh()
        {
            if (terrain == null) return;

            TerrainData terrainData = terrain.terrainData;
            Vector3 terrainSize = terrainData.size;

            EditorUtility.DisplayProgressBar("Converting Terrain", "Generating mesh...", 0f);

            try
            {
                // Create mesh
                Mesh mesh = new Mesh();
                mesh.name = meshName;

                // Calculate vertices
                int width = resolution;
                int height = resolution;
                int totalVertices = width * height;

                // Enable 32-bit indices if we exceed 65k vertices (Unity's 16-bit limit)
                if (totalVertices > 65535)
                {
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    Debug.Log($"Using 32-bit index buffer for {totalVertices:N0} vertices (exceeds 16-bit limit of 65,535)");
                }

                Vector3[] vertices = new Vector3[totalVertices];
                Vector2[] uvs = new Vector2[totalVertices];
                int[] triangles = new int[(width - 1) * (height - 1) * 6];

                // Generate vertices and UVs
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float xCoord = (float)x / (width - 1);
                        float yCoord = (float)y / (height - 1);

                        // Get height from terrain
                        float terrainHeight = terrainData.GetInterpolatedHeight(xCoord, yCoord);

                        int index = y * width + x;
                        vertices[index] = new Vector3(
                            xCoord * terrainSize.x,
                            terrainHeight,
                            yCoord * terrainSize.z
                        );
                        uvs[index] = new Vector2(xCoord, yCoord);
                    }

                    if (y % 10 == 0)
                    {
                        EditorUtility.DisplayProgressBar(
                            "Converting Terrain",
                            $"Generating vertices... {y}/{height}",
                            (float)y / height * 0.5f
                        );
                    }
                }

                // Generate triangles
                int triIndex = 0;
                for (int y = 0; y < height - 1; y++)
                {
                    for (int x = 0; x < width - 1; x++)
                    {
                        int bottomLeft = y * width + x;
                        int bottomRight = bottomLeft + 1;
                        int topLeft = (y + 1) * width + x;
                        int topRight = topLeft + 1;

                        // First triangle
                        triangles[triIndex++] = bottomLeft;
                        triangles[triIndex++] = topLeft;
                        triangles[triIndex++] = bottomRight;

                        // Second triangle
                        triangles[triIndex++] = bottomRight;
                        triangles[triIndex++] = topLeft;
                        triangles[triIndex++] = topRight;
                    }

                    if (y % 10 == 0)
                    {
                        EditorUtility.DisplayProgressBar(
                            "Converting Terrain",
                            $"Generating triangles... {y}/{height - 1}",
                            0.5f + (float)y / height * 0.5f
                        );
                    }
                }

                mesh.vertices = vertices;
                mesh.triangles = triangles;
                mesh.uv = uvs;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                // Save mesh
                if (!System.IO.Directory.Exists(savePath))
                {
                    System.IO.Directory.CreateDirectory(savePath);
                }

                string assetPath = savePath + meshName + ".asset";
                AssetDatabase.CreateAsset(mesh, assetPath);

                // Create GameObject with mesh
                GameObject meshObject = new GameObject(meshName);
                meshObject.transform.position = terrain.transform.position;
                meshObject.transform.rotation = terrain.transform.rotation;
                meshObject.transform.localScale = Vector3.one;

                MeshFilter meshFilter = meshObject.AddComponent<MeshFilter>();
                meshFilter.sharedMesh = mesh;

                MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();

                // Copy material if possible
                if (preserveTextures && terrain.materialTemplate != null)
                {
                    meshRenderer.sharedMaterial = terrain.materialTemplate;
                }
                else
                {
                    meshRenderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Diffuse.mat");
                }

                // Add collider if requested
                if (generateCollider)
                {
                    MeshCollider collider = meshObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = mesh;
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Selection.activeGameObject = meshObject;
                EditorGUIUtility.PingObject(mesh);

                // Debug info
                Bounds meshBounds = mesh.bounds;
                Debug.Log($"✅ Successfully converted terrain to mesh!\n" +
                    $"Mesh saved to: {assetPath}\n" +
                    $"Vertices: {vertices.Length:N0}\n" +
                    $"Triangles: {triangles.Length / 3:N0}\n" +
                    $"Terrain Size: {terrainSize.x} x {terrainSize.z} x {terrainSize.y}\n" +
                    $"Mesh Bounds Size: {meshBounds.size.x:F2} x {meshBounds.size.z:F2} x {meshBounds.size.y:F2}\n" +
                    $"Mesh Bounds Center: {meshBounds.center}");

                EditorUtility.DisplayDialog(
                    "Success",
                    $"Terrain converted to mesh!\n\n" +
                    $"Vertices: {vertices.Length:N0}\n" +
                    $"Triangles: {triangles.Length / 3:N0}\n\n" +
                    $"Terrain Size: {terrainSize.x:F1} x {terrainSize.z:F1} x {terrainSize.y:F1}\n" +
                    $"Mesh Size: {meshBounds.size.x:F1} x {meshBounds.size.z:F1} x {meshBounds.size.y:F1}\n\n" +
                    $"Mesh saved to: {assetPath}",
                    "OK"
                );
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}

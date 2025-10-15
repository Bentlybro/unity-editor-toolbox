using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace ZombieSurvival
{
    /// <summary>
    /// Editor tool to find unused assets and missing references
    /// </summary>
    public class UnusedAssetFinder : EditorWindow
    {
        private Vector2 scrollPosition;
        private List<string> unusedAssets = new List<string>();
        private List<string> missingReferences = new List<string>();
        private bool isScanning = false;
        private bool showUnused = true;
        private bool showMissing = true;
        private long totalSize = 0;
        private string searchFolder = "Assets";

        private bool scanTextures = true;
        private bool scanMaterials = true;
        private bool scanPrefabs = true;
        private bool scanModels = true;
        private bool scanAudio = true;
        private bool scanScripts = false; // Dangerous to delete scripts

        [MenuItem("Tools/Unused Asset Finder")]
        public static void ShowWindow()
        {
            GetWindow<UnusedAssetFinder>("Asset Finder");
        }

        private void OnGUI()
        {
            GUILayout.Label("Unused Asset Finder", EditorStyles.boldLabel);
            GUILayout.Space(10);

            GUILayout.Label("Scan Settings", EditorStyles.boldLabel);
            searchFolder = EditorGUILayout.TextField("Search Folder", searchFolder);

            GUILayout.Space(5);
            GUILayout.Label("Asset Types to Scan:", EditorStyles.miniBoldLabel);
            scanTextures = EditorGUILayout.Toggle("Textures", scanTextures);
            scanMaterials = EditorGUILayout.Toggle("Materials", scanMaterials);
            scanPrefabs = EditorGUILayout.Toggle("Prefabs", scanPrefabs);
            scanModels = EditorGUILayout.Toggle("Models (FBX, OBJ)", scanModels);
            scanAudio = EditorGUILayout.Toggle("Audio", scanAudio);
            scanScripts = EditorGUILayout.Toggle("Scripts (⚠ Be Careful!)", scanScripts);

            GUILayout.Space(10);

            GUI.enabled = !isScanning;

            if (GUILayout.Button("Scan for Unused Assets", GUILayout.Height(40)))
            {
                ScanForUnusedAssets();
            }

            if (GUILayout.Button("Find Missing References", GUILayout.Height(40)))
            {
                FindMissingReferences();
            }

            GUI.enabled = true;

            GUILayout.Space(10);

            // Results display
            if (unusedAssets.Count > 0 || missingReferences.Count > 0)
            {
                GUILayout.Label("Results", EditorStyles.boldLabel);

                EditorGUILayout.BeginHorizontal();
                showUnused = GUILayout.Toggle(showUnused, $"Unused Assets ({unusedAssets.Count})", "Button");
                showMissing = GUILayout.Toggle(showMissing, $"Missing References ({missingReferences.Count})", "Button");
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);

                scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(300));

                // Show unused assets
                if (showUnused && unusedAssets.Count > 0)
                {
                    GUILayout.Label($"Unused Assets: {unusedAssets.Count} ({FormatBytes(totalSize)} wasted)", EditorStyles.boldLabel);

                    foreach (string assetPath in unusedAssets)
                    {
                        EditorGUILayout.BeginHorizontal();

                        if (GUILayout.Button("Select", GUILayout.Width(60)))
                        {
                            Object obj = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
                            Selection.activeObject = obj;
                            EditorGUIUtility.PingObject(obj);
                        }

                        GUILayout.Label(assetPath, EditorStyles.miniLabel);

                        EditorGUILayout.EndHorizontal();
                    }
                }

                // Show missing references
                if (showMissing && missingReferences.Count > 0)
                {
                    GUILayout.Label($"Missing References: {missingReferences.Count}", EditorStyles.boldLabel);

                    foreach (string reference in missingReferences)
                    {
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.Label("⚠", GUILayout.Width(20));
                        GUILayout.Label(reference, EditorStyles.miniLabel);
                        EditorGUILayout.EndHorizontal();
                    }
                }

                EditorGUILayout.EndScrollView();

                GUILayout.Space(10);

                // Action buttons
                if (unusedAssets.Count > 0)
                {
                    EditorGUILayout.BeginHorizontal();

                    if (GUILayout.Button("Export List to Text", GUILayout.Height(30)))
                    {
                        ExportListToFile();
                    }

                    GUI.backgroundColor = Color.red;
                    if (GUILayout.Button("Delete All Unused (⚠ DANGER!)", GUILayout.Height(30)))
                    {
                        if (EditorUtility.DisplayDialog(
                            "Delete Unused Assets?",
                            $"This will permanently delete {unusedAssets.Count} unused assets ({FormatBytes(totalSize)}).\n\nThis action cannot be undone!\n\nRecommended: Export list first, then review carefully.",
                            "Delete",
                            "Cancel"))
                        {
                            DeleteUnusedAssets();
                        }
                    }
                    GUI.backgroundColor = Color.white;

                    EditorGUILayout.EndHorizontal();
                }
            }
            else if (!isScanning)
            {
                GUILayout.Space(10);
                EditorGUILayout.HelpBox(
                    "Click 'Scan for Unused Assets' to find assets not referenced anywhere in your project.\n\n" +
                    "Click 'Find Missing References' to find broken references in your scenes and prefabs.\n\n" +
                    "⚠ WARNING: Always backup your project before deleting assets!",
                    MessageType.Info
                );
            }

            if (isScanning)
            {
                EditorGUILayout.HelpBox("Scanning... This may take a while for large projects.", MessageType.Info);
            }
        }

        private void ScanForUnusedAssets()
        {
            isScanning = true;
            unusedAssets.Clear();
            totalSize = 0;

            EditorUtility.DisplayProgressBar("Scanning Assets", "Finding all assets...", 0f);

            try
            {
                // Get all assets in the search folder
                string[] allAssets = AssetDatabase.GetAllAssetPaths()
                    .Where(path => path.StartsWith(searchFolder) && !AssetDatabase.IsValidFolder(path))
                    .ToArray();

                // Filter by type
                List<string> assetsToCheck = new List<string>();
                foreach (string asset in allAssets)
                {
                    string ext = Path.GetExtension(asset).ToLower();

                    if (scanTextures && (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tga" || ext == ".psd"))
                        assetsToCheck.Add(asset);
                    else if (scanMaterials && ext == ".mat")
                        assetsToCheck.Add(asset);
                    else if (scanPrefabs && ext == ".prefab")
                        assetsToCheck.Add(asset);
                    else if (scanModels && (ext == ".fbx" || ext == ".obj" || ext == ".blend"))
                        assetsToCheck.Add(asset);
                    else if (scanAudio && (ext == ".wav" || ext == ".mp3" || ext == ".ogg"))
                        assetsToCheck.Add(asset);
                    else if (scanScripts && ext == ".cs")
                        assetsToCheck.Add(asset);
                }

                // Find dependencies for all scenes and assets
                HashSet<string> usedAssets = new HashSet<string>();

                // Check all scenes
                string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
                for (int i = 0; i < sceneGuids.Length; i++)
                {
                    string scenePath = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
                    EditorUtility.DisplayProgressBar("Scanning Assets", $"Checking scene: {scenePath}", (float)i / sceneGuids.Length * 0.5f);

                    string[] dependencies = AssetDatabase.GetDependencies(scenePath, true);
                    foreach (string dep in dependencies)
                    {
                        usedAssets.Add(dep);
                    }
                }

                // Check all prefabs
                string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
                for (int i = 0; i < prefabGuids.Length; i++)
                {
                    string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                    EditorUtility.DisplayProgressBar("Scanning Assets", $"Checking prefab: {prefabPath}", 0.5f + (float)i / prefabGuids.Length * 0.5f);

                    string[] dependencies = AssetDatabase.GetDependencies(prefabPath, true);
                    foreach (string dep in dependencies)
                    {
                        usedAssets.Add(dep);
                    }
                }

                // Find unused assets
                foreach (string asset in assetsToCheck)
                {
                    if (!usedAssets.Contains(asset))
                    {
                        unusedAssets.Add(asset);

                        // Calculate size
                        FileInfo fileInfo = new FileInfo(asset);
                        if (fileInfo.Exists)
                        {
                            totalSize += fileInfo.Length;
                        }
                    }
                }

                Debug.Log($"✅ Scan complete! Found {unusedAssets.Count} unused assets ({FormatBytes(totalSize)})");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                isScanning = false;
                Repaint();
            }
        }

        private void FindMissingReferences()
        {
            missingReferences.Clear();

            EditorUtility.DisplayProgressBar("Finding Missing References", "Scanning...", 0f);

            try
            {
                // Check all prefabs
                string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
                for (int i = 0; i < prefabGuids.Length; i++)
                {
                    string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                    EditorUtility.DisplayProgressBar("Finding Missing References", $"Checking: {prefabPath}", (float)i / prefabGuids.Length);

                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (prefab != null)
                    {
                        CheckGameObjectForMissingReferences(prefab, prefabPath);
                    }
                }

                Debug.Log($"✅ Found {missingReferences.Count} missing references");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Repaint();
            }
        }

        private void CheckGameObjectForMissingReferences(GameObject obj, string assetPath)
        {
            Component[] components = obj.GetComponentsInChildren<Component>(true);
            foreach (Component component in components)
            {
                if (component == null)
                {
                    missingReferences.Add($"{assetPath} -> Missing Component on {obj.name}");
                    continue;
                }

                SerializedObject so = new SerializedObject(component);
                SerializedProperty sp = so.GetIterator();

                while (sp.NextVisible(true))
                {
                    if (sp.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        if (sp.objectReferenceValue == null && sp.objectReferenceInstanceIDValue != 0)
                        {
                            missingReferences.Add($"{assetPath} -> {component.GetType().Name}.{sp.name} on {obj.name}");
                        }
                    }
                }
            }
        }

        private void DeleteUnusedAssets()
        {
            EditorUtility.DisplayProgressBar("Deleting Assets", "Removing unused assets...", 0f);

            try
            {
                for (int i = 0; i < unusedAssets.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Deleting Assets", $"Deleting: {unusedAssets[i]}", (float)i / unusedAssets.Count);
                    AssetDatabase.DeleteAsset(unusedAssets[i]);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log($"✅ Deleted {unusedAssets.Count} unused assets");

                unusedAssets.Clear();
                totalSize = 0;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Repaint();
            }
        }

        private void ExportListToFile()
        {
            string path = EditorUtility.SaveFilePanel("Export Unused Assets List", "", "UnusedAssets.txt", "txt");
            if (!string.IsNullOrEmpty(path))
            {
                using (StreamWriter writer = new StreamWriter(path))
                {
                    writer.WriteLine($"Unused Assets Report - {System.DateTime.Now}");
                    writer.WriteLine($"Total: {unusedAssets.Count} assets ({FormatBytes(totalSize)})");
                    writer.WriteLine("".PadRight(80, '='));
                    writer.WriteLine();

                    foreach (string asset in unusedAssets)
                    {
                        writer.WriteLine(asset);
                    }
                }

                Debug.Log($"✅ Exported list to: {path}");
                EditorUtility.RevealInFinder(path);
            }
        }

        private string FormatBytes(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F2} KB";
            if (bytes < 1024 * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F2} MB";
            return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
        }
    }
}

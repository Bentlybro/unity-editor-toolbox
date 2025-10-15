using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace ZombieSurvival
{
    /// <summary>
    /// Editor tool for batch processing textures
    /// </summary>
    public class TextureBatchProcessor : EditorWindow
    {
        private enum ProcessMode
        {
            SelectedTextures,
            FolderScan
        }

        private enum Operation
        {
            ChangeImportSettings,
            Resize,
            ChangeCompression,
            ChangeFormat
        }

        private ProcessMode processMode = ProcessMode.SelectedTextures;
        private Operation operation = Operation.ChangeImportSettings;
        private string scanFolder = "Assets";
        private Vector2 scrollPosition;

        // Import Settings
        private TextureImporterType textureType = TextureImporterType.Default;
        private TextureImporterShape textureShape = TextureImporterShape.Texture2D;
        private bool sRGBTexture = true;
        private TextureImporterAlphaSource alphaSource = TextureImporterAlphaSource.FromInput;
        private bool alphaIsTransparency = false;
        private bool readWriteEnabled = false;
        private bool generateMipMaps = true;
        private FilterMode filterMode = FilterMode.Bilinear;
        private int anisoLevel = 1;
        private TextureWrapMode wrapMode = TextureWrapMode.Repeat;

        // Resize Settings
        private int maxTextureSize = 2048;
        private TextureImporterCompression compressionQuality = TextureImporterCompression.Compressed;

        // Format Settings
        private TextureImporterFormat textureFormat = TextureImporterFormat.Automatic;

        // Results
        private List<Texture2D> texturesToProcess = new List<Texture2D>();
        private int processedCount = 0;

        [MenuItem("Tools/Texture Batch Processor")]
        public static void ShowWindow()
        {
            GetWindow<TextureBatchProcessor>("Texture Batch");
        }

        private void OnGUI()
        {
            GUILayout.Label("Texture Batch Processor", EditorStyles.boldLabel);
            GUILayout.Space(10);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            // Mode Selection
            GUILayout.Label("Source", EditorStyles.boldLabel);
            processMode = (ProcessMode)EditorGUILayout.EnumPopup("Process Mode", processMode);

            if (processMode == ProcessMode.SelectedTextures)
            {
                int selectedCount = Selection.GetFiltered<Texture2D>(SelectionMode.Assets).Length;
                EditorGUILayout.HelpBox($"Selected: {selectedCount} texture(s)\nSelect textures in Project window", MessageType.Info);
            }
            else
            {
                scanFolder = EditorGUILayout.TextField("Scan Folder", scanFolder);
                if (GUILayout.Button("Scan Folder for Textures"))
                {
                    ScanFolderForTextures();
                }

                if (texturesToProcess.Count > 0)
                {
                    EditorGUILayout.HelpBox($"Found: {texturesToProcess.Count} texture(s)", MessageType.Info);
                }
            }

            GUILayout.Space(10);

            // Operation Selection
            GUILayout.Label("Operation", EditorStyles.boldLabel);
            operation = (Operation)EditorGUILayout.EnumPopup("Operation Type", operation);

            GUILayout.Space(10);

            // Operation-specific settings
            switch (operation)
            {
                case Operation.ChangeImportSettings:
                    DrawImportSettingsGUI();
                    break;

                case Operation.Resize:
                    DrawResizeGUI();
                    break;

                case Operation.ChangeCompression:
                    DrawCompressionGUI();
                    break;

                case Operation.ChangeFormat:
                    DrawFormatGUI();
                    break;
            }

            GUILayout.Space(10);

            // Process Button
            int textureCount = processMode == ProcessMode.SelectedTextures
                ? Selection.GetFiltered<Texture2D>(SelectionMode.Assets).Length
                : texturesToProcess.Count;

            GUI.enabled = textureCount > 0;

            if (GUILayout.Button($"Process {textureCount} Texture(s)", GUILayout.Height(40)))
            {
                ProcessTextures();
            }

            GUI.enabled = true;

            if (textureCount == 0)
            {
                EditorGUILayout.HelpBox("Select textures or scan a folder first!", MessageType.Warning);
            }

            if (processedCount > 0)
            {
                GUILayout.Space(10);
                EditorGUILayout.HelpBox($"✅ Last operation processed {processedCount} texture(s)", MessageType.Info);
            }

            GUILayout.Space(10);
            EditorGUILayout.HelpBox(
                "⚠ WARNING: This tool modifies texture import settings.\n" +
                "Always backup your project before batch processing!\n\n" +
                "Changes can be undone with Ctrl+Z immediately after processing.",
                MessageType.Warning
            );

            EditorGUILayout.EndScrollView();
        }

        private void DrawImportSettingsGUI()
        {
            GUILayout.Label("Import Settings", EditorStyles.boldLabel);

            textureType = (TextureImporterType)EditorGUILayout.EnumPopup("Texture Type", textureType);
            textureShape = (TextureImporterShape)EditorGUILayout.EnumPopup("Texture Shape", textureShape);
            sRGBTexture = EditorGUILayout.Toggle("sRGB (Color Texture)", sRGBTexture);
            alphaSource = (TextureImporterAlphaSource)EditorGUILayout.EnumPopup("Alpha Source", alphaSource);
            alphaIsTransparency = EditorGUILayout.Toggle("Alpha Is Transparency", alphaIsTransparency);
            readWriteEnabled = EditorGUILayout.Toggle("Read/Write Enabled", readWriteEnabled);
            generateMipMaps = EditorGUILayout.Toggle("Generate Mip Maps", generateMipMaps);

            GUILayout.Space(5);
            filterMode = (FilterMode)EditorGUILayout.EnumPopup("Filter Mode", filterMode);
            anisoLevel = EditorGUILayout.IntSlider("Aniso Level", anisoLevel, 0, 16);
            wrapMode = (TextureWrapMode)EditorGUILayout.EnumPopup("Wrap Mode", wrapMode);
        }

        private void DrawResizeGUI()
        {
            GUILayout.Label("Resize Settings", EditorStyles.boldLabel);

            maxTextureSize = EditorGUILayout.IntPopup("Max Size", maxTextureSize,
                new string[] { "32", "64", "128", "256", "512", "1024", "2048", "4096", "8192" },
                new int[] { 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192 });

            EditorGUILayout.HelpBox(
                "Sets the maximum import size for textures.\n" +
                "Textures larger than this will be downscaled on import.",
                MessageType.Info
            );
        }

        private void DrawCompressionGUI()
        {
            GUILayout.Label("Compression Settings", EditorStyles.boldLabel);

            compressionQuality = (TextureImporterCompression)EditorGUILayout.EnumPopup("Compression", compressionQuality);

            EditorGUILayout.HelpBox(
                "Compression Quality:\n" +
                "• None: Uncompressed (highest quality, largest size)\n" +
                "• Low Quality: Fast, low quality\n" +
                "• Normal Quality: Good balance\n" +
                "• High Quality: Slow, high quality\n" +
                "• Compressed: Platform-specific compression",
                MessageType.Info
            );
        }

        private void DrawFormatGUI()
        {
            GUILayout.Label("Format Settings", EditorStyles.boldLabel);

            textureFormat = (TextureImporterFormat)EditorGUILayout.EnumPopup("Texture Format", textureFormat);

            EditorGUILayout.HelpBox(
                "⚠ Advanced setting! Automatic is recommended.\n" +
                "Only change if you know what you're doing.",
                MessageType.Warning
            );
        }

        private void ScanFolderForTextures()
        {
            texturesToProcess.Clear();

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { scanFolder });

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (texture != null)
                {
                    texturesToProcess.Add(texture);
                }
            }

            Debug.Log($"Found {texturesToProcess.Count} textures in {scanFolder}");
        }

        private void ProcessTextures()
        {
            Texture2D[] textures;

            if (processMode == ProcessMode.SelectedTextures)
            {
                textures = Selection.GetFiltered<Texture2D>(SelectionMode.Assets);
            }
            else
            {
                textures = texturesToProcess.ToArray();
            }

            if (textures.Length == 0)
            {
                Debug.LogWarning("No textures to process!");
                return;
            }

            EditorUtility.DisplayProgressBar("Processing Textures", "Starting...", 0f);

            try
            {
                processedCount = 0;

                for (int i = 0; i < textures.Length; i++)
                {
                    Texture2D texture = textures[i];
                    string assetPath = AssetDatabase.GetAssetPath(texture);

                    EditorUtility.DisplayProgressBar(
                        "Processing Textures",
                        $"Processing: {texture.name} ({i + 1}/{textures.Length})",
                        (float)i / textures.Length
                    );

                    TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null) continue;

                    bool modified = false;

                    switch (operation)
                    {
                        case Operation.ChangeImportSettings:
                            modified = ApplyImportSettings(importer);
                            break;

                        case Operation.Resize:
                            modified = ApplyResize(importer);
                            break;

                        case Operation.ChangeCompression:
                            modified = ApplyCompression(importer);
                            break;

                        case Operation.ChangeFormat:
                            modified = ApplyFormat(importer);
                            break;
                    }

                    if (modified)
                    {
                        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                        processedCount++;
                    }
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log($"✅ Successfully processed {processedCount} texture(s)!");
                EditorUtility.DisplayDialog(
                    "Success",
                    $"Processed {processedCount} texture(s)!\n\nOperation: {operation}",
                    "OK"
                );
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private bool ApplyImportSettings(TextureImporter importer)
        {
            importer.textureType = textureType;
            importer.textureShape = textureShape;
            importer.sRGBTexture = sRGBTexture;
            importer.alphaSource = alphaSource;
            importer.alphaIsTransparency = alphaIsTransparency;
            importer.isReadable = readWriteEnabled;
            importer.mipmapEnabled = generateMipMaps;
            importer.filterMode = filterMode;
            importer.anisoLevel = anisoLevel;
            importer.wrapMode = wrapMode;
            return true;
        }

        private bool ApplyResize(TextureImporter importer)
        {
            importer.maxTextureSize = maxTextureSize;
            return true;
        }

        private bool ApplyCompression(TextureImporter importer)
        {
            importer.textureCompression = compressionQuality;
            return true;
        }

        private bool ApplyFormat(TextureImporter importer)
        {
            TextureImporterPlatformSettings settings = importer.GetDefaultPlatformTextureSettings();
            settings.format = textureFormat;
            importer.SetPlatformTextureSettings(settings);
            return true;
        }
    }
}

using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace ZombieSurvival
{
    /// <summary>
    /// Editor tool to snap objects to terrain or mesh surfaces
    /// </summary>
    public class SnapToSurfaceTool : EditorWindow
    {
        private static SnapToSurfaceTool instance;
        private bool alignToNormal = true;
        private float raycastDistance = 1000f;
        private Vector3 verticalOffset = Vector3.zero;
        private LayerMask snapMask = -1;
        private bool randomizeRotation = false;
        private float minRotation = 0f;
        private float maxRotation = 360f;
        private bool snapToTerrain = true;
        private bool showSceneViewHelp = true;

        [MenuItem("Tools/Snap to Surface")]
        public static void ShowWindow()
        {
            instance = GetWindow<SnapToSurfaceTool>("Snap to Surface");
        }

        // Keyboard shortcut: G key (Ground)
        [MenuItem("Tools/Snap Selection to Surface _g")]
        public static void SnapSelectionQuick()
        {
            if (instance == null)
            {
                instance = GetWindow<SnapToSurfaceTool>("Snap to Surface");
            }
            instance.SnapSelection();
        }

        private void OnEnable()
        {
            instance = this;
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            if (instance == this)
            {
                instance = null;
            }
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (Selection.gameObjects.Length == 0)
                return;

            // Draw snap preview for each selected object
            foreach (GameObject obj in Selection.gameObjects)
            {
                DrawSnapPreview(obj);
            }

            if (!showSceneViewHelp)
                return;

            // Draw overlay in scene view
            Handles.BeginGUI();

            GUILayout.BeginArea(new Rect(10, 10, 300, 120));

            GUI.backgroundColor = new Color(0, 0, 0, 0.7f);
            GUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = Color.white;

            GUILayout.Label("Snap to Surface Active", EditorStyles.boldLabel);
            GUILayout.Space(5);
            GUILayout.Label($"Selected: {Selection.gameObjects.Length} object(s)");
            GUILayout.Label($"Align to Normal: {(alignToNormal ? "ON" : "OFF")}");
            GUILayout.Space(5);

            GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
            if (GUILayout.Button("Press 'G' to Snap", GUILayout.Height(25)))
            {
                SnapSelection();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.EndVertical();
            GUILayout.EndArea();

            Handles.EndGUI();

            // Handle keyboard shortcut in scene view
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.G && !e.control && !e.shift && !e.alt)
            {
                SnapSelection();
                e.Use();
            }

            // Force scene view to repaint for live preview
            sceneView.Repaint();
        }

        private void DrawSnapPreview(GameObject obj)
        {
            Transform transform = obj.transform;
            Vector3 position = transform.position;

            // Temporarily disable colliders on selected objects to prevent self-hit
            List<Collider> disabledColliders = new List<Collider>();
            foreach (GameObject selectedObj in Selection.gameObjects)
            {
                Collider[] colliders = selectedObj.GetComponentsInChildren<Collider>();
                foreach (Collider col in colliders)
                {
                    if (col.enabled)
                    {
                        col.enabled = false;
                        disabledColliders.Add(col);
                    }
                }
            }

            // Try raycast first for meshes
            RaycastHit hit;
            Vector3 rayStart = position + Vector3.up * (raycastDistance * 0.5f);
            bool foundSurface = false;
            Vector3 surfacePoint = Vector3.zero;
            Vector3 surfaceNormal = Vector3.up;
            bool hitTerrain = false;

            if (Physics.Raycast(rayStart, Vector3.down, out hit, raycastDistance, snapMask))
            {
                surfacePoint = hit.point;
                surfaceNormal = hit.normal;
                foundSurface = true;
            }
            // Try terrain if enabled and no mesh hit
            else if (snapToTerrain)
            {
                Terrain terrain = Terrain.activeTerrain;
                if (terrain != null)
                {
                    TerrainData terrainData = terrain.terrainData;
                    Vector3 terrainPos = terrain.transform.position;

                    // Check if object is within terrain bounds
                    if (position.x >= terrainPos.x && position.x <= terrainPos.x + terrainData.size.x &&
                        position.z >= terrainPos.z && position.z <= terrainPos.z + terrainData.size.z)
                    {
                        float terrainHeight = terrain.SampleHeight(position);
                        surfacePoint = new Vector3(position.x, terrainHeight, position.z);

                        // Get terrain normal
                        float x = (position.x - terrainPos.x) / terrainData.size.x;
                        float z = (position.z - terrainPos.z) / terrainData.size.z;
                        surfaceNormal = terrainData.GetInterpolatedNormal(x, z);

                        foundSurface = true;
                        hitTerrain = true;
                    }
                }
            }

            if (!foundSurface)
            {
                // Draw red line downward to indicate no surface found
                Handles.color = new Color(1f, 0f, 0f, 0.5f);
                Handles.DrawLine(position, position + Vector3.down * 50f);
                Handles.Label(position + Vector3.down * 25f, "No Surface", EditorStyles.whiteBoldLabel);

                // Re-enable colliders before returning
                foreach (Collider col in disabledColliders)
                {
                    col.enabled = true;
                }
                return;
            }

            // Calculate final snap position with offset
            Vector3 finalSnapPosition = surfacePoint + verticalOffset;

            // Choose color: Green for mesh collider, Yellow for terrain
            Color lineColor = hitTerrain ? new Color(1f, 0.8f, 0f, 0.6f) : new Color(0f, 1f, 0f, 0.6f);

            // Draw ray from object to surface
            Handles.color = lineColor;
            Handles.DrawLine(position, finalSnapPosition);

            // Draw surface point indicator (disc) - semi-transparent
            Handles.color = new Color(lineColor.r * 0.5f, lineColor.g * 0.5f, lineColor.b * 0.5f, 0.15f);
            Handles.DrawSolidDisc(finalSnapPosition, surfaceNormal, 0.3f);

            // Draw normal line if align is enabled
            if (alignToNormal)
            {
                Handles.color = new Color(0f, 0.5f, 1f, 0.8f);
                Handles.DrawLine(finalSnapPosition, finalSnapPosition + surfaceNormal * 2f);

                // Draw arrow head for normal
                float arrowSize = 0.3f;
                Vector3 arrowTip = finalSnapPosition + surfaceNormal * 2f;
                Vector3 right = Vector3.Cross(surfaceNormal, Vector3.up);
                if (right.magnitude < 0.1f) right = Vector3.Cross(surfaceNormal, Vector3.forward);
                right.Normalize();
                Vector3 forward = Vector3.Cross(right, surfaceNormal);

                Handles.DrawLine(arrowTip, arrowTip - surfaceNormal * arrowSize + right * arrowSize * 0.5f);
                Handles.DrawLine(arrowTip, arrowTip - surfaceNormal * arrowSize - right * arrowSize * 0.5f);
            }

            // Draw cross at snap point
            Handles.color = Color.white;
            float crossSize = 0.5f;
            Vector3 right2 = Vector3.Cross(surfaceNormal, Vector3.up);
            if (right2.magnitude < 0.1f) right2 = Vector3.Cross(surfaceNormal, Vector3.forward);
            right2.Normalize();
            Vector3 forward2 = Vector3.Cross(right2, surfaceNormal);

            Handles.DrawLine(finalSnapPosition - right2 * crossSize, finalSnapPosition + right2 * crossSize);
            Handles.DrawLine(finalSnapPosition - forward2 * crossSize, finalSnapPosition + forward2 * crossSize);

            // Draw label with info
            string labelText = hitTerrain ? "TERRAIN" : "MESH";
            if (alignToNormal) labelText += " (Align ON)";
            Handles.Label(finalSnapPosition + Vector3.up * 0.5f, labelText, EditorStyles.whiteBoldLabel);

            // Re-enable colliders
            foreach (Collider col in disabledColliders)
            {
                col.enabled = true;
            }
        }

        private void OnGUI()
        {
            GUILayout.Label("Snap to Surface Tool", EditorStyles.boldLabel);
            GUILayout.Space(10);

            int selectedCount = Selection.gameObjects.Length;
            if (selectedCount > 0)
            {
                EditorGUILayout.HelpBox($"Selected: {selectedCount} object(s)", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("Select objects in the hierarchy to snap them to surfaces.", MessageType.Warning);
            }

            GUILayout.Space(10);
            GUILayout.Label("Snap Settings", EditorStyles.boldLabel);

            snapToTerrain = EditorGUILayout.Toggle("Snap to Terrain", snapToTerrain);
            alignToNormal = EditorGUILayout.Toggle("Align to Surface Normal", alignToNormal);
            raycastDistance = EditorGUILayout.Slider("Raycast Distance", raycastDistance, 10f, 10000f);
            verticalOffset = EditorGUILayout.Vector3Field("Vertical Offset", verticalOffset);

            GUILayout.Space(5);
            snapMask = LayerMaskField("Snap Layer Mask", snapMask);

            GUILayout.Space(10);
            GUILayout.Label("Rotation", EditorStyles.boldLabel);
            randomizeRotation = EditorGUILayout.Toggle("Randomize Y Rotation", randomizeRotation);
            if (randomizeRotation)
            {
                EditorGUILayout.MinMaxSlider("Rotation Range", ref minRotation, ref maxRotation, 0f, 360f);
                EditorGUILayout.LabelField($"Range: {minRotation:F0}° - {maxRotation:F0}°", EditorStyles.miniLabel);
            }

            GUILayout.Space(10);
            GUILayout.Label("Scene View", EditorStyles.boldLabel);
            showSceneViewHelp = EditorGUILayout.Toggle("Show Scene View Overlay", showSceneViewHelp);

            GUILayout.Space(10);

            EditorGUILayout.HelpBox(
                "WORKFLOW:\n" +
                "1. Open this tool window\n" +
                "2. Select object(s) in hierarchy\n" +
                "3. Move them over a surface in scene view (WASD)\n" +
                "4. Press 'G' key to snap down (G = Ground)\n\n" +
                "• Snaps to surface below object\n" +
                "• Rotates to match surface angle\n" +
                "• Works with terrain and meshes\n" +
                "• Undo-friendly (Ctrl+Z)",
                MessageType.Info
            );

            GUILayout.Space(10);

            GUI.enabled = selectedCount > 0;

            if (GUILayout.Button("Snap Selection to Surface", GUILayout.Height(40)))
            {
                SnapSelection();
            }

            GUI.enabled = true;

            GUILayout.Space(10);
            GUILayout.Label("Quick Actions", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Snap + Align"))
            {
                alignToNormal = true;
                randomizeRotation = false;
                SnapSelection();
            }
            if (GUILayout.Button("Snap + Random Rot"))
            {
                alignToNormal = false;
                randomizeRotation = true;
                SnapSelection();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Snap Only (No Align)"))
            {
                alignToNormal = false;
                randomizeRotation = false;
                SnapSelection();
            }
            if (GUILayout.Button("Reset Offsets"))
            {
                verticalOffset = Vector3.zero;
            }
            EditorGUILayout.EndHorizontal();
        }

        private void SnapSelection()
        {
            GameObject[] selectedObjects = Selection.gameObjects;

            if (selectedObjects.Length == 0)
            {
                Debug.LogWarning("No objects selected to snap!");
                return;
            }

            Undo.RecordObjects(selectedObjects.Select(go => go.transform).ToArray(), "Snap to Surface");

            int snappedCount = 0;
            int failedCount = 0;

            foreach (GameObject obj in selectedObjects)
            {
                if (SnapObject(obj))
                {
                    snappedCount++;
                }
                else
                {
                    failedCount++;
                }
            }

            Debug.Log($"✅ Snapped {snappedCount} object(s) to surface. Failed: {failedCount}");

            if (failedCount > 0)
            {
                EditorUtility.DisplayDialog(
                    "Snap Complete",
                    $"Snapped: {snappedCount}\nFailed: {failedCount}\n\nFailed objects had no surface below them.",
                    "OK"
                );
            }
        }

        private bool SnapObject(GameObject obj)
        {
            Transform transform = obj.transform;
            Vector3 position = transform.position;

            // Temporarily disable colliders on selected objects to prevent self-hit
            List<Collider> disabledColliders = new List<Collider>();
            foreach (GameObject selectedObj in Selection.gameObjects)
            {
                Collider[] colliders = selectedObj.GetComponentsInChildren<Collider>();
                foreach (Collider col in colliders)
                {
                    if (col.enabled)
                    {
                        col.enabled = false;
                        disabledColliders.Add(col);
                    }
                }
            }

            // Try raycast first for meshes
            RaycastHit hit;
            Vector3 rayStart = position + Vector3.up * (raycastDistance * 0.5f);
            bool foundSurface = false;
            Vector3 surfacePoint = Vector3.zero;
            Vector3 surfaceNormal = Vector3.up;
            string surfaceType = "";

            if (Physics.Raycast(rayStart, Vector3.down, out hit, raycastDistance, snapMask))
            {
                surfacePoint = hit.point;
                surfaceNormal = hit.normal;
                foundSurface = true;
                surfaceType = $"mesh '{hit.collider.gameObject.name}'";
            }
            // Try terrain if enabled and no mesh hit
            else if (snapToTerrain)
            {
                Terrain terrain = Terrain.activeTerrain;
                if (terrain != null)
                {
                    TerrainData terrainData = terrain.terrainData;
                    Vector3 terrainPos = terrain.transform.position;

                    // Check if object is within terrain bounds
                    if (position.x >= terrainPos.x && position.x <= terrainPos.x + terrainData.size.x &&
                        position.z >= terrainPos.z && position.z <= terrainPos.z + terrainData.size.z)
                    {
                        float terrainHeight = terrain.SampleHeight(position);
                        surfacePoint = new Vector3(position.x, terrainHeight, position.z);

                        // Get terrain normal
                        float x = (position.x - terrainPos.x) / terrainData.size.x;
                        float z = (position.z - terrainPos.z) / terrainData.size.z;
                        surfaceNormal = terrainData.GetInterpolatedNormal(x, z);

                        foundSurface = true;
                        surfaceType = "terrain";
                        Debug.Log($"⚠ {obj.name} snapped to TERRAIN (no mesh collider found below). Add collider to target surface.");
                    }
                }
            }

            if (!foundSurface)
            {
                Debug.LogWarning($"Could not find surface below {obj.name}. Make sure target has a collider or enable 'Snap to Terrain'.");

                // Re-enable colliders before returning
                foreach (Collider col in disabledColliders)
                {
                    col.enabled = true;
                }
                return false;
            }

            // Log what we snapped to
            if (surfaceType.StartsWith("mesh"))
            {
                Debug.Log($"✅ Snapped {obj.name} to {surfaceType}");
            }

            // Apply position
            transform.position = surfacePoint + verticalOffset;

            // Apply rotation
            if (alignToNormal)
            {
                Quaternion targetRotation = Quaternion.FromToRotation(Vector3.up, surfaceNormal);

                // Preserve Y rotation if not randomizing
                if (!randomizeRotation)
                {
                    Vector3 forward = transform.forward;
                    forward.y = 0;
                    if (forward != Vector3.zero)
                    {
                        targetRotation = Quaternion.LookRotation(forward, surfaceNormal);
                    }
                }

                transform.rotation = targetRotation;
            }

            // Apply random Y rotation if enabled
            if (randomizeRotation)
            {
                float randomAngle = Random.Range(minRotation, maxRotation);
                transform.Rotate(Vector3.up, randomAngle, Space.World);
            }

            // Re-enable colliders
            foreach (Collider col in disabledColliders)
            {
                col.enabled = true;
            }

            return true;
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

    // Extension class for LINQ
    public static class LinqExtensions
    {
        public static T[] Select<T, U>(this U[] array, System.Func<U, T> selector)
        {
            T[] result = new T[array.Length];
            for (int i = 0; i < array.Length; i++)
            {
                result[i] = selector(array[i]);
            }
            return result;
        }

        public static T[] ToArray<T>(this T[] array)
        {
            return array;
        }
    }
}

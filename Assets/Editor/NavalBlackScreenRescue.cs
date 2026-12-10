#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Recovers the existing NAVAL STRIKE scene after an incorrect SUIMONO prefab
/// was applied in place of the water surface. Does not delete or rebuild the scene.
/// Does not reference any third-party SUIMONO classes.
/// </summary>
public static class NavalBlackScreenRescue
{
    private const string ToolName = "NAVAL STRIKE/09 - CUU MAN HINH DEN (KHOI PHUC BIEN CU)";

    [MenuItem(ToolName, false, 509)]
    private static void RestoreVisibility()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("NAVAL STRIKE", "Thoat Play Mode truoc khi chay ban va.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            EditorUtility.DisplayDialog("NAVAL STRIKE", "Mo Scene NAVAL_STRIKE_Atlantic truoc khi sua.", "OK");
            return;
        }

        // Build a stable list before changing any hierarchy activation state.
        List<GameObject> sceneObjects = CollectSceneObjects(scene);
        int disabledSuimonoObjects = 0;
        int disabledSuimonoBehaviours = 0;
        int restoredOceanRenderers = 0;
        int restoredCameras = 0;

        // SUIMONO instantiated modules may attach post-effects to the camera,
        // which can survive a simple GameObject disable. Turn off only scripts
        // originating in the SUIMONO package, never NAVAL STRIKE scripts.
        foreach (GameObject go in sceneObjects)
        {
            if (go == null) continue;
            MonoBehaviour[] behaviours = go.GetComponents<MonoBehaviour>();
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null || !behaviour.enabled) continue;
                if (!IsSuimonoBehaviour(behaviour)) continue;
                Undo.RecordObject(behaviour, "NAVAL - Disable SUIMONO effect");
                behaviour.enabled = false;
                EditorUtility.SetDirty(behaviour);
                disabledSuimonoBehaviours++;
            }
        }

        // Disable imported SUIMONO roots; leave U Boat and War FX intact.
        foreach (GameObject go in sceneObjects)
        {
            if (go == null || !go.activeSelf) continue;
            if (!IsSuimonoRoot(go)) continue;
            Undo.RecordObject(go, "NAVAL - Disable imported SUIMONO object");
            go.SetActive(false);
            EditorUtility.SetDirty(go);
            disabledSuimonoObjects++;
        }

        // The original 3-asset tool disabled every MeshRenderer below the ocean
        // slot. Restore those renderers, excluding imported SUIMONO objects.
        foreach (GameObject go in sceneObjects)
        {
            if (go == null || !IsOceanSlot(go)) continue;
            EnableHierarchy(go.transform);
            foreach (MeshRenderer renderer in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null || UnderSuimono(renderer.transform)) continue;
                if (renderer.enabled) continue;
                Undo.RecordObject(renderer, "NAVAL - Restore original ocean renderer");
                renderer.enabled = true;
                EditorUtility.SetDirty(renderer);
                restoredOceanRenderers++;
            }
        }

        Camera mainCam = LocateNavalCamera(sceneObjects);
        if (mainCam != null && !UnderSuimono(mainCam.transform))
        {
            EnableHierarchy(mainCam.transform);
            Undo.RecordObject(mainCam, "NAVAL - Restore main camera");
            mainCam.enabled = true;
            mainCam.targetTexture = null;
            mainCam.targetDisplay = 0;
            if (mainCam.cullingMask == 0) mainCam.cullingMask = ~0;
            mainCam.nearClipPlane = Mathf.Max(.03f, Mathf.Min(.3f, mainCam.nearClipPlane));
            mainCam.farClipPlane = Mathf.Max(70000f, mainCam.farClipPlane);
            if (mainCam.clearFlags == CameraClearFlags.Nothing ||
                mainCam.clearFlags == CameraClearFlags.Depth)
            {
                mainCam.clearFlags = RenderSettings.skybox != null
                    ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(.31f, .47f, .60f);
            }
            EditorUtility.SetDirty(mainCam);
            restoredCameras = 1;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        SceneView.RepaintAll();
        EditorApplication.RepaintHierarchyWindow();

        string report = "DA THUC HIEN KHOI PHUC SCENE:\n" +
                        "- SUIMONO objects tat: " + disabledSuimonoObjects + "\n" +
                        "- SUIMONO behaviours tat: " + disabledSuimonoBehaviours + "\n" +
                        "- Renderer bien cu duoc bat lai: " + restoredOceanRenderers + "\n" +
                        "- Camera game duoc kiem tra: " + restoredCameras + "\n\n" +
                        "Da luu Scene. Nhan Play de kiem tra.\n" +
                        "U Boat va War FX khong bi xoa hoac thay the.";
        Debug.Log("NAVAL RESCUE: " + report.Replace("\n", " | "));
        EditorUtility.DisplayDialog("NAVAL STRIKE - BLACK SCREEN RESCUE", report, "OK");
    }

    [MenuItem(ToolName, true)]
    private static bool ValidateMenu() { return !EditorApplication.isPlayingOrWillChangePlaymode; }

    private static List<GameObject> CollectSceneObjects(Scene scene)
    {
        var all = new List<GameObject>(256);
        foreach (GameObject root in scene.GetRootGameObjects()) AddRecursively(root.transform, all);
        return all;
    }

    private static void AddRecursively(Transform tr, List<GameObject> target)
    {
        target.Add(tr.gameObject);
        for (int i = 0; i < tr.childCount; i++) AddRecursively(tr.GetChild(i), target);
    }

    private static bool IsOceanSlot(GameObject go)
    {
        if (go.name.IndexOf("REPLACEABLE OCEAN", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        foreach (Component c in go.GetComponents<Component>())
        {
            if (c != null && c.GetType().Name == "OceanWorld") return true;
        }
        return false;
    }

    private static bool IsSuimonoRoot(GameObject go)
    {
        string n = go.name;
        if (n.IndexOf("NAVAL IMPORT / SUIMONO", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (n.Equals("SUIMONO_Module", StringComparison.OrdinalIgnoreCase)) return true;
        if (n.Equals("Suimono_Surface", StringComparison.OrdinalIgnoreCase)) return true;
        if (n.StartsWith("SUIMONO_", StringComparison.OrdinalIgnoreCase) &&
            (n.IndexOf("Module", StringComparison.OrdinalIgnoreCase) >= 0 ||
             n.IndexOf("Surface", StringComparison.OrdinalIgnoreCase) >= 0)) return true;
        return false;
    }

    private static bool UnderSuimono(Transform tr)
    {
        for (Transform p = tr; p != null; p = p.parent)
            if (IsSuimonoRoot(p.gameObject)) return true;
        return false;
    }

    private static bool IsSuimonoBehaviour(MonoBehaviour behaviour)
    {
        Type type = behaviour.GetType();
        if (type.Name.IndexOf("suimono", StringComparison.OrdinalIgnoreCase) >= 0 ||
            (type.Namespace != null && type.Namespace.IndexOf("suimono", StringComparison.OrdinalIgnoreCase) >= 0))
            return true;
        MonoScript script = MonoScript.FromMonoBehaviour(behaviour);
        if (script == null) return false;
        string path = AssetDatabase.GetAssetPath(script);
        return path.IndexOf("SUIMONO - WATER SYSTEM 2", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static Camera LocateNavalCamera(List<GameObject> all)
    {
        Camera preferred = null;
        foreach (GameObject go in all)
        {
            if (go == null || UnderSuimono(go.transform)) continue;
            foreach (MonoBehaviour behaviour in go.GetComponents<MonoBehaviour>())
            {
                if (behaviour == null || behaviour.GetType().Name != "NavalDirector") continue;
                FieldInfo field = behaviour.GetType().GetField("gameCamera", BindingFlags.Public | BindingFlags.Instance);
                if (field == null) continue;
                Camera linked = field.GetValue(behaviour) as Camera;
                if (linked != null && !UnderSuimono(linked.transform)) return linked;
                if (preferred == null)
                {
                    foreach (GameObject camGo in all)
                    {
                        Camera candidate = camGo.GetComponent<Camera>();
                        if (candidate == null || UnderSuimono(candidate.transform)) continue;
                        if (camGo.CompareTag("MainCamera") || camGo.name.IndexOf("CHASE", StringComparison.OrdinalIgnoreCase) >= 0)
                        { preferred = candidate; break; }
                    }
                }
                if (preferred != null)
                {
                    Undo.RecordObject(behaviour, "NAVAL - Relink main camera");
                    field.SetValue(behaviour, preferred);
                    EditorUtility.SetDirty(behaviour);
                    return preferred;
                }
            }
        }
        foreach (GameObject go in all)
        {
            if (go == null || UnderSuimono(go.transform)) continue;
            Camera c = go.GetComponent<Camera>();
            if (c != null && (go.CompareTag("MainCamera") || go.name.IndexOf("CHASE", StringComparison.OrdinalIgnoreCase) >= 0)) return c;
        }
        foreach (GameObject go in all)
        {
            if (go == null || UnderSuimono(go.transform)) continue;
            Camera c = go.GetComponent<Camera>();
            if (c != null) return c;
        }
        return null;
    }

    private static void EnableHierarchy(Transform tr)
    {
        if (tr.parent != null) EnableHierarchy(tr.parent);
        if (tr.gameObject.activeSelf) return;
        if (UnderSuimono(tr)) return;
        Undo.RecordObject(tr.gameObject, "NAVAL - Restore active objects");
        tr.gameObject.SetActive(true);
        EditorUtility.SetDirty(tr.gameObject);
    }
}
#endif

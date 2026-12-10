#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NavalStrike;

// Self-contained editor window: no direct dependencies on the third-party assets.
// Works on the existing V6 scene; never calls the destructive Rebuild Scene menu.
public class NavalImport3AssetsWindow : EditorWindow
{
    private GameObject uboat;
    private GameObject water;
    private GameObject suimonoModule;
    private GameObject explosion;
    private GameObject missileLaunch;
    private bool autoFitSubmarine = true;
    private float submarineLengthMeters = 65f;
    private float submarineYaw;
    private float submarineHeightOffset;
    private float waterHeightOffset;
    private float waterSizeMultiplier = 1f;
    private float explosionMultiplier = 3f;

    [MenuItem("NAVAL STRIKE/08 - TICH HOP 3 ASSET (U Boat + SUIMONO + War FX)")]
    public static void OpenWindow()
    {
        NavalImport3AssetsWindow window = GetWindow<NavalImport3AssetsWindow>("Naval / 3 Assets");
        window.minSize = new Vector2(540, 490);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("NAVAL STRIKE - TICH HOP 3 ASSET", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Chon prefab tu Project (KHONG phai file demo Scene).\nGiu nguyen code, AI, hitbox, camera, ten lua cua V6.", MessageType.Info);
        GUILayout.Space(8);
        if (GUILayout.Button("1. TU TIM 3 ASSET DA IMPORT", GUILayout.Height(34))) AutoFind();
        GUILayout.Space(8);
        uboat = (GameObject)EditorGUILayout.ObjectField("U Boat / tau ngam HOSTILE 06", uboat, typeof(GameObject), false);
        water = (GameObject)EditorGUILayout.ObjectField("SUIMONO / Water Surface prefab", water, typeof(GameObject), false);
        suimonoModule = (GameObject)EditorGUILayout.ObjectField("SUIMONO / Module (tu dong tim)", suimonoModule, typeof(GameObject), false);
        explosion = (GameObject)EditorGUILayout.ObjectField("War FX / Explosion prefab", explosion, typeof(GameObject), false);
        missileLaunch = (GameObject)EditorGUILayout.ObjectField("War FX / Missile Launch (tuy chon)", missileLaunch, typeof(GameObject), false);
        GUILayout.Space(10);
        autoFitSubmarine = EditorGUILayout.Toggle("Tu can kich thuoc tau ngam", autoFitSubmarine);
        if (autoFitSubmarine) submarineLengthMeters = EditorGUILayout.FloatField("Chieu dai tau (m)", submarineLengthMeters);
        submarineYaw = EditorGUILayout.FloatField("Xoay dau tau (do)", submarineYaw);
        submarineHeightOffset = EditorGUILayout.FloatField("Nang/ha tau ngam (m)", submarineHeightOffset);
        waterHeightOffset = EditorGUILayout.FloatField("Nang/ha mat nuoc (m)", waterHeightOffset);
        waterSizeMultiplier = EditorGUILayout.FloatField("He so Scale mat nuoc", waterSizeMultiplier);
        explosionMultiplier = EditorGUILayout.FloatField("Scale War FX (no tau)", explosionMultiplier);
        GUILayout.Space(10);
        EditorGUILayout.HelpBox("SUIMONO 2.1 la asset cu. Neu nuoc mau hong, mat nuoc vo hinh hoac bao loi shader, can kiem tra shader va Module cua SUIMONO. Ban va khong tu chuyen shader.", MessageType.Warning);
        GUI.enabled = !EditorApplication.isPlayingOrWillChangePlaymode;
        if (GUILayout.Button("2. AP DUNG CA 3 VAO SCENE HIEN TAI", GUILayout.Height(44))) ApplyToCurrentScene();
        GUI.enabled = true;
        GUILayout.Space(5);
        EditorGUILayout.LabelField("Xong -> Save Scene (Ctrl+S) -> Play.");
    }

    private static List<string> ImportedAssetPaths()
    {
        HashSet<string> all = new HashSet<string>();
        string[] filters = { "t:Prefab", "t:Model" };
        foreach (string filter in filters)
        {
            foreach (string guid in AssetDatabase.FindAssets(filter, new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".obj", StringComparison.OrdinalIgnoreCase)) all.Add(path);
            }
        }
        return new List<string>(all);
    }

    private static int Score(string path, string category)
    {
        string p = path.ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "");
        string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Replace(" ", "").Replace("_", "");
        int score = -100;
        if (category == "uboat")
        {
            if (p.Contains("uboat")) score = 80;
            else if (p.Contains("submarine")) score = 30;
        }
        else if (category == "water")
        {
            if (p.Contains("suimono"))
            {
                score = 30;
                if (file.Contains("surface") || file.Contains("water") || file.Contains("ocean")) score += 100;
                if (file.Contains("module") || file.Contains("camera") || file.Contains("effect") || file.Contains("underwater")) score -= 100;
            }
        }
        else if (category == "module")
        {
            if (p.Contains("suimono"))
            {
                score = 15;
                if (file.Contains("module")) score += 130;
                if (file.Contains("surface") || file.Contains("object") || file.Contains("water")) score -= 100;
            }
        }
        else if (category == "explosion")
        {
            if (p.Contains("warfx") || p.Contains("wfx") || p.Contains("war fx"))
            {
                score = 40;
                if (file.Contains("explosion") || file.Contains("explosive")) score += 90;
                if (file.Contains("big") || file.Contains("large")) score += 8;
                if (file.Contains("smoke") || file.Contains("muzzle") || file.Contains("demo")) score -= 80;
            }
        }
        else if (category == "launch")
        {
            if (p.Contains("warfx") || p.Contains("wfx"))
            {
                score = 20;
                if (file.Contains("muzzle") || file.Contains("launch")) score += 70;
                if (file.Contains("explosion") || file.Contains("demo")) score -= 100;
            }
        }
        if (p.Contains("demo") || p.Contains("example") || p.Contains("sample")) score -= 10;
        if (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) score += 20;
        return score;
    }

    private static GameObject BestCandidate(List<string> assets, string category)
    {
        int bestScore = 0;
        string bestPath = null;
        foreach (string path in assets)
        {
            int score = Score(path, category);
            if (score > bestScore) { bestScore = score; bestPath = path; }
        }
        return bestPath == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(bestPath);
    }

    private void AutoFind()
    {
        var assets = ImportedAssetPaths();
        if (uboat == null) uboat = BestCandidate(assets, "uboat");
        if (water == null) water = BestCandidate(assets, "water");
        if (suimonoModule == null) suimonoModule = BestCandidate(assets, "module");
        if (explosion == null) explosion = BestCandidate(assets, "explosion");
        if (missileLaunch == null) missileLaunch = BestCandidate(assets, "launch");
        Debug.Log("NAVAL 3 ASSETS auto scan: UBoat=" + (uboat != null ? AssetDatabase.GetAssetPath(uboat) : "CHUA TIM THAY")
            + ", SUIMONO=" + (water != null ? AssetDatabase.GetAssetPath(water) : "CHUA TIM THAY")
            + ", WAR FX=" + (explosion != null ? AssetDatabase.GetAssetPath(explosion) : "CHUA TIM THAY"));
        Repaint();
    }

    private static GameObject InstantiateAsset(GameObject asset, Transform parent)
    {
        if (asset == null) return null;
        GameObject instance = PrefabUtility.InstantiatePrefab(asset, parent) as GameObject;
        if (instance == null) instance = UnityEngine.Object.Instantiate(asset, parent);
        Undo.RegisterCreatedObjectUndo(instance, "NAVAL imported asset");
        return instance;
    }

    private static void RemovePreviousImport(Transform parent, string expectedName)
    {
        Transform old = parent.Find(expectedName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    private void ApplyToCurrentScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            EditorUtility.DisplayDialog("Chua co Scene", "Mo NAVAL_STRIKE_Atlantic.unity truoc.", "OK");
            return;
        }
        if (uboat == null || water == null || explosion == null)
        {
            EditorUtility.DisplayDialog("Chua du 3 asset", "Nhan TU TIM, sau do keo 3 prefab vao cac o con trong.", "OK");
            return;
        }
        if (!EditorUtility.IsPersistent(uboat) || !EditorUtility.IsPersistent(water) || !EditorUtility.IsPersistent(explosion))
        {
            EditorUtility.DisplayDialog("Chon prefab trong Project", "Hay keo prefab/model tu tab Project, khong keo object trong Hierarchy.", "OK");
            return;
        }
        var shipRoots = UnityEngine.Object.FindObjectsByType<NavalShip>(FindObjectsInactive.Include);
        NavalShip submarine = null;
        foreach (var ship in shipRoots)
        {
            if (ship != null && ship.gameObject.scene == scene && !ship.playerShip &&
                (ship.name.ToLowerInvariant().Contains("u-boat") || ship.vesselName.ToLowerInvariant().Contains("u-boat")))
            { submarine = ship; break; }
        }
        OceanWorld oceanRoot = null;
        foreach (var ocean in UnityEngine.Object.FindObjectsByType<OceanWorld>(FindObjectsInactive.Include))
        {
            if (ocean != null && ocean.gameObject.scene == scene) { oceanRoot = ocean; break; }
        }
        if (submarine == null || submarine.visualPivot == null || oceanRoot == null)
        {
            EditorUtility.DisplayDialog("Scene khong dung", "Can mo NAVAL_STRIKE_Atlantic V6 va co tau HOSTILE U-BOAT + REPLACEABLE OCEAN SLOT.", "OK");
            return;
        }

        // 1) U Boat goes into the existing visual pivot: never delete the NavalShip script or ship root.
        Transform pivot = submarine.visualPivot;
        RemovePreviousImport(pivot, "NAVAL IMPORT / U BOAT");
        for (int i = 0; i < pivot.childCount; i++)
        {
            Transform child = pivot.GetChild(i);
            Undo.RecordObject(child.gameObject, "Hide built-in submarine model");
            child.gameObject.SetActive(false);
        }
        GameObject newSub = InstantiateAsset(uboat, pivot);
        newSub.name = "NAVAL IMPORT / U BOAT";
        newSub.transform.localPosition = new Vector3(0f, submarineHeightOffset, 0f);
        newSub.transform.localRotation = Quaternion.Euler(0f, submarineYaw, 0f);
        if (autoFitSubmarine)
        {
            Bounds bounds;
            if (TryBounds(newSub, out bounds))
            {
                float length = Mathf.Max(bounds.size.x, bounds.size.z);
                if (length > .001f)
                {
                    float factor = Mathf.Clamp(Mathf.Max(1f, submarineLengthMeters) / length, .0001f, 1000f);
                    newSub.transform.localScale = newSub.transform.localScale * factor;
                }
            }
        }

        // 2) Suimono requires a master module in the scene, in addition to the surface prefab.
        if (suimonoModule != null)
        {
            GameObject existingModule = GameObject.Find("NAVAL IMPORT / SUIMONO MODULE");
            if (existingModule == null)
            {
                existingModule = InstantiateAsset(suimonoModule, null);
                existingModule.name = "NAVAL IMPORT / SUIMONO MODULE";
                existingModule.transform.position = Vector3.zero;
            }
            AssignSuimonoCameraAndLight(existingModule);
        }
        else Debug.LogWarning("SUIMONO MODULE prefab not found. Water system may need the Suimono_Module prefab in the Hierarchy.");

        // Replace only ocean visuals. Keep OceanWorld and its follow/sea-height game logic.
        Transform waterParent = oceanRoot.transform;
        RemovePreviousImport(waterParent, "NAVAL IMPORT / SUIMONO WATER");
        foreach (var rend in waterParent.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (rend == null) continue;
            Undo.RecordObject(rend, "Hide original ocean mesh");
            rend.enabled = false;
        }
        GameObject newWater = InstantiateAsset(water, waterParent);
        newWater.name = "NAVAL IMPORT / SUIMONO WATER";
        newWater.transform.localPosition = new Vector3(0f, waterHeightOffset, 0f);
        newWater.transform.localRotation = Quaternion.identity;
        newWater.transform.localScale = newWater.transform.localScale * Mathf.Max(.001f, waterSizeMultiplier);
        foreach (var rend in newWater.GetComponentsInChildren<Renderer>(true)) rend.enabled = true;

        // 3) Store the War FX prefab inside a Resources ScriptableObject.
        const string resourceDir = "Assets/Resources";
        if (!Directory.Exists(resourceDir)) Directory.CreateDirectory(resourceDir);
        const string configPath = resourceDir + "/NavalImportedVFXSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<NavalImportedVFXSettings>(configPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<NavalImportedVFXSettings>();
            AssetDatabase.CreateAsset(settings, configPath);
        }
        Undo.RecordObject(settings, "Assign War FX explosion");
        settings.warFxExplosion = explosion;
        settings.warFxMuzzle = missileLaunch;
        settings.explosionScale = Mathf.Max(.1f, explosionMultiplier);
        EditorUtility.SetDirty(settings);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("NAVAL ASSET INTEGRATION DONE: HOSTILE U-BOAT model replaced; SUIMONO water visual replaced; WAR FX explosion assigned. Scene saved.");
        EditorUtility.DisplayDialog("Hoan tat", "Da thay 3 asset va luu Scene. Nhan Play de test. Neu nuoc hong, xem Console va kiem tra shader/Module Suimono.", "OK");
    }

    private static void AssignSuimonoCameraAndLight(GameObject root)
    {
        Camera mainCamera = UnityEngine.Object.FindFirstObjectByType<NavalDirector>()?.gameCamera;
        if (mainCamera == null) mainCamera = Camera.main;
        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            { if (l.type == LightType.Directional) { sun = l; break; } }
        }
        foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component == null) continue;
            Type t = component.GetType();
            if (!t.Name.ToLowerInvariant().Contains("suimono") || !t.Name.ToLowerInvariant().Contains("module")) continue;
            foreach (var field in t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
            {
                string name = field.Name.ToLowerInvariant();
                object value = field.GetValue(component);
                if (value != null) continue;
                if (mainCamera != null && name.Contains("camera"))
                {
                    if (field.FieldType == typeof(Transform)) field.SetValue(component, mainCamera.transform);
                    else if (field.FieldType == typeof(GameObject)) field.SetValue(component, mainCamera.gameObject);
                    else if (field.FieldType == typeof(Camera)) field.SetValue(component, mainCamera);
                }
                else if (sun != null && name.Contains("light"))
                {
                    if (field.FieldType == typeof(Transform)) field.SetValue(component, sun.transform);
                    else if (field.FieldType == typeof(GameObject)) field.SetValue(component, sun.gameObject);
                    else if (field.FieldType == typeof(Light)) field.SetValue(component, sun);
                }
            }
            EditorUtility.SetDirty(component);
        }
    }

    private static bool TryBounds(GameObject root, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }
}
#endif

#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NavalStrike;

/// <summary>
/// Only changes ship visuals and War FX references. NEVER touches Suimono,
/// ocean renderers, existing NavalShip/Director scripts, colliders or cameras.
/// </summary>
public sealed class NavalV8ShipFxOnly : EditorWindow
{
    private GameObject uBoatPrefab;
    private GameObject explosionPrefab;
    private GameObject launchPrefab;
    private bool replacePlayer = true;
    private bool replaceEnemy06 = true;
    private float desiredLength = 65f;
    private float modelYaw = 0f;
    private float modelYOffset = 0f;
    private float fxScale = 2.5f;

    [MenuItem("NAVAL STRIKE/11 - V8 THAY U BOAT + WAR FX (KHONG DUNG SUIMONO)")]
    public static void Open()
    {
        var win = GetWindow<NavalV8ShipFxOnly>("Naval V8 - Ship + FX");
        win.minSize = new Vector2(540, 410);
        win.Show();
    }

    private void OnEnable() { AutoFind(); }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("V8 / THAY TAU + HIEN THI WAR FX", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Ban va nay KHONG dong den SUIMONO hoac bien cu. Khong Rebuild Scene. Thoat Play Mode truoc khi Apply.", MessageType.Info);
        if (GUILayout.Button("1. TIM LAI U BOAT + WAR FX", GUILayout.Height(32))) AutoFind();
        uBoatPrefab = (GameObject)EditorGUILayout.ObjectField("U Boat (prefab)", uBoatPrefab, typeof(GameObject), false);
        explosionPrefab = (GameObject)EditorGUILayout.ObjectField("War FX / Explosion", explosionPrefab, typeof(GameObject), false);
        launchPrefab = (GameObject)EditorGUILayout.ObjectField("War FX / Launch (tuy chon)", launchPrefab, typeof(GameObject), false);
        GUILayout.Space(8);
        replacePlayer = EditorGUILayout.ToggleLeft("Thay model TAU NGUOI CHOI (se thay ngay)", replacePlayer);
        replaceEnemy06 = EditorGUILayout.ToggleLeft("Thay model HOSTILE 06 / U-BOAT", replaceEnemy06);
        desiredLength = EditorGUILayout.FloatField("Chieu dai U Boat (met)", desiredLength);
        modelYaw = EditorGUILayout.FloatField("Xoay mui tau Y (do)", modelYaw);
        modelYOffset = EditorGUILayout.FloatField("Chinh len/xuong (met)", modelYOffset);
        fxScale = EditorGUILayout.FloatField("War FX - He so kich thuoc", fxScale);
        GUILayout.Space(10);
        EditorGUILayout.HelpBox("U Boat se HIEN RA thay tau Player neu chon o tren. War FX chi thay duoc khi co no; trong Play nhan F8 de test no truoc tau. Khong tac dong gameplay.", MessageType.None);
        GUI.enabled = !EditorApplication.isPlayingOrWillChangePlaymode;
        if (GUILayout.Button("2. AP DUNG TAU + FX (GIU NGUYEN BIEN CU)", GUILayout.Height(43))) Apply();
        GUI.enabled = true;
        GUILayout.Space(6);
        EditorGUILayout.LabelField("Xong: Play -> xem tau moi -> F8 test no -> Ctrl+S neu can.");
    }

    private static bool IsAsset(GameObject go)
    {
        return go != null && EditorUtility.IsPersistent(go) && AssetDatabase.GetAssetPath(go).StartsWith("Assets/", StringComparison.OrdinalIgnoreCase);
    }

    private static GameObject FindBest(Func<string, string, int> score)
    {
        GameObject best = null;
        int bestScore = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            int rating = score(path.ToLowerInvariant(), System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant());
            if (rating > bestScore)
            {
                var found = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (found != null) { best = found; bestScore = rating; }
            }
        }
        return best;
    }

    private void AutoFind()
    {
        // Must NOT auto-pick SUIMONO or an FX texture/material/scene.
        if (!IsAsset(uBoatPrefab))
            uBoatPrefab = FindBest((path, name) =>
            {
                if (!path.Contains("uboat") && !path.Contains("u_boat") && !path.Contains("cgindi")) return 0;
                int s = 30;
                if (name == "u_boat" || name == "uboat") s += 140;
                if (name.Contains("u_boat")) s += 50;
                if (path.Contains("/prefab")) s += 30;
                if (path.Contains("demo")) s -= 40;
                return s;
            });
        if (!IsAsset(explosionPrefab))
            explosionPrefab = FindBest((path, name) =>
            {
                if (!path.Contains("warfx") && !path.Contains("war fx") && !path.Contains("wfx")) return 0;
                if (!name.Contains("explosion")) return 0;
                int s = 80;
                if (name.Contains("big") || name.Contains("large") || name.Contains("ground")) s += 25;
                if (name.Contains("mine") || name.Contains("land")) s -= 10;
                if (name.Contains("demo")) s -= 100;
                return s;
            });
        if (!IsAsset(launchPrefab))
            launchPrefab = FindBest((path, name) =>
            {
                if (!path.Contains("warfx") && !path.Contains("war fx") && !path.Contains("wfx")) return 0;
                if (!name.Contains("muzzle") && !name.Contains("launch")) return 0;
                int s = 70;
                if (name.Contains("rocket") || name.Contains("missile")) s += 30;
                if (name.Contains("concrete") || name.Contains("impact")) s -= 100;
                if (name.Contains("demo")) s -= 100;
                return s;
            });
        Repaint();
    }

    private static NavalShip[] ActiveSceneShips(Scene scene)
    {
        var all = UnityEngine.Object.FindObjectsByType<NavalShip>(FindObjectsInactive.Include);
        var list = new System.Collections.Generic.List<NavalShip>();
        foreach (NavalShip x in all) if (x != null && x.gameObject.scene == scene) list.Add(x);
        return list.ToArray();
    }

    private void Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name.IndexOf("NAVAL_STRIKE", StringComparison.OrdinalIgnoreCase) < 0)
        {
            EditorUtility.DisplayDialog("NAVAL V8", "Mo scene NAVAL_STRIKE_Atlantic truoc khi ap dung.", "OK");
            return;
        }
        if (!IsAsset(uBoatPrefab) || !IsAsset(explosionPrefab))
        {
            EditorUtility.DisplayDialog("NAVAL V8", "Can keo U_Boat prefab va WFX_Explosion prefab tu tab Project vao hai o dau.", "OK");
            return;
        }
        var ships = ActiveSceneShips(scene);
        NavalShip player = null;
        NavalShip enemy06 = null;
        foreach (var ship in ships)
        {
            if (ship.playerShip) player = ship;
            else if (ship.vesselName.IndexOf("06", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     ship.name.IndexOf("HOSTILE 06", StringComparison.OrdinalIgnoreCase) >= 0)
                enemy06 = ship;
        }
        if ((replacePlayer && (player == null || player.visualPivot == null)) ||
            (replaceEnemy06 && (enemy06 == null || enemy06.visualPivot == null)))
        {
            EditorUtility.DisplayDialog("NAVAL V8", "Khong thay root tau Player/Hostile 06 hoac visualPivot. Dung Rebuild se xoa sua doi; hay kiem tra Scene.", "OK");
            return;
        }

        int changed = 0;
        if (replacePlayer) { ReplaceVisual(player); changed++; }
        if (replaceEnemy06) { ReplaceVisual(enemy06); changed++; }

        const string dir = "Assets/Resources";
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
        string configPath = dir + "/NavalImportedVFXSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<NavalImportedVFXSettings>(configPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<NavalImportedVFXSettings>();
            AssetDatabase.CreateAsset(settings, configPath);
        }
        Undo.RecordObject(settings, "NAVAL V8 assign War FX");
        settings.warFxExplosion = explosionPrefab;
        // Leave old muzzle disabled if it was incorrectly using an Impact Concrete prefab.
        settings.warFxMuzzle = IsAsset(launchPrefab) ? launchPrefab : null;
        settings.explosionScale = Mathf.Clamp(fxScale, .1f, 10f);
        EditorUtility.SetDirty(settings);

        if (player != null && player.GetComponent<NavalV8PreviewFX>() == null)
        {
            Undo.AddComponent<NavalV8PreviewFX>(player.gameObject);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("NAVAL V8 READY: " + changed + " ship models replaced with U Boat. WarFX=" + explosionPrefab.name +
                  ". SEA UNCHANGED. Play and press F8 to test blast in front of player.");
        EditorUtility.DisplayDialog("NAVAL V8 HOAN THANH", "Da thay " + changed + " model tau bang U Boat va gan War FX. KHONG chinh SUIMONO / mat bien.\n\nBam Play, nhan F8 de xem no thu truoc tau.\n\nNeu tau huong nguoc: chinh Xoay mui tau Y = 180 va bam Apply lai.", "OK");
    }

    private void ReplaceVisual(NavalShip ship)
    {
        Transform pivot = ship.visualPivot;
        // Destroy any earlier imported U Boat children to prevent duplicate draw.
        for (int i = pivot.childCount - 1; i >= 0; --i)
        {
            var child = pivot.GetChild(i);
            if (child.name.StartsWith("NAVAL V8 / U BOAT", StringComparison.OrdinalIgnoreCase) ||
                child.name.StartsWith("NAVAL IMPORT / U BOAT", StringComparison.OrdinalIgnoreCase))
                Undo.DestroyObjectImmediate(child.gameObject);
        }
        foreach (Transform child in pivot)
        {
            if (!child.gameObject.activeSelf) continue;
            Undo.RecordObject(child.gameObject, "Hide original ship visual");
            child.gameObject.SetActive(false);
        }
        GameObject model = PrefabUtility.InstantiatePrefab(uBoatPrefab, pivot) as GameObject;
        if (model == null) model = UnityEngine.Object.Instantiate(uBoatPrefab, pivot);
        Undo.RegisterCreatedObjectUndo(model, "NAVAL V8 U Boat model");
        model.name = "NAVAL V8 / U BOAT MODEL";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
        // Preserve the prefab's intrinsic scale while fitting the entire vessel length.
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float horizontalLength = Mathf.Max(b.size.x, b.size.z);
            if (horizontalLength > .001f)
            {
                float factor = Mathf.Clamp(Mathf.Max(10f, desiredLength) / horizontalLength, .001f, 1000f);
                model.transform.localScale *= factor;
            }
            // After sizing, move the hull close to the sea line without moving NavalShip root.
            renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds updated = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) updated.Encapsulate(renderers[i].bounds);
            float approxWaterline = updated.min.y + updated.size.y * .55f;
            model.transform.position += Vector3.up * (-approxWaterline + modelYOffset);
        }
        // Do NOT change hitbox, weapons, ocean or behaviour scripts.
        EditorUtility.SetDirty(ship.gameObject);
    }
}
#endif

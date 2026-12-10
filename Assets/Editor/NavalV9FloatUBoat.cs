#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NavalStrike;

/// <summary>
/// A visual-only editor correction for the V8 imported U Boat.
/// It never touches the NavalShip root, physics, missile launchers, camera,
/// water or imported assets. It adjusts the imported *child* model height.
/// </summary>
public sealed class NavalV9FloatUBoat : EditorWindow
{
    private float submergedPart = 0.22f;
    private float freeboard = 0.4f;
    private bool fixPlayer = true;
    private bool fixEnemy06 = true;

    [MenuItem("NAVAL STRIKE/12 - V9 NANG U BOAT LEN MAT NUOC")]
    public static void Open()
    {
        var window = GetWindow<NavalV9FloatUBoat>("V9 - U Boat Float");
        window.minSize = new Vector2(490, 300);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("NAVAL V9  /  NANG U BOAT LEN MAT NUOC", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "V8 dat U Boat qua thap nen chi thay cot buom. V9 chi doi do cao MODEL (khong doi root tau, camera, hitbox, ten lua, War FX, bien). Thoat Play truoc khi bam.",
            MessageType.Info);
        fixPlayer = EditorGUILayout.ToggleLeft("Sua tau NGUOI CHOI", fixPlayer);
        fixEnemy06 = EditorGUILayout.ToggleLeft("Sua tau dich HOSTILE 06", fixEnemy06);
        EditorGUILayout.Space(8);
        submergedPart = EditorGUILayout.Slider("Phan chieu cao duoi nuoc", submergedPart, 0.08f, 0.40f);
        freeboard = EditorGUILayout.Slider("Nang them (m)", freeboard, -1.5f, 5f);
        EditorGUILayout.HelpBox("Mac dinh: 22% chieu cao model nam duoi mat nuoc. Neu than tau van chim, bam 'NANG THEM +2m'.", MessageType.None);
        GUI.enabled = !EditorApplication.isPlayingOrWillChangePlaymode;
        if (GUILayout.Button("1. TU DONG CAN LAI MUC NOI", GUILayout.Height(42))) AutoCorrect();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("2. NANG THEM +2m", GUILayout.Height(31))) Adjust(2f);
        if (GUILayout.Button("3. HA XUONG -2m", GUILayout.Height(31))) Adjust(-2f);
        EditorGUILayout.EndHorizontal();
        GUI.enabled = true;
    }

    private static bool IsTarget(NavalShip ship, bool player, bool enemy06)
    {
        if (ship == null) return false;
        if (ship.playerShip) return player;
        return enemy06 && ((ship.name.IndexOf("HOSTILE 06", StringComparison.OrdinalIgnoreCase) >= 0) ||
                           (!String.IsNullOrEmpty(ship.vesselName) && ship.vesselName.IndexOf("06", StringComparison.OrdinalIgnoreCase) >= 0));
    }

    private static Transform FindV8Visual(NavalShip ship)
    {
        if (ship == null || ship.visualPivot == null) return null;
        Transform[] children = ship.visualPivot.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in children)
        {
            if (t == ship.visualPivot) continue;
            string n = t.name.ToUpperInvariant();
            if (n.StartsWith("NAVAL V8 / U BOAT MODEL") || n.StartsWith("NAVAL IMPORT / U BOAT")) return t;
        }
        return null;
    }

    private static bool TryBounds(Transform root, out Bounds b)
    {
        b = new Bounds();
        bool found = false;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer) continue;
            if (!found) { b = renderer.bounds; found = true; }
            else b.Encapsulate(renderer.bounds);
        }
        return found && b.size.y > 0.1f;
    }

    private static bool GoodScene(out Scene scene)
    {
        scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded ||
            scene.name.IndexOf("NAVAL_STRIKE", StringComparison.OrdinalIgnoreCase) < 0)
        {
            EditorUtility.DisplayDialog("NAVAL V9", "Mo Scene NAVAL_STRIKE_Atlantic truoc.", "OK");
            return false;
        }
        return true;
    }

    private void AutoCorrect()
    {
        if (!GoodScene(out Scene scene)) return;
        int count = 0;
        float maxShift = 0f;
        var ships = UnityEngine.Object.FindObjectsByType<NavalShip>(FindObjectsInactive.Include);
        foreach (NavalShip ship in ships)
        {
            if (ship.gameObject.scene != scene || !IsTarget(ship, fixPlayer, fixEnemy06)) continue;
            Transform model = FindV8Visual(ship);
            if (model == null || !TryBounds(model, out Bounds bounds)) continue;

            // OceanWorld returns waves around the world's Y=0 plane; the
            // default legacy ocean visual is also placed at Y=0.
            float waterY = 0f;
            OceanWorld ocean = UnityEngine.Object.FindFirstObjectByType<OceanWorld>(FindObjectsInactive.Include);
            if (ocean != null) waterY = ocean.seaLevel;

            // V8 used 55% of the entire model height (including the mast).
            // That placed the broad hull too deeply under water. A 22% target
            // is much closer to the waterline of a surfaced submarine.
            float modelWaterline = bounds.min.y + bounds.size.y * submergedPart;
            float shift = (waterY + freeboard) - modelWaterline;
            Undo.RecordObject(model, "V9 - Correct U Boat waterline");
            model.position += Vector3.up * shift;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            EditorUtility.SetDirty(model);
            maxShift = Mathf.Max(maxShift, Mathf.Abs(shift));
            ++count;
            Debug.Log($"NAVAL V9 UBoat Float: {ship.name} - raised by {shift:+0.00;-0.00;0} m, waterline reference={waterY:0.00}");
        }
        if (count == 0)
        {
            EditorUtility.DisplayDialog("NAVAL V9", "Khong tim thay child 'NAVAL V8 / U BOAT MODEL' tren tau Player / Hostile 06. Hay kiem tra Hierarchy; khong thay doi object nao.", "OK");
            return;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("NAVAL V9 - XONG", $"Da can lai muc noi cho {count} tau. Do dich lon nhat: {maxShift:0.0} m.\n\nNhan Play de xem. Neu tau van qua thap, bam NANG THEM +2m.", "OK");
    }

    private void Adjust(float amount)
    {
        if (!GoodScene(out Scene scene)) return;
        int count = 0;
        var ships = UnityEngine.Object.FindObjectsByType<NavalShip>(FindObjectsInactive.Include);
        foreach (NavalShip ship in ships)
        {
            if (ship.gameObject.scene != scene || !IsTarget(ship, fixPlayer, fixEnemy06)) continue;
            Transform model = FindV8Visual(ship);
            if (model == null) continue;
            Undo.RecordObject(model, "V9 - Adjust U Boat height");
            model.position += Vector3.up * amount;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            EditorUtility.SetDirty(model);
            count++;
        }
        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"NAVAL V9 UBoat Float: adjusted {count} models by {amount:+0.0;-0.0;0}m.");
        }
        else EditorUtility.DisplayDialog("NAVAL V9", "Khong tim thay tau U Boat da thay bang V8 trong Scene.", "OK");
    }
}
#endif

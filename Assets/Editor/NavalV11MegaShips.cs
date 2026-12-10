#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NavalStrike;

/// <summary>
/// V11: 5x visual ship size in the existing V6/V8/V9/V10 scene, without rebuilding.
/// Keeps root scale, NavalDirector, Crest waves, U Boat / War FX imported assets untouched.
/// </summary>
public sealed class NavalV11MegaShips : EditorWindow
{
    private float factor = 5f;
    private float freeboard = 4f;
    private bool scaleHitboxes = true;
    private bool moveMissileLaunchers = true;
    private bool adjustCamera = true;
    private float cameraDistance = 480f;
    private float cameraHeight = 90f;
    private const string Prefix = "NAVAL STRIKE V11";

    [MenuItem("NAVAL STRIKE/14 - V11 PHONG TO TOAN BO TAU 5X")]
    private static void Open()
    {
        var w = GetWindow<NavalV11MegaShips>("Naval V11 - Mega Ships");
        w.minSize = new Vector2(580, 410);
        w.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("V11 / MEGA SHIPS / CREST WATER", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Phong TO MODEL TAU len 5x cho CA TAU PLAYER VA TAU DICH. Giu nguyen root, Crest, U Boat, War FX, AI va ten lua. THOAT Play truoc khi bam. Bam lai khong lam tau to them.", MessageType.Info);
        factor = EditorGUILayout.Slider("He so phong to", factor, 4f, 5f);
        freeboard = EditorGUILayout.Slider("Do cao than tren mat bien (m)", freeboard, 0f, 12f);
        scaleHitboxes = EditorGUILayout.ToggleLeft("Mo rong hitbox cung voi than tau (nen bat)", scaleHitboxes);
        moveMissileLaunchers = EditorGUILayout.ToggleLeft("Nang diem phong ten lua theo kich thuoc tau", moveMissileLaunchers);
        adjustCamera = EditorGUILayout.ToggleLeft("Camera duoi tau / tren cau tau phu hop tau lon", adjustCamera);
        cameraDistance = EditorGUILayout.Slider("Chase camera - khoang cach (m)", cameraDistance, 300f, 700f);
        cameraHeight = EditorGUILayout.Slider("Chase camera - do cao (m)", cameraHeight, 45f, 180f);
        GUILayout.Space(10);
        EditorGUILayout.HelpBox("Nút APPLY co the chay nhieu lan ma khong phong to lien tuc. Nut RESTORE tra ve scale, vi tri model, collider, diem phong va thong so Crest truoc V11.", MessageType.None);
        GUI.enabled = !EditorApplication.isPlayingOrWillChangePlaymode;
        if (GUILayout.Button("1. AP DUNG TAU KHONG LO 5X (ALL SHIPS)", GUILayout.Height(44))) Apply();
        if (GUILayout.Button("2. KHOI PHUC KICH THUOC TRUOC V11", GUILayout.Height(34))) Restore();
        GUI.enabled = true;
        GUILayout.Space(8);
        GUILayout.Label("Khuyen nghi: Scene NAVAL_STRIKE_Atlantic => Apply => Ctrl+S => Play.");
    }

    private static bool CheckScene(out Scene scene)
    {
        scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded ||
            scene.name.IndexOf("NAVAL_STRIKE", StringComparison.OrdinalIgnoreCase) < 0)
        {
            EditorUtility.DisplayDialog(Prefix, "Hay thoat Play va mo Scene NAVAL_STRIKE_Atlantic truoc.", "OK");
            return false;
        }
        return true;
    }

    private static bool HasVisibleMesh(Transform t)
    {
        if (t == null || !t.gameObject.activeInHierarchy) return false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(false))
            if (r != null && r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)) return true;
        return false;
    }

    private static Transform FindVisual(NavalShip ship)
    {
        if (ship == null || ship.visualPivot == null) return null;
        Transform pivot = ship.visualPivot;
        // Prefer V8 imported U Boat model, which is under the model pivot.
        foreach (Transform c in pivot)
            if (c.gameObject.activeSelf && c.name.StartsWith("NAVAL V8 / U BOAT MODEL", StringComparison.OrdinalIgnoreCase)
                && HasVisibleMesh(c)) return c;
        foreach (Transform c in pivot)
            if (c.gameObject.activeSelf && HasVisibleMesh(c)) return c;
        return null;
    }

    private static bool TryBounds(Transform model, out Bounds bounds)
    {
        bounds = new Bounds();
        bool any = false;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(false))
        {
            if (r == null || !r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return any && bounds.size.y > .05f;
    }

    private static float SeaLevel()
    {
        GameObject crest = GameObject.Find("CREST OCEAN");
        if (crest != null) return crest.transform.position.y;
        OceanWorld ocean = UnityEngine.Object.FindFirstObjectByType<OceanWorld>(FindObjectsInactive.Include);
        return ocean != null ? ocean.seaLevel : 0f;
    }

    private static void Capture(NavalShip ship, Transform model, NavalV11ScaleState state)
    {
        if (state.hasBaseline) return;
        Undo.RecordObject(state, "V11 baseline settings");
        state.model = model;
        state.originalLocalScale = model.localScale;
        state.originalLocalPosition = model.localPosition;
        BoxCollider box = ship.GetComponent<BoxCollider>();
        state.hadBoxCollider = box != null;
        if (box != null) { state.originalColliderCenter = box.center; state.originalColliderSize = box.size; }
        state.hadMissileMuzzle = ship.missileMuzzle != null;
        if (state.hadMissileMuzzle) state.originalMissileMuzzleLocalPosition = ship.missileMuzzle.localPosition;
        NavalCrestBuoyancy buoyancy = ship.GetComponent<NavalCrestBuoyancy>();
        state.hadBuoyancy = buoyancy != null;
        if (buoyancy != null) { state.originalBuoyancyLength = buoyancy.length; state.originalBuoyancyBeam = buoyancy.beam; }
        state.hasBaseline = true;
        EditorUtility.SetDirty(state);
    }

    private void Apply()
    {
        if (!CheckScene(out Scene scene)) return;
        NavalShip[] ships = UnityEngine.Object.FindObjectsByType<NavalShip>(FindObjectsInactive.Include);
        int changed = 0, skipped = 0;
        float waterY = SeaLevel();
        foreach (NavalShip ship in ships)
        {
            if (ship == null || ship.gameObject.scene != scene) continue;
            var state = ship.GetComponent<NavalV11ScaleState>();
            Transform model = state != null && state.hasBaseline && state.model != null ? state.model : FindVisual(ship);
            if (model == null) { skipped++; Debug.LogWarning(Prefix + ": khong co mesh hoat dong: " + ship.name); continue; }
            if (state == null) state = Undo.AddComponent<NavalV11ScaleState>(ship.gameObject);
            Capture(ship, model, state);
            Undo.RecordObject(model, "V11 scale model only");
            model.localScale = state.originalLocalScale * factor;
            model.localPosition = state.originalLocalPosition;
            if (TryBounds(model, out Bounds bounds))
            {
                // Use a shallow fraction of *total visual height*, not hull center.
                // More freeboard keeps rough Crest peaks below the main deck.
                bool submarine = model.name.IndexOf("BOAT", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 ship.name.IndexOf("U-BOAT", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 ship.vesselName.IndexOf("U-BOAT", StringComparison.OrdinalIgnoreCase) >= 0;
                float waterlineFraction = submarine ? 0.20f : 0.14f;
                float visualWaterline = bounds.min.y + bounds.size.y * waterlineFraction;
                model.position += Vector3.up * (waterY + freeboard - visualWaterline);
            }
            EditorUtility.SetDirty(model);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);

            NavalCrestBuoyancy buoy = ship.GetComponent<NavalCrestBuoyancy>();
            if (state.hadBuoyancy && buoy != null)
            {
                Undo.RecordObject(buoy, "V11 longer Crest sampling baseline");
                buoy.length = state.originalBuoyancyLength * factor;
                buoy.beam = state.originalBuoyancyBeam * factor;
                EditorUtility.SetDirty(buoy);
            }
            BoxCollider col = ship.GetComponent<BoxCollider>();
            if (scaleHitboxes && state.hadBoxCollider && col != null)
            {
                Undo.RecordObject(col, "V11 bigger ship hitbox");
                col.size = state.originalColliderSize * factor;
                col.center = new Vector3(state.originalColliderCenter.x * factor,
                    state.originalColliderCenter.y * factor, state.originalColliderCenter.z * factor);
                EditorUtility.SetDirty(col);
            }
            if (moveMissileLaunchers && state.hadMissileMuzzle && ship.missileMuzzle != null)
            {
                Undo.RecordObject(ship.missileMuzzle, "V11 missile muzzle position");
                ship.missileMuzzle.localPosition = state.originalMissileMuzzleLocalPosition * factor;
                EditorUtility.SetDirty(ship.missileMuzzle);
            }
            Undo.RecordObject(state, "V11 applied scale");
            state.appliedFactor = factor;
            EditorUtility.SetDirty(state);
            changed++;
        }
        if (adjustCamera)
        {
            NavalDirector dir = UnityEngine.Object.FindFirstObjectByType<NavalDirector>(FindObjectsInactive.Include);
            if (dir != null && dir.gameObject.scene == scene && dir.gameCamera != null)
            {
                var cam = dir.gameCamera.GetComponent<NavalV11CameraLift>();
                if (cam == null) cam = Undo.AddComponent<NavalV11CameraLift>(dir.gameCamera.gameObject);
                Undo.RecordObject(cam, "V11 large ship camera");
                cam.player = dir.Player;
                cam.shipFactor = factor;
                cam.chaseDistance = cameraDistance;
                cam.chaseHeight = cameraHeight;
                cam.lookAtHeight = Mathf.Max(15f, cameraHeight * .4f);
                EditorUtility.SetDirty(cam);
            }
            else Debug.LogWarning(Prefix + ": khong tim thay NavalDirector.gameCamera trong scene. Camera giu nguyen.");
        }
        if (changed == 0)
        {
            EditorUtility.DisplayDialog(Prefix, "Khong thay model trong NavalShip / visualPivot. Scene khong doi.", "OK");
            return;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(Prefix + " DONE: " + changed + " ships now " + factor + "x their pre-V11 model size; skipped=" + skipped +
                  ". Crest retained. WarFX retained. Re-run is safe (no stacking).");
        EditorUtility.DisplayDialog(Prefix + " - XONG", "Da phong to " + changed + " tau len " + factor +
            "x (khong phong to root).\nDa can do noi, sample Crest" + (scaleHitboxes ? ", hitbox" : "") +
            (adjustCamera ? ", camera" : "") + ".\n\nNhan Play de thu. Nut 2 co the hoan tac V11.", "OK");
    }

    private void Restore()
    {
        if (!CheckScene(out Scene scene)) return;
        int count = 0;
        NavalV11ScaleState[] states = UnityEngine.Object.FindObjectsByType<NavalV11ScaleState>(FindObjectsInactive.Include);
        foreach (var state in states)
        {
            if (state == null || state.gameObject.scene != scene || !state.hasBaseline) continue;
            NavalShip ship = state.GetComponent<NavalShip>();
            Transform model = state.model;
            if (model != null)
            {
                Undo.RecordObject(model, "V11 restore model size / position");
                model.localScale = state.originalLocalScale;
                model.localPosition = state.originalLocalPosition;
                EditorUtility.SetDirty(model);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            }
            if (ship != null)
            {
                BoxCollider box = ship.GetComponent<BoxCollider>();
                if (state.hadBoxCollider && box != null)
                {
                    Undo.RecordObject(box, "V11 restore collider");
                    box.center = state.originalColliderCenter;
                    box.size = state.originalColliderSize;
                    EditorUtility.SetDirty(box);
                }
                if (state.hadMissileMuzzle && ship.missileMuzzle != null)
                {
                    Undo.RecordObject(ship.missileMuzzle, "V11 restore missile launcher");
                    ship.missileMuzzle.localPosition = state.originalMissileMuzzleLocalPosition;
                    EditorUtility.SetDirty(ship.missileMuzzle);
                }
                NavalCrestBuoyancy buoy = ship.GetComponent<NavalCrestBuoyancy>();
                if (state.hadBuoyancy && buoy != null)
                {
                    Undo.RecordObject(buoy, "V11 restore Crest buoyancy");
                    buoy.length = state.originalBuoyancyLength;
                    buoy.beam = state.originalBuoyancyBeam;
                    EditorUtility.SetDirty(buoy);
                }
            }
            Undo.DestroyObjectImmediate(state);
            count++;
        }
        foreach (var camera in UnityEngine.Object.FindObjectsByType<NavalV11CameraLift>(FindObjectsInactive.Include))
            if (camera != null && camera.gameObject.scene == scene) Undo.DestroyObjectImmediate(camera);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(Prefix + " RESTORED: " + count + " ships. No asset deletion.");
        EditorUtility.DisplayDialog(Prefix + " - RESTORE", "Da khoi phuc " + count + " tau ve kich thuoc truoc V11.", "OK");
    }
}
#endif

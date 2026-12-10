#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NavalStrike;

/// <summary>One-click attach of Crest buoyancy to all currently loaded NAVAL STRIKE ships.</summary>
public static class NavalV10CrestAutoAttach
{
    [MenuItem("NAVAL STRIKE/13 - V10 TAU DAP DENH THEO SONG CREST")]
    public static void Attach()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("NAVAL V10", "Hay thoat Play Mode truoc khi ap dung.", "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name != "NAVAL_STRIKE_Atlantic")
        {
            EditorUtility.DisplayDialog("NAVAL V10", "Mo Scene NAVAL_STRIKE_Atlantic truoc.", "OK");
            return;
        }
        var ships = Object.FindObjectsByType<NavalShip>(FindObjectsInactive.Include);
        int added = 0, alreadyExists = 0;
        foreach (var ship in ships)
        {
            if (ship == null || ship.gameObject.scene != scene) continue;
            var movement = ship.GetComponent<NavalCrestBuoyancy>();
            if (movement != null) { alreadyExists++; continue; }
            movement = Undo.AddComponent<NavalCrestBuoyancy>(ship.gameObject);
            movement.ship = ship;
            movement.visualPivot = ship.visualPivot;
            movement.length = ship.playerShip ? 65f : 80f;
            movement.beam = ship.playerShip ? 9f : 11f;
            EditorUtility.SetDirty(movement);
            added++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"NAVAL STRIKE V10: Crest buoyancy attached to {added} ships; {alreadyExists} already configured. Keeps existing gameplay, camera, U Boat/War FX and V9 waterline correction.");
        EditorUtility.DisplayDialog("NAVAL V10 - DONE", $"Da gan Crest buoyancy cho {added} tau. Co san: {alreadyExists} tau.\n\nNhan Play de thu tau dap denh; neu muon manh hon, chinh Crest Wave Spectrum.", "OK");
    }
}
#endif

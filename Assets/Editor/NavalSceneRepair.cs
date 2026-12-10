#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NavalStrike;

public static class NavalSceneRepair
{
    [MenuItem("NAVAL STRIKE/00 - REPAIR MISSING SCRIPTS + REBUILD")]
    public static void RepairAndRebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Stop Play Mode", "Stop the game first, then run this command again.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Rebuild NAVAL STRIKE Scene",
            "This fixes the broken script references by regenerating the Scene.\n\n" +
            "Any manual edits made to the old NAVAL_STRIKE_Atlantic scene will be replaced. " +
            "Your Models, Textures and custom replacement slots remain untouched.\n\nContinue?",
            "Rebuild Scene", "Cancel")) return;
        NavalBuilder.Build();
        ValidateScene();
    }

    [MenuItem("NAVAL STRIKE/00B - VALIDATE ACTIVE SCENE COMPONENTS")]
    public static void ValidateScene()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("NAVAL STRIKE: No loaded Scene to validate.");
            return;
        }
        int missing = 0;
        int shipCount = 0;
        int playerCount = 0;
        int enemyCount = 0;
        int directorCount = 0;
        int oceanCount = 0;
        int thermalCount = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (n > 0)
                {
                    missing += n;
                    Debug.LogError("MISSING SCRIPT: " + GetPath(t) + "  count=" + n, t.gameObject);
                }
                NavalShip ship = t.GetComponent<NavalShip>();
                if (ship != null)
                {
                    shipCount++;
                    if (ship.playerShip) playerCount++; else enemyCount++;
                }
                if (t.GetComponent<NavalDirector>() != null) directorCount++;
                if (t.GetComponent<OceanWorld>() != null) oceanCount++;
                if (t.GetComponent<NavalThermal>() != null) thermalCount++;
            }
        }
        if (missing == 0 && shipCount == 8 && playerCount == 1 && enemyCount == 7 && directorCount == 1 && oceanCount == 1 && thermalCount == 1)
            Debug.Log("NAVAL STRIKE VALIDATION OK: 0 Missing Scripts, 1 player + 7 NPC ships, Mission Director, Ocean World and Thermal Camera are attached.");
        else
            Debug.LogError("NAVAL STRIKE VALIDATION FAILED: Missing=" + missing +
                ", ships=" + shipCount + " (player=" + playerCount + ", enemy=" + enemyCount +
                "), directors=" + directorCount + ", oceans=" + oceanCount + ", thermals=" + thermalCount +
                ". Stop Play and run NAVAL STRIKE > 00 - REPAIR MISSING SCRIPTS + REBUILD.");
    }

    private static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
#endif

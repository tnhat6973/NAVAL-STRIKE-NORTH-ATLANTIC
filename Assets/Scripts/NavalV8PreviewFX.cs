using UnityEngine;

namespace NavalStrike
{
    /// <summary>
    /// Optional one-shot VFX preview; no damage, no changes to combat logic.
    /// Only attached to player by editor tool. Press F8 while playing.
    /// </summary>
    public class NavalV8PreviewFX : MonoBehaviour
    {
        private float nextDemo;
        private void Update()
        {
            if (!UnityEngine.Input.GetKeyDown(KeyCode.F8) || Time.time < nextDemo) return;
            NavalShip player = GetComponent<NavalShip>();
            if (player == null || !player.playerShip) return;
            nextDemo = Time.time + 4f;
            Vector3 point = transform.position + transform.forward * 90f + Vector3.up * 4f;
            bool displayed = NavalImportedVFX.TrySpawnExplosion(point, 1f);
            if (!displayed) Debug.LogWarning("NAVAL V8: War FX prefab missing in Assets/Resources/NavalImportedVFXSettings.asset");
            else Debug.Log("NAVAL V8: War FX test explosion displayed ahead of player (F8).");
        }
    }
}

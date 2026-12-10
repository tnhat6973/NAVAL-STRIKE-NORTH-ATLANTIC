using UnityEngine;

namespace NavalStrike
{
    /// <summary>
    /// Camera-only follow-up to NavalDirector.LateUpdate. Preserves its controls, thermal FOV and aim rotation.
    /// Only changes camera position for the large vessel; does not alter NavalDirector or missile logic.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(2500)]
    public sealed class NavalV11CameraLift : MonoBehaviour
    {
        public NavalShip player;
        [Min(1f)] public float shipFactor = 5f;
        [Min(100f)] public float chaseDistance = 480f;
        [Min(10f)] public float chaseHeight = 90f;
        [Min(1f)] public float lookAtHeight = 37f;

        private void LateUpdate()
        {
            NavalDirector director = NavalDirector.Instance;
            if (director == null || !director.Playing || !isActiveAndEnabled) return;
            if (player == null) player = director.Player;
            if (player == null || !player.alive || director.gameCamera == null || director.gameCamera.transform != transform) return;

            Vector3 origin = player.transform.position;
            Vector3 relative = transform.position - origin;
            float d = relative.magnitude;

            // In V6 chase view the original camera is ~132m from the ship.
            // In the optical/bridge/deck views it is < 80m. This protects scoped aiming.
            if (d > 90f && d < 200f)
            {
                Vector3 fromShip = relative - Vector3.up * 25f;
                if (fromShip.sqrMagnitude < 0.1f) return;
                Vector3 wanted = origin + Vector3.up * chaseHeight + fromShip.normalized * chaseDistance;
                transform.position = wanted;
                Vector3 focus = origin + Vector3.up * lookAtHeight;
                transform.rotation = Quaternion.LookRotation((focus - wanted).normalized, Vector3.up);
            }
            else if (d < 90f && shipFactor > 1.01f)
            {
                // Director's bridge and walking local offsets were authored for the ~65m ship.
                // Scale their *camera position* (not the actual controller / deck coordinates).
                Vector3 smallShipLocal = player.transform.InverseTransformPoint(transform.position);
                transform.position = player.transform.TransformPoint(smallShipLocal * shipFactor);
                // Do not replace Director's rotation: it contains player aim/thermal controls.
            }
        }
    }
}

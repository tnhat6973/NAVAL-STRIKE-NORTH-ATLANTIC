using Crest;
using UnityEngine;
using Range = UnityEngine.RangeAttribute;

namespace NavalStrike
{
    /// <summary>
    /// Visual buoyancy for the NAVAL STRIKE arcade controller.
    /// Keeps the existing steering/AI/projectiles; samples actual Crest 4 ocean waves.
    /// Do not add a Rigidbody or the sample Crest BoatProbes to the same ship.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class NavalCrestBuoyancy : MonoBehaviour
    {
        [Header("Optional - populated by V10 menu")]
        public NavalShip ship;
        public Transform visualPivot;

        [Header("Approximate ship size (metres)")]
        [Min(4f)] public float length = 65f;
        [Min(2f)] public float beam = 9f;

        [Header("Buoyancy response")]
        [Tooltip("0 = surface height is used without additional offset. Keep 0 if V9 already corrected imported model waterline.")]
        public float heightOffset = 0f;
        [Range(0.05f, 2f)] public float heaveSmoothTime = 0.4f;
        [Range(0.5f, 12f)] public float pitchRollResponse = 3.5f;
        [Range(0f, 20f)] public float maximumPitchDegrees = 11f;
        [Range(0f, 25f)] public float maximumRollDegrees = 16f;

        // Each height sample needs its own helper because Crest's collision queries
        // are asynchronous and must have a stable ID and point count per frame.
        private readonly SampleHeightHelper center = new SampleHeightHelper();
        private readonly SampleHeightHelper bow = new SampleHeightHelper();
        private readonly SampleHeightHelper stern = new SampleHeightHelper();
        private readonly SampleHeightHelper port = new SampleHeightHelper();
        private readonly SampleHeightHelper starboard = new SampleHeightHelper();

        private bool hasHeight;
        private float smoothedHeight;
        private float heaveVelocity;
        private Quaternion smoothTilt = Quaternion.identity;
        private Vector3 originalVisualPosition;
        private Quaternion originalVisualRotation;
        private bool cachedVisual;

        private void Awake()
        {
            if (ship == null) ship = GetComponent<NavalShip>();
            if (visualPivot == null && ship != null) visualPivot = ship.visualPivot;
            if (visualPivot != null)
            {
                cachedVisual = true;
                originalVisualPosition = visualPivot.localPosition;
                originalVisualRotation = visualPivot.localRotation;
            }
        }

        private void Update()
        {
            if (ship == null || !ship.alive || OceanRenderer.Instance == null) return;
            if (NavalDirector.Instance != null && !NavalDirector.Instance.Playing) return;

            Vector3 origin = transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.5f || right.sqrMagnitude < 0.5f) return;

            float halfLength = Mathf.Max(2f, length * 0.5f);
            float halfBeam = Mathf.Max(1f, beam * 0.5f);
            float minimumWavelength = Mathf.Max(1f, beam * .30f);

            if (!TrySample(center, origin, minimumWavelength, out float centerHeight)) return;

            if (!hasHeight)
            {
                smoothedHeight = origin.y;
                hasHeight = true;
            }
            smoothedHeight = Mathf.SmoothDamp(smoothedHeight, centerHeight + heightOffset,
                ref heaveVelocity, heaveSmoothTime, Mathf.Infinity, Time.deltaTime);

            // Existing NavalShip.Update sets its own approximate wave height in Update.
            // This component executes afterwards and overrides only that value.
            transform.position = new Vector3(origin.x, smoothedHeight, origin.z);

            if (!cachedVisual || visualPivot == null) return;

            float front = centerHeight, rear = centerHeight;
            float left = centerHeight, rightHeight = centerHeight;
            TrySample(bow, origin + forward * halfLength, minimumWavelength, out front, centerHeight);
            TrySample(stern, origin - forward * halfLength, minimumWavelength, out rear, centerHeight);
            TrySample(port, origin - right * halfBeam, minimumWavelength, out left, centerHeight);
            TrySample(starboard, origin + right * halfBeam, minimumWavelength, out rightHeight, centerHeight);

            float pitch = Mathf.Clamp(Mathf.Atan2(front - rear, 2f * halfLength) * Mathf.Rad2Deg,
                -maximumPitchDegrees, maximumPitchDegrees);
            float roll = Mathf.Clamp(Mathf.Atan2(left - rightHeight, 2f * halfBeam) * Mathf.Rad2Deg,
                -maximumRollDegrees, maximumRollDegrees);

            Quaternion desiredTilt = Quaternion.Euler(pitch, 0f, roll);
            float blending = 1f - Mathf.Exp(-pitchRollResponse * Time.deltaTime);
            smoothTilt = Quaternion.Slerp(smoothTilt, desiredTilt, blending);

            // NavalShip animates the same pivot every Update. Replace the old tiny
            // fake wobble with real Crest pitch/roll. V9's adjusted U Boat child
            // remains untouched, so its waterline is not reset.
            visualPivot.localPosition = originalVisualPosition;
            visualPivot.localRotation = smoothTilt * originalVisualRotation;
        }

        private static bool TrySample(SampleHeightHelper helper, Vector3 point, float minSpatialLength,
            out float height, float fallback = 0f)
        {
            helper.Init(point, minSpatialLength);
            height = fallback;
if (!helper.Sample(out height))            {
                height = fallback;
                return false;
            }
            return true;
        }
    }
}

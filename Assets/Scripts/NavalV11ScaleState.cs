using UnityEngine;

namespace NavalStrike
{
    /// <summary>Remembers pre-V11 visual / collider / buoyancy settings so the editor button is repeatable and reversible.</summary>
    [DisallowMultipleComponent]
    public sealed class NavalV11ScaleState : MonoBehaviour
    {
        public Transform model;
        public bool hasBaseline;
        public Vector3 originalLocalScale;
        public Vector3 originalLocalPosition;
        public bool hadBoxCollider;
        public Vector3 originalColliderCenter;
        public Vector3 originalColliderSize;
        public bool hadMissileMuzzle;
        public Vector3 originalMissileMuzzleLocalPosition;
        public bool hadBuoyancy;
        public float originalBuoyancyLength;
        public float originalBuoyancyBeam;
        public float appliedFactor = 1f;
    }
}

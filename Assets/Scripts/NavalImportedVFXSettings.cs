using UnityEngine;

namespace NavalStrike
{
    // Serialized reference library; file name intentionally matches class name for Unity.
    public class NavalImportedVFXSettings : ScriptableObject
    {
        public GameObject warFxExplosion;
        public GameObject warFxMuzzle;
        public float explosionScale = 3.0f;
        public float muzzleScale = 1.0f;
    }
}

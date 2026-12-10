using System;
using UnityEngine;

namespace NavalStrike
{
    public class OceanWorld : MonoBehaviour
    {
        public Transform follow;
        public float seaLevel = 0f;
        private static OceanWorld current;
        private void Awake() { current = this; }
        public static float Height(Vector3 p)
        {
            float t = Time.time;
            return Mathf.Sin(p.x * .024f + t * 1.25f) * .66f +
                   Mathf.Sin(p.z * .019f + t * .91f + p.x * .005f) * .56f +
                   Mathf.Sin((p.x + p.z) * .067f + t * 2.10f) * .14f;
        }
        private void LateUpdate()
        {
            if (follow != null)
                transform.position = new Vector3(follow.position.x, seaLevel, follow.position.z);
        }
    }
}

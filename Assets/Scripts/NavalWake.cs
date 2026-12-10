using UnityEngine;

namespace NavalStrike
{
    // Foam ribbons are visual-only and can be removed when replacing the sea with an advanced ocean asset.
    public class NavalWake : MonoBehaviour
    {
        public NavalShip ship;
        public TrailRenderer foamTrail;
        public float minKnotsForWake=2f;
        private void LateUpdate()
        {
            if (ship==null || foamTrail==null) return;
            float speed=Mathf.Abs(ship.currentSpeed);
            float factor=Mathf.Clamp01(speed/16f);
            foamTrail.emitting=ship.alive && speed>minKnotsForWake;
            foamTrail.startWidth=6f+factor*11f;
            foamTrail.endWidth=18f+factor*8f;
            var c=new Color(.72f,.89f,.92f,.37f*factor);
            foamTrail.startColor=c;
            foamTrail.endColor=new Color(.52f,.78f,.85f,0f);
        }
    }
}

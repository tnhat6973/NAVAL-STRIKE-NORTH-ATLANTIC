using UnityEngine;

namespace NavalStrike
{
    [RequireComponent(typeof(Camera))]
    public class NavalThermal : MonoBehaviour
    {
        public bool active;
        public Material material;
        private void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if(active && material != null) Graphics.Blit(source,destination,material);
            else Graphics.Blit(source,destination);
        }
    }
}

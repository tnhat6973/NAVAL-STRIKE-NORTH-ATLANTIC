using System.Collections.Generic;
using UnityEngine;

namespace NavalStrike
{
    // Long-lived, world-space pillar visible through the 12x thermal optic at 20-30 km.
    // It follows the ship while the object is active, then remains over the wreck.
    public class NavalSmokeColumn : MonoBehaviour
    {
        private static readonly Dictionary<NavalShip, NavalSmokeColumn> Columns =
            new Dictionary<NavalShip, NavalSmokeColumn>();
        private static Material smokeMaterial;
        private NavalShip source;
        private ParticleSystem system;
        private float deathTime;
        private bool wreckPlume;

        public static void AttachToShip(NavalShip ship, bool sinking)
        {
            if (ship == null) return;
            NavalSmokeColumn existing;
            if (Columns.TryGetValue(ship, out existing) && existing != null)
            {
                if (sinking) existing.UpgradeToWreck();
                existing.deathTime = Mathf.Max(existing.deathTime, Time.time + (sinking ? 65f : 37f));
                return;
            }
            var go = new GameObject("V6 HIT / BLACK SMOKE COLUMN");
            go.transform.position = ship.transform.position + Vector3.up * 8f;
            var plume = go.AddComponent<NavalSmokeColumn>();
            plume.source = ship;
            plume.deathTime = Time.time + (sinking ? 65f : 37f);
            plume.Build();
            Columns[ship] = plume;
            if (sinking) plume.UpgradeToWreck();
        }

        private void Build()
        {
            system = gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 21f);
            main.startSize = new ParticleSystem.MinMaxCurve(32f, 58f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.055f, .06f, .063f, .78f), new Color(.16f, .17f, .18f, .61f));
            main.gravityModifier = -.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 750;
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 24f;
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 14f;
            var colorOverTime = system.colorOverLifetime;
            colorOverTime.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new[] {new GradientColorKey(Color.white, 0f),new GradientColorKey(Color.white,1f)},
                new[] {new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.85f, .16f),
                       new GradientAlphaKey(.72f, .6f),new GradientAlphaKey(0f, 1f)});
            colorOverTime.color = new ParticleSystem.MinMaxGradient(fade);
            var sizeOverTime = system.sizeOverLifetime;
            sizeOverTime.enabled = true;
            sizeOverTime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .45f, 1f, 1.5f));
            var renderer = GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = MakeSmokeMaterial();
            system.Play();
        }

        private void UpgradeToWreck()
        {
            if (wreckPlume || system == null) return;
            wreckPlume = true;
            var emission = system.emission;
            emission.rateOverTime = 40f;
            var main = system.main;
            main.startSize = new ParticleSystem.MinMaxCurve(44f, 73f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(17f, 26f);
        }

        private static Material MakeSmokeMaterial()
        {
            if (smokeMaterial != null) return smokeMaterial;
            Shader shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            smokeMaterial = new Material(shader);
            smokeMaterial.name = "NAVAL V6 BLACK SMOKE (procedural alpha)";
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Soft Smoke Alpha";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + .5f - size*.5f) / (size*.5f);
                float dy = (y + .5f - size*.5f) / (size*.5f);
                float radius = Mathf.Sqrt(dx*dx + dy*dy);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 1.25f);
                pixels[y*size+x] = new Color(1f, 1f, 1f, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            smokeMaterial.mainTexture = texture;
            return smokeMaterial;
        }

        private void LateUpdate()
        {
            if (source != null && source.gameObject.activeInHierarchy)
                transform.position = source.transform.position + Vector3.up * 8f;
            if (Time.time >= deathTime)
            {
                if (system != null && system.isEmitting) system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (Time.time >= deathTime + 14f) Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (source != null && Columns.ContainsKey(source) && Columns[source] == this)
                Columns.Remove(source);
        }
    }
}

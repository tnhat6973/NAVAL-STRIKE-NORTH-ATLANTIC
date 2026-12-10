using System;
using UnityEngine;

namespace NavalStrike
{
    public class NavalFX
    {
        private static Material particleMat;
        public static Material TrailMaterial
        {
            get
            {
                if (particleMat == null)
                {
                    Shader s = Shader.Find("Sprites/Default");
                    if (s == null) s = Shader.Find("Unlit/Color");
                    particleMat = new Material(s);
                }
                return particleMat;
            }
        }
        public static void Explosion(Vector3 p, float scale)
        {
            if (NavalImportedVFX.TrySpawnExplosion(p, scale)) return;
            Spawn(p, 140, 1.55f, 13f*scale, 4.2f*scale, new Color(1f,.42f,.08f), false);
            Smoke(p+Vector3.up*2f, scale*1.3f);
            var lightObj = new GameObject("EXPLOSION FLASH");
            lightObj.transform.position = p;
            var l = lightObj.AddComponent<Light>(); l.type=LightType.Point; l.color=new Color(1f,.40f,.14f); l.range=85f*scale; l.intensity=7f;
            UnityEngine.Object.Destroy(lightObj,.14f);
        }
        public static void Spray(Vector3 p,float scale) { Spawn(p, 58, 1.9f, 11f*scale, 2.3f*scale, new Color(.65f,.85f,.89f,.8f), false); }
        public static void Smoke(Vector3 p,float scale) { Spawn(p, 18, 3.5f, 2f*scale, 2.2f*scale, new Color(.19f,.22f,.24f,.40f), true); }
        public static void Sparks(Vector3 p) { Spawn(p, 35, .72f, 10f, .25f, new Color(1f,.7f,.2f), false); }
        public static void Muzzle(Vector3 p,Vector3 direction)
        {
            if (NavalImportedVFX.TrySpawnMuzzle(p, direction)) return;
            Spawn(p, 18, .25f, 14f, .65f, new Color(1f,.8f,.3f), false);
        }
        private static void Spawn(Vector3 p, short count, float lifetime, float speed, float size, Color color, bool rising)
        {
            var go = new GameObject(rising ? "SMOKE VFX" : "IMPACT VFX");
            go.transform.position = p;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.duration = .35f;
            main.loop = false;
            main.startLifetime=lifetime;
            main.startSpeed=speed;
            main.startSize=size;
            main.startColor=color;
            main.gravityModifier = rising ? -.16f : .18f;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var em=ps.emission; em.enabled=true; em.rateOverTime=0f;
            em.SetBursts(new[] {new ParticleSystem.Burst(0f,count)});
            var sh=ps.shape; sh.shapeType=ParticleSystemShapeType.Sphere; sh.radius = rising?1.8f:.5f;
            var col=ps.colorOverLifetime; col.enabled=true;
            Gradient grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(color,0f),new GradientColorKey(color,.5f),new GradientColorKey(new Color(.08f,.08f,.08f),1f)},
                new[]{new GradientAlphaKey(color.a,0f),new GradientAlphaKey(color.a*.55f,.5f),new GradientAlphaKey(0f,1f)});
            col.color=grad;
            var shapeRenderer=go.GetComponent<ParticleSystemRenderer>();
            shapeRenderer.material=TrailMaterial;
            ps.Play();
            UnityEngine.Object.Destroy(go,lifetime+1f);
        }
    }
}

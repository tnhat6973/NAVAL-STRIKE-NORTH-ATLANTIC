using System;
using UnityEngine;

namespace NavalStrike
{
    public class NavalProjectile : MonoBehaviour
    {
        public float speed = 110f;
        public float damage = 220f;
        public bool guided;
        public NavalShip target;
        public NavalShip owner;
        // Point-of-aim is always recorded at launch. Homing requires an acquired seeker.
        private Vector3 navigationPoint;
        private bool hasNavigationPoint;
        private float maxTurnRate = 32f;
        private float initialSeaHeight;
        private bool hasClimbed;
        private float life;
        private float nextSmokeTime;
        private TrailRenderer trail;
        private Renderer bodyRenderer;
        private static Material missileMat;
        private static Material shellMat;
        public static NavalProjectile Launch(Vector3 position, Vector3 direction, bool missile, NavalShip target, NavalShip owner)
        {
            var g = new GameObject(missile ? "GUIDED MISSILE / ROCKET TRAIL" : "NAVAL SHELL");
            g.transform.position = position;
            g.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            var p = g.AddComponent<NavalProjectile>();
            p.guided = missile;
            p.owner = owner;
            p.target = target;
            p.initialSeaHeight = OceanWorld.Height(position);
            var missileObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            missileObject.name = "PROJECTILE VISUAL (replaceable)";
            missileObject.transform.SetParent(g.transform, false);
            missileObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            missileObject.transform.localScale = missile ? new Vector3(.45f, 1.8f, .45f) : new Vector3(.18f, .45f, .18f);
            Collider c = missileObject.GetComponent<Collider>(); if (c != null) UnityEngine.Object.Destroy(c);
            Renderer r = missileObject.GetComponent<Renderer>();
            if (missileMat == null) { missileMat = new Material(Shader.Find("Standard")); missileMat.color = new Color(.85f,.85f,.80f); missileMat.SetFloat("_Metallic", .65f); missileMat.SetFloat("_Glossiness", .55f); }
            if (shellMat == null) { shellMat = new Material(Shader.Find("Standard")); shellMat.color = new Color(.24f,.25f,.28f); shellMat.SetFloat("_Metallic", .8f); }
            r.sharedMaterial = missile ? missileMat : shellMat;
            p.bodyRenderer = r;
            p.trail = g.AddComponent<TrailRenderer>();
            p.trail.time = missile ? 1.8f : .18f;
            p.trail.startWidth = missile ? 1.6f : .2f;
            p.trail.endWidth = 0f;
            p.trail.material = NavalFX.TrailMaterial;
            p.trail.startColor = missile ? new Color(1f,.68f,.3f,.9f) : new Color(1f,.75f,.45f,.8f);
            p.trail.endColor = new Color(.25f,.35f,.37f,0f);
            return p;
        }
        public void ConfigureNavigation(Vector3 aimPoint, float turnDegreesPerSecond)
        {
            navigationPoint = aimPoint;
            hasNavigationPoint = true;
            maxTurnRate = Mathf.Clamp(turnDegreesPerSecond, 8f, 80f);
        }

        private void Update()
        {
            if (NavalDirector.Instance == null || !NavalDirector.Instance.Playing) return;
            float dt = Time.deltaTime;
            life += dt;
            if (life > (guided ? 115f : 7f)) { Destroy(gameObject); return; }
            if (guided)
            {
                Vector3 aim = navigationPoint;
                bool steer = hasNavigationPoint;
                if (target != null && target.alive)
                {
                    Vector3 targetPosition = target.transform.position + Vector3.up * 7f;
                    Vector3 horizontal = targetPosition - transform.position;
                    horizontal.y = 0f;
                    float range = horizontal.magnitude;
                    // Fictional cruise flight: climb over sea during midcourse, then
                    // automatically descend to the moving target on terminal approach.
                    if (range > 2600f)
                    {
                        aim = targetPosition + target.transform.forward * target.currentSpeed * 1.0f;
                        aim.y = Mathf.Max(initialSeaHeight + 145f, transform.position.y + Mathf.Clamp(145f - transform.position.y, -25f, 25f));
                    }
                    else
                    {
                        float travelTime = range / Mathf.Max(1f, speed);
                        aim = targetPosition + target.transform.forward * (target.currentSpeed * travelTime);
                        hasClimbed = true;
                    }
                    steer = true;
                }
                else if (hasNavigationPoint)
                {
                    // Unlocked missiles obey the optical sight, with no random scatter.
                    aim = navigationPoint;
                }
                if (steer && Vector3.Distance(transform.position, aim) > 10f)
                {
                    Vector3 direction = (aim - transform.position).normalized;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(direction, Vector3.up), maxTurnRate * dt);
                }
                if (Time.time >= nextSmokeTime)
                {
                    nextSmokeTime = Time.time + .42f;
                    NavalFX.Smoke(transform.position, .16f);
                }
            }
            Vector3 from = transform.position;
            Vector3 next = from + transform.forward * speed * dt;
            if (!guided) next += Vector3.down * (life * 2.3f * dt);
            Vector3 travel = next-from;
            RaycastHit hit;
            bool contact = Physics.SphereCast(from, guided ? 1.7f : .45f, travel.normalized,
                out hit, travel.magnitude + .3f, ~0, QueryTriggerInteraction.Ignore);
            if (contact)
            {
                var ship = hit.collider.GetComponentInParent<NavalShip>();
                if (ship != null && ship != owner && ship.alive) { Impact(hit.point, ship); return; }
            }
            transform.position = next;
            if (target != null && target.alive && target != owner && Vector3.Distance(transform.position, target.transform.position + Vector3.up * 4f) < (guided ? 28f : 5f))
            { Impact(transform.position, target); return; }
            if (transform.position.y < OceanWorld.Height(transform.position) - .15f && life > .35f)
            { NavalFX.Spray(transform.position, guided ? 1.9f : .7f); Destroy(gameObject); }
        }
        private void Impact(Vector3 point, NavalShip hit)
        {
            if (guided) NavalFX.Explosion(point, 1.25f); else NavalFX.Explosion(point, .55f);
            NavalAudio.PlayAt(NavalDirector.Instance != null ? NavalDirector.Instance.impactClip : null, point, .85f, 850f);
            if (hit != null) hit.TakeDamage(damage, point, owner);
            Destroy(gameObject);
        }
    }
}

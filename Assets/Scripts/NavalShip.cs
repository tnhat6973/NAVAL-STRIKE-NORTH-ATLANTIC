using System;
using UnityEngine;

namespace NavalStrike
{
    public class NavalShip : MonoBehaviour
    {
        [Header("Identity")]
        public bool playerShip;
        public string vesselName = "UNKNOWN VESSEL";
        public int pointValue = 1;
        [Header("Motion")]
        public float maxSpeed = 26f;
        public float acceleration = 8f;
        public float turnRate = 22f;
        public float hitPoints = 360f;
        public float maxHitPoints = 360f;
        [Header("Model slot / visual pivot")]
        public Transform visualPivot;
        public Transform cannonMuzzle;
        public Transform missileMuzzle;
        public AudioClip engineAudio;
        public AudioClip splashAudio;
        public bool alive = true;
        public float currentSpeed;
        private Vector3 initialVisualPos;
        private Quaternion initialVisualRotation;
        private float sinkTimer;
        private float attackCooldown;
        private float missileCooldown;
        private float evasiveTime;
        private float wanderDirection;
        private AudioSource engineSource;
        private float nextSmoke;
        private float lastRepair;
        private bool awarded;
        public float HealthRatio => Mathf.Clamp01(hitPoints / Mathf.Max(1f, maxHitPoints));
        public bool IsSinking => !alive;
        private void Awake()
        {
            if (maxHitPoints <= 0) maxHitPoints = hitPoints;
            if (playerShip)
            {
                // Arcade speed preset: 200 m/s = 1 km in 5 seconds while holding W.
                // Overwrite old Scene Inspector values at runtime, enemies stay slow.
                maxSpeed = 200f;
                acceleration = 4000f;
                turnRate = 13f;
            }
            if (visualPivot != null)
            {
                initialVisualPos = visualPivot.localPosition;
                initialVisualRotation = visualPivot.localRotation;
            }
            engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.clip = engineAudio;
            engineSource.loop = true;
            engineSource.spatialBlend = 1f;
            engineSource.maxDistance = 350f;
            engineSource.volume = playerShip ? .18f : .25f;
            if (engineAudio != null) engineSource.Play();
            attackCooldown = 9999f; // all naval guns disabled: missiles only
            missileCooldown = UnityEngine.Random.Range(17f, 25f);
            evasiveTime = UnityEngine.Random.Range(3f, 10f);
            wanderDirection = UnityEngine.Random.value > .5f ? 1f : -1f;
        }
        private void Update()
        {
            if (!alive) { AnimateSinking(); return; }
            if (NavalDirector.Instance == null || !NavalDirector.Instance.Playing) return;
            if (playerShip) PlayerMotion(); else EnemyMotion();
            transform.position += transform.forward * (currentSpeed * Time.deltaTime);
            Vector3 p = transform.position;
            p.y = OceanWorld.Height(p) * .65f;
            transform.position = p;
            if (visualPivot != null)
            {
                float wobble = Mathf.Sin(Time.time * 1.27f + transform.position.x * .01f);
                float roll = Mathf.Sin(Time.time * .91f + transform.position.z * .03f) * 1.6f;
                visualPivot.localPosition = initialVisualPos + Vector3.up * wobble * .23f;
                visualPivot.localRotation = initialVisualRotation * Quaternion.Euler(wobble * .9f, 0f, roll);
            }
            if (engineSource != null) engineSource.pitch = .70f + Mathf.Abs(currentSpeed) / Mathf.Max(1f,maxSpeed) * .35f;
            if (hitPoints < maxHitPoints * .45f && Time.time > nextSmoke)
            {
                nextSmoke = Time.time + .8f;
                NavalFX.Smoke(transform.position + Vector3.up * 5f, .7f);
            }
        }
        private void PlayerMotion()
        {
            float throttle = NavalDirector.Instance != null && NavalDirector.Instance.DeckWalking ? 0f : NavalInput.Throttle;
            float steer = NavalDirector.Instance != null && NavalDirector.Instance.DeckWalking ? 0f : NavalInput.Steer;
            float targetSpeed = throttle >= 0 ? throttle * maxSpeed : throttle * maxSpeed * .38f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
            transform.Rotate(Vector3.up, steer * turnRate * Time.deltaTime * Mathf.Clamp01(.3f + Mathf.Abs(currentSpeed)/maxSpeed));
            if (NavalInput.Repair && Time.time - lastRepair > 25f)
            {
                lastRepair = Time.time;
                hitPoints = Mathf.Min(maxHitPoints, hitPoints + maxHitPoints * .18f);
                NavalFX.Spray(transform.position + Vector3.up * 3f, .8f);
            }
        }
        // V5 doctrine: hostile vessels patrol at long stand-off range instead of rushing the player.
        private void EnemyMotion()
        {
            NavalShip player = NavalDirector.Instance.Player;
            if (player == null || !player.alive)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 4f);
                return;
            }
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance < 1f) return;
            evasiveTime -= Time.deltaTime;
            if (evasiveTime <= 0f)
            {
                evasiveTime = UnityEngine.Random.Range(12f, 20f);
                wanderDirection *= -1f;
            }
            Vector3 toward = toPlayer.normalized;
            Vector3 tangent = Vector3.Cross(Vector3.up, toward) * wanderDirection;
            Vector3 desired;
            // Every enemy maintains a patrol orbit; never intentionally closes inside 19km.
            if (distance < 19000f)
                desired = (-toward * 1.2f + tangent * .4f).normalized;
            else if (distance > 31000f)
                desired = (toward * .9f + tangent * .45f).normalized;
            else
                desired = (tangent * 1f + toward * Mathf.Clamp((distance - 25000f) / 10000f, -.3f, .3f)).normalized;
            float turn = Vector3.SignedAngle(transform.forward, desired, Vector3.up);
            transform.Rotate(Vector3.up, Mathf.Clamp(turn, -turnRate * Time.deltaTime, turnRate * Time.deltaTime));
            float cruise = maxSpeed * (distance < 19000f ? .78f : .52f);
            currentSpeed = Mathf.MoveTowards(currentSpeed, cruise, acceleration * Time.deltaTime);

            missileCooldown -= Time.deltaTime;
            if (distance > 18000f && distance <= 34000f && missileCooldown <= 0f)
            {
                if (NavalDirector.Instance.AuthorizeEnemyLaunch(this, distance))
                {
                    FireMissile(player, false);
                    missileCooldown = UnityEngine.Random.Range(36f, 55f);
                }
                else missileCooldown = UnityEngine.Random.Range(3f, 6f);
            }
        }
        public void FireCannon(NavalShip target, bool fromPlayer)
        {
            Vector3 origin = cannonMuzzle != null ? cannonMuzzle.position : transform.position + Vector3.up*8f + transform.forward*20f;
            Vector3 direction = fromPlayer && NavalDirector.Instance != null ? NavalDirector.Instance.AimDirection(origin, target) :
                (target != null ? (target.transform.position + Vector3.up*4f - origin).normalized : transform.forward);
            var projectile = NavalProjectile.Launch(origin, direction, false, target, this);
            projectile.speed = 220f;
            projectile.damage = fromPlayer ? 78f : 11f;
            NavalFX.Muzzle(origin, direction);
            NavalAudio.PlayAt(NavalDirector.Instance != null ? NavalDirector.Instance.cannonClip : null, origin, 1f, 650f);
        }
        public void FireMissile(NavalShip target, bool fromPlayer)
        {
            Vector3 origin = missileMuzzle != null ? missileMuzzle.position : transform.position + Vector3.up * 9f + transform.forward * 10f;
            NavalDirector director = NavalDirector.Instance;
            Vector3 destination = target != null ? target.transform.position + Vector3.up * 7f : origin + transform.forward * 2200f;
            NavalShip seekerTarget = target;
            float turnLimit = 32f;
            if (director != null)
            {
                // Launch direction, fixed sight point and optional seeker are resolved AT THE SHOT.
                // An unlocked missile can miss; it is not magically redirected to a TAB-selected ship.
                if (fromPlayer)
                    director.ResolvePlayerMissile(origin, out destination, out seekerTarget, out turnLimit);
                else
                    director.ResolveEnemyMissile(origin, target, out destination, out seekerTarget, out turnLimit);
            }
            Vector3 dir = fromPlayer && director!=null ? director.CameraBoresightDirection(origin) : (destination-origin).normalized;
            if (seekerTarget != null && fromPlayer)
                dir = (seekerTarget.transform.position + Vector3.up * 6f - origin).normalized;
            if (dir.sqrMagnitude < .001f) dir = transform.forward;
            var projectile = NavalProjectile.Launch(origin, dir, true, seekerTarget, this);
            projectile.speed = fromPlayer ? 730f : 490f;
            projectile.damage = fromPlayer ? 235f : 25f;
            projectile.ConfigureNavigation(destination, turnLimit);
            NavalFX.Muzzle(origin, dir);
            NavalAudio.PlayAt(director != null ? director.missileClip : null, origin, .92f, 1200f);
        }
        public void TakeDamage(float amount, Vector3 point, NavalShip origin)
        {
            if (!alive) return;
            hitPoints = Mathf.Max(0f, hitPoints - amount);
            NavalFX.Sparks(point);
            if (!playerShip) NavalSmokeColumn.AttachToShip(this, hitPoints <= 0f);
            if (hitPoints <= 0f)
            {
                alive = false;
                sinkTimer = 0f;
                currentSpeed = 0f;
                NavalFX.Explosion(transform.position + Vector3.up*5f, 1.9f);
                NavalAudio.PlayAt(NavalDirector.Instance != null ? NavalDirector.Instance.explosionClip : null,
                    transform.position, 1f, 950f);
                if (!playerShip && !awarded && NavalDirector.Instance != null)
                {
                    awarded = true;
                    NavalDirector.Instance.RegisterKill(this);
                }
                if (playerShip && NavalDirector.Instance != null) NavalDirector.Instance.PlayerLost();
            }
            else if (!playerShip && origin != null && origin.playerShip && NavalDirector.Instance != null)
            {
                NavalDirector.Instance.HitConfirmed();
            }
        }
        private void AnimateSinking()
        {
            sinkTimer += Time.deltaTime;
            if (visualPivot != null)
            {
                visualPivot.localPosition = initialVisualPos + Vector3.down * Mathf.Min(15f, sinkTimer * .94f);
                visualPivot.localRotation = initialVisualRotation * Quaternion.Euler(sinkTimer * 3.6f, 0f, sinkTimer * 4.4f);
            }
            if (sinkTimer < 9f && Time.time > nextSmoke)
            {
                nextSmoke = Time.time + 1.2f;
                NavalFX.Smoke(transform.position + Vector3.up*4f, 1.4f);
            }
            if (sinkTimer > 20f) gameObject.SetActive(false);
        }
    }
}

using UnityEngine;

namespace NavalStrike
{
    public static class NavalImportedVFX
    {
        private static NavalImportedVFXSettings loaded;
        private static bool triedLoad;

        private static NavalImportedVFXSettings Settings
        {
            get
            {
                if (!triedLoad)
                {
                    loaded = Resources.Load<NavalImportedVFXSettings>("NavalImportedVFXSettings");
                    triedLoad = true;
                }
                return loaded;
            }
        }

        public static bool TrySpawnExplosion(Vector3 position, float scale)
        {
            var cfg = Settings;
            if (cfg == null || cfg.warFxExplosion == null) return false;
            Spawn(cfg.warFxExplosion, position, Quaternion.identity,
                Mathf.Max(0.1f, cfg.explosionScale * scale), 15f);
            return true;
        }

        public static bool TrySpawnMuzzle(Vector3 position, Vector3 forward)
        {
            var cfg = Settings;
            if (cfg == null || cfg.warFxMuzzle == null) return false;
            Quaternion rotation = forward.sqrMagnitude > .001f ? Quaternion.LookRotation(forward) : Quaternion.identity;
            Spawn(cfg.warFxMuzzle, position, rotation, Mathf.Max(0.1f, cfg.muzzleScale), 6f);
            return true;
        }

        private static void Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float scale, float lifetime)
        {
            GameObject instance = Object.Instantiate(prefab, position, rotation);
            instance.name = "NAVAL / WAR FX - " + prefab.name;
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale, Vector3.one * scale);
            if (!instance.activeSelf) instance.SetActive(true);
            foreach (var particle in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!particle.gameObject.activeInHierarchy) particle.gameObject.SetActive(true);
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particle.Play(true);
            }
            Object.Destroy(instance, lifetime);
        }
    }
}

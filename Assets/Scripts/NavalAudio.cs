using System;
using UnityEngine;

namespace NavalStrike
{
    public class NavalAudio
    {
        public static void PlayAt(AudioClip clip, Vector3 point, float volume = 1f, float radius = 500f)
        {
            if (clip == null) return;
            var o = new GameObject("TEMP SPATIAL SOUND");
            o.transform.position = point;
            var a = o.AddComponent<AudioSource>();
            a.clip=clip; a.volume=volume; a.spatialBlend=.85f; a.maxDistance=radius; a.rolloffMode=AudioRolloffMode.Linear;
            a.Play();
            UnityEngine.Object.Destroy(o, clip.length + .2f);
        }
    }
}

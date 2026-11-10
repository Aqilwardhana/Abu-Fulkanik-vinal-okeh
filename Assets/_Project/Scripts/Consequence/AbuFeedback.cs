using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    public sealed class AbuFeedback : MonoBehaviour
    {
        public ParticleSystem dust;
        public ParticleSystem sparks;
        public AudioSource audioSource;
        public AudioClip cue;
        private float calmAt;
        public void Warn(bool electrical, bool reduced)
        {
            var effect = electrical ? sparks : dust;
            if (effect != null) effect.Emit(reduced ? 12 : 28);
            if (audioSource != null && cue != null) audioSource.PlayOneShot(cue, reduced ? .25f : .4f);
            calmAt = Time.time + 2.5f;
        }
        private void Update() { if (calmAt > 0 && Time.time >= calmAt) Calm(); }
        public void Calm()
        {
            calmAt = 0;
            if (dust != null) dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (sparks != null) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (audioSource != null) audioSource.Stop();
        }
    }
}

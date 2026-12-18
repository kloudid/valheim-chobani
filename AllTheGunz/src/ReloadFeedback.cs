using BepInEx.Logging;
using UnityEngine;

namespace AllTheGunz
{
    internal static class ReloadFeedback
    {
        // Normalized animation beats, independent of frame rate.
        private static readonly float[] Beats = { .25f, .64f, .795f };
        private static readonly AudioClip[] Clips = new AudioClip[3];
        private static AudioSource source;
        private static AudioClip brassPing;

        internal static void Initialize(ManualLogSource log)
        {
            if (Application.isBatchMode || source) return;
            try
            {
                Clips[0] = Click("ATG Soft", 1060f, .42f, .024f);
                Clips[1] = Click("ATG Clunk", 490f, .75f, .012f);
                Clips[2] = Click("ATG Snap", 1710f, .51f, .038f);
                var host = new GameObject("AllTheGunz Reload Audio");
                Object.DontDestroyOnLoad(host);
                source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                if (AudioMan.instance && AudioMan.instance.m_masterMixer)
                {
                    var groups = AudioMan.instance.m_masterMixer.FindMatchingGroups("SFX");
                    if (groups.Length > 0) source.outputAudioMixerGroup = groups[0];
                }
                log.LogInfo("Prepared three reload sound cues.");
                try { brassPing = Click("Ironwatch brass", 3130f, .26f, .015f); }
                catch (System.Exception e) { log.LogWarning("Brass audio unavailable: " + e.Message); }
            }
            catch (System.Exception error)
            {
                Dispose();
                log.LogWarning("Reload audio unavailable: " + error.Message);
            }
        }

        // Short original game sounds. Layer a filtered noise transient with two
        // damped tones and a quieter delayed tap. Generate only once at startup.
        private static AudioClip Click(string name, float pitch, float gain, float delay)
        {
            const int rate = 44100;
            var samples = new float[rate / 6];
            var random = new System.Random((int)pitch);
            for (int tap = 0; tap < 2; tap++)
            {
                int start = tap == 0 ? 0 : (int)(delay * rate);
                float last = 0f;
                for (int i = start; i < samples.Length; i++)
                {
                    float t = (i - start) / (float)rate;
                    float phase = 2f * Mathf.PI * pitch * t * (tap == 0 ? 1f : 1.37f);
                    float noise = (float)random.NextDouble() * 2f - 1f;
                    float transient = (noise - last) * .34f * Mathf.Exp(-170f * t);
                    last = noise;
                    float ring = .31f * Mathf.Sin(phase) * Mathf.Exp(-58f * t)
                        + .19f * Mathf.Sin(phase * 2.43f) * Mathf.Exp(-102f * t);
                    samples[i] += gain * (tap == 0 ? 1f : .5f) * (transient + ring)
                        * Mathf.Min(1f, t * 3000f);
                }
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            // Select the array overload explicitly for the .NET Framework compiler.
            var upload = typeof(AudioClip).GetMethod("SetData", new[] { typeof(float[]), typeof(int) });
            if (upload == null || !(bool)upload.Invoke(clip, new object[] { samples, 0 }))
            {
                Object.Destroy(clip);
                throw new System.InvalidOperationException(name);
            }
            return clip;
        }

        internal static void PlayCues(float progress, ref int next)
        {
            if (!source || next >= Beats.Length || progress < Beats[next]) return;
            // Skip stale beats after a long frame instead of playing them together.
            while (next + 1 < Beats.Length && progress >= Beats[next + 1]) next++;
            float volume = source.outputAudioMixerGroup ? 1f : Mathf.Clamp01(AudioMan.GetSFXVolume());
            source.PlayOneShot(Clips[next++], volume);
        }

        internal static void PlayBrass()
        {
            if (!source || !brassPing) return;
            float volume = source.outputAudioMixerGroup ? 1f : Mathf.Clamp01(AudioMan.GetSFXVolume());
            source.PlayOneShot(brassPing, volume * .42f);
        }

        internal static void Dispose()
        {
            if (brassPing) Object.Destroy(brassPing);
            if (source) Object.Destroy(source.gameObject);
            foreach (var clip in Clips) if (clip) Object.Destroy(clip);
        }
    }
}

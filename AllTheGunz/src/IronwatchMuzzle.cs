using UnityEngine;

namespace AllTheGunz
{
    // One emitter per equipped rifle. Smoke stays in world space as the muzzle moves.
    public sealed class IronwatchMuzzle : MonoBehaviour
    {
        private ParticleSystem particles;
        private Material material;
        private Texture2D stamp;
        private Light glow;
        private float until;

        private void Awake()
        {
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 2.2f;
            glow.color = new Color(1f, .55f, .19f);
            glow.shadows = LightShadows.None;
            glow.enabled = false;

            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            if (!shader) return;
            stamp = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            stamp.filterMode = FilterMode.Point;
            for (int y = 0; y < 8; ++y)
                for (int x = 0; x < 8; ++x)
                {
                    float r = new Vector2(x - 3.5f, y - 3.5f).magnitude;
                    stamp.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(4f - r)));
                }
            stamp.Apply();
            material = new Material(shader) { mainTexture = stamp };
            particles = gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var fade = particles.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            fade.enabled = true;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            particles.Play();
        }

        internal void Fire()
        {
            glow.enabled = true;
            glow.intensity = 2.4f;
            until = Time.time + .045f;
            if (!particles) return;
            var axis = transform.forward;
            var puff = new ParticleSystem.EmitParams {
                position = transform.position + axis * .045f, velocity = axis * 1.6f,
                startColor = new Color(1f, .64f, .16f), startSize = .145f, startLifetime = .055f
            };
            particles.Emit(puff, 1);
            puff.startColor = new Color(1f, .95f, .74f);
            puff.startSize = .08f;
            puff.velocity = axis * 3f;
            particles.Emit(puff, 1);
            puff.startColor = new Color(.64f, .61f, .55f, .18f);
            puff.startLifetime = .21f;
            puff.startSize = .12f;
            puff.velocity = Vector3.up * .65f + axis * .42f;
            particles.Emit(puff, 1);
        }

        private void Update()
        {
            if (glow.enabled && Time.time >= until) glow.enabled = false;
        }

        private void OnDestroy()
        {
            if (material) Destroy(material);
            if (stamp) Destroy(stamp);
        }
    }
}

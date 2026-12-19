using UnityEngine;

namespace AllTheGunz
{
    // Local cosmetic meshes. Sweep against scenery only so brass cannot
    // push characters, trigger damage, or spawn networked loot.
    public sealed class IronwatchBrass : MonoBehaviour
    {
        private const float Scale = .8775f;
        private const float Radius = .012f * Scale;
        private sealed class Shell
        {
            internal Transform model;
            internal Vector3 velocity, spin;
            internal float expires;
            internal int bounces;
        }

        private readonly Shell[] pool = new Shell[32];
        private readonly System.Random random = new System.Random();
        private int cursor, mask;
        private GameObject root;
        private Material brass;
        private Mesh casing;
        private float nextPing;
        private Vector3 port = new Vector3(.045f, .084f, .102f);
        private float radius = Radius;
        private bool pistol;

        // Only called on the pistol's own pool. Its mesh is created in Awake
        // and never shared across weapons. Short, straight-walled 9mm brass.
        internal void ConfigurePistol()
        {
            if (!root) return;
            root.name = "Pistol spent brass";
            pistol = true;
            if (brass.HasProperty("_Color")) brass.color = new Color(.86f, .62f, .26f);
            if (brass.HasProperty("_Glossiness")) brass.SetFloat("_Glossiness", .71f);
            port = new Vector3(.028f, .074f, .039f);
            radius = Radius * .88f;
            var vertices = casing.vertices;
            float[] lengths = { -.017f, -.014f, -.012f, .017f };
            for (int i = 0; i < vertices.Length; ++i)
            {
                float angle = i * Mathf.PI / 3f;
                float r = i / 6 == 1 ? .009f : .01056f;
                vertices[i] = new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, lengths[i / 6]);
            }
            casing.vertices = vertices;
            casing.RecalculateNormals();
            casing.RecalculateBounds();
        }

        private void Awake()
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Custom/Standard");
            if (!shader)
            {
                var original = GetComponentInChildren<MeshRenderer>(true);
                if (original && original.sharedMaterial) shader = original.sharedMaterial.shader;
            }
            if (!shader) { Debug.LogWarning("Ironwatch brass has no available shader"); return; }
            brass = new Material(shader) { name = "Ironwatch polished brass" };
            if (brass.HasProperty("_Color")) brass.color = new Color(.76f, .53f, .22f);
            if (brass.HasProperty("_Metallic")) brass.SetFloat("_Metallic", .78f);
            if (brass.HasProperty("_Glossiness")) brass.SetFloat("_Glossiness", .63f);
            if (brass.HasProperty("_EmissionColor"))
            {
                brass.EnableKeyword("_EMISSION");
                brass.SetColor("_EmissionColor", new Color(.156f, .068f, .009f));
            }
            casing = MakeCasing();
            mask = LayerMask.GetMask("terrain", "Default", "static_solid", "piece", "Default_small");
            root = new GameObject("Ironwatch spent brass");
            for (int i = 0; i < pool.Length; ++i)
            {
                var model = new GameObject("Casing");
                model.SetActive(false);
                model.transform.SetParent(root.transform, false);
                model.AddComponent<MeshFilter>().sharedMesh = casing;
                var renderer = model.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = brass;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                model.transform.localScale = Vector3.one * Scale;
                pool[i] = new Shell { model = model.transform };
            }
        }

        private float Range(float min, float max)
        {
            return Mathf.Lerp(min, max, (float)random.NextDouble());
        }

        internal void Eject(Vector3 motion)
        {
            if (!root) return;
            var shell = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            shell.model.SetPositionAndRotation(transform.TransformPoint(port),
                transform.rotation * Quaternion.Euler(0f, Range(15f, 65f), 0f));
            shell.velocity = motion + transform.right * Range(1.8f, 2.6f)
                + Vector3.up * Range(2.1f, 2.85f) - transform.forward * Range(.18f, .72f);
            shell.spin = new Vector3(Range(520, 940), Range(-800, 800), Range(620, 1100));
            if (pistol)
            {
                shell.velocity += Vector3.up * Range(.18f, .34f);
                shell.spin.z *= Range(0f, 1f) < .5f ? -1f : 1f;
            }
            shell.bounces = 0;
            shell.expires = Time.time + 3f;
            shell.model.gameObject.SetActive(true);
        }

        private void FixedUpdate()
        {
            if (!root) return;
            float dt = Time.fixedDeltaTime;
            foreach (var shell in pool)
            {
                var model = shell.model;
                if (!model.gameObject.activeSelf) continue;
                if (Time.time >= shell.expires) { model.gameObject.SetActive(false); continue; }
                if (shell.bounces >= 3) continue;
                shell.velocity += Physics.gravity * dt;
                Vector3 step = shell.velocity * dt;
                model.Rotate(shell.spin * dt, Space.World);
                RaycastHit hit;
                if (!Physics.SphereCast(model.position, radius, step.normalized, out hit,
                    step.magnitude, mask, QueryTriggerInteraction.Ignore))
                {
                    model.position += step;
                    continue;
                }
                model.position = hit.point + hit.normal * (radius + .001f);
                if (shell.bounces == 0 && Time.time >= nextPing)
                {
                    ReloadFeedback.PlayBrass();
                    nextPing = Time.time + .13f;
                }
                shell.velocity = Vector3.Reflect(shell.velocity, hit.normal) * .38f;
                shell.spin *= .45f;
                if (++shell.bounces >= 3 || shell.velocity.sqrMagnitude < .08f)
                {
                    shell.bounces = 3;
                    model.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal)
                        * Quaternion.Euler(0f, Range(0, 360), 0f);
                }
            }
        }

        private void OnDisable()
        {
            if (!root) return;
            foreach (var shell in pool) shell.model.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (root) Destroy(root);
            if (brass) Destroy(brass);
            if (casing) Destroy(casing);
        }

        // Slightly oversized, six-sided brass with a tapered neck.
        private static Mesh MakeCasing()
        {
            float[] radii = { .012f, .012f, .008f, .008f };
            float[] lengths = { -.035f, .018f, .026f, .035f };
            var vertices = new Vector3[24];
            var indices = new System.Collections.Generic.List<int>();
            for (int ring = 0; ring < 4; ring++)
            {
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3f;
                    int a = ring * 6 + i, b = ring * 6 + (i + 1) % 6;
                    vertices[a] = new Vector3(Mathf.Cos(angle) * radii[ring],
                        Mathf.Sin(angle) * radii[ring], lengths[ring]);
                    if (ring < 3) indices.AddRange(new[] { a, b, a + 6, b, b + 6, a + 6 });
                }
            }
            for (int i = 1; i < 5; i++) indices.AddRange(new[] { 0, i + 1, i });
            var mesh = new Mesh { name = "Spent brass", vertices = vertices, triangles = indices.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

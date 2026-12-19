using System.IO;
using UnityEngine;

namespace AllTheGunz
{
    // The editor-free build stores vertex streams and PNGs as binary TextAssets.
    // Group by material within each moving part. Coordinates share the model origin.
    internal static class BundledModel
    {
        // Bind the byte[] overload explicitly. Unity 6 also exposes Span overloads
        // which the Windows .NET Framework compiler cannot resolve.
        internal static readonly System.Func<Texture2D, byte[], bool> Decode =
            (System.Func<Texture2D, byte[], bool>)System.Delegate.CreateDelegate(
                typeof(System.Func<Texture2D, byte[], bool>),
                typeof(ImageConversion).GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]) }));
        internal static GameObject Create(TextAsset asset, Transform parent, string name)
        {
            var model = new GameObject(name);
            model.SetActive(false);
            model.transform.SetParent(parent, false);
            try
            {
                using (var reader = new BinaryReader(new MemoryStream(asset.bytes)))
                {
                    if (reader.ReadUInt32() != 0x31475441) throw new InvalidDataException(name);
                    int count = reader.ReadInt32();
                    if (count < 1 || count > 32) throw new InvalidDataException(name);
                    var shader = Shader.Find("Standard") ?? Shader.Find("Custom/Standard");
                    if (!shader)
                    {
                        var original = parent.GetComponentInChildren<MeshRenderer>(true);
                        if (original && original.sharedMaterial) shader = original.sharedMaterial.shader;
                    }
                    if (!shader) throw new InvalidDataException("No supported material shader");
                    for (int group = 0; group < count; group++)
                        ReadGroup(reader, model.transform, shader);
                    if (reader.BaseStream.Position != reader.BaseStream.Length)
                        throw new InvalidDataException("Unexpected mesh data");
                }
                if (name == "Pistol9mmModel" || name == "Ironwatch")
                {
                    var marker = new GameObject("Muzzle").transform;
                    marker.SetParent(model.transform, false);
                    marker.localPosition = name == "Ironwatch" ? new Vector3(0, .0786f, .568f) : new Vector3(0, .073f, .18f);
                }
                if (name == "Pistol9mmModel") AddMagazineBody(model.transform);
                return model;
            }
            catch
            {
                Object.Destroy(model);
                throw;
            }
        }

        // The packed 9mm mesh includes only the beveled baseplate. Extend a
        // copy in grip space, preserving its UVs and the original gold trim.
        private static void AddMagazineBody(Transform model)
        {
            var mag = model.Find("Magazine");
            var iron = model.Find("StormIron");
            if (!mag || !iron) return;
            var plate = mag.GetComponentInChildren<MeshFilter>(true);
            if (!plate) return;
            var mesh = Object.Instantiate(plate.sharedMesh);
            var vertices = mesh.vertices;
            var centre = mesh.bounds.center;
            var axis = Quaternion.Euler(14f, 0f, 0f);
            var inverse = Quaternion.Inverse(axis);
            var faces = new System.Collections.Generic.List<int>();
            var edges = new System.Collections.Generic.List<int>();
            // Classify the original bevels before stretching the plate into a tube.
            for (int i = 0; i < vertices.Length; i += 3)
            {
                var normal = inverse * Vector3.Cross(vertices[i + 1] - vertices[i],
                    vertices[i + 2] - vertices[i]).normalized;
                var indices = Mathf.Abs(normal.x) > .99f || Mathf.Abs(normal.y) > .99f ||
                    Mathf.Abs(normal.z) > .99f ? faces : edges;
                indices.Add(i);
                indices.Add(i + 1);
                indices.Add(i + 2);
            }
            // Grow the 78 mm body by 15% from its bottom edge, leaving the plate fixed.
            for (int i = 0; i < vertices.Length; ++i)
            {
                var local = inverse * (vertices[i] - centre);
                vertices[i] = centre + axis * (Vector3.Scale(local, new Vector3(.68f, 6.9f, .65f))
                    + Vector3.up * .04985f);
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var body = new GameObject("MagazineBody");
            body.transform.SetParent(mag, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = body.AddComponent<MeshRenderer>();
            var gunmetal = iron.GetComponent<MeshRenderer>().sharedMaterial;
            var steel = model.Find("FrostSteel");
            if (steel && edges.Count > 0 && faces.Count > 0)
            {
                mesh.subMeshCount = 2;
                mesh.SetTriangles(faces.ToArray(), 0);
                mesh.SetTriangles(edges.ToArray(), 1);
                renderer.sharedMaterials = new[] { gunmetal, steel.GetComponent<MeshRenderer>().sharedMaterial };
            }
            else renderer.sharedMaterial = gunmetal;
        }

        private static void ReadGroup(BinaryReader reader, Transform parent, Shader shader)
        {
            var id = reader.ReadString();
            int split = id.IndexOf(':');
            if (split > 0)
            {
                var group = id.Substring(0, split);
                var anchor = parent.Find(group);
                if (!anchor)
                {
                    anchor = new GameObject(group).transform;
                    anchor.SetParent(parent, false);
                }
                parent = anchor;
                id = id.Substring(split + 1);
            }
            int length = reader.ReadInt32();
            if (length < 1 || length > 1048576) throw new InvalidDataException(id);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!Decode(texture, reader.ReadBytes(length))) throw new InvalidDataException(id);
            texture.name = id;
            texture.filterMode = FilterMode.Point;
            int count = reader.ReadInt32();
            if (count <= 0 || count > 65535 || count % 3 != 0) throw new InvalidDataException(id);
            var vertices = new Vector3[count];
            var uv = new Vector2[count];
            var triangles = new int[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                triangles[i] = i;
            }
            var mesh = new Mesh { name = id, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var material = new Material(shader) { name = id, mainTexture = texture };
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", id == "Oxblood" || id == "Leather" ? .05f : .68f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .52f);
            if (id == "Weave" || id == "Seal" || id == "Webbing")
            {
                if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", .04f);
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .23f);
            }
            if (id == "Tint" && material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", .85f);
            if (id == "Rune" && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(.06f, 1.6f, 2f));
            }
            var part = new GameObject(id);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}

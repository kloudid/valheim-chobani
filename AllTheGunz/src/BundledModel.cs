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
                return model;
            }
            catch
            {
                Object.Destroy(model);
                throw;
            }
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
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", id == "Oxblood" ? .05f : .68f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .52f);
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

using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Entry point for both the editor menu and -executeMethod.
public static class BuildAllTheGunz
{
    const string Root = "Assets/AllTheGunz/";
    const string Generated = Root + "Generated/";
    const string Source = Generated + "Source/";
    const string Bundle = "allthegunz";
    static readonly string[] Armor = {"NightguardHelmet", "NightguardChest", "NightguardLegs"};
    static readonly string[] Models = {"Pistol9mmModel", "Ammo9mmModel", "Ironwatch", "Ammo556Model", "Nightguard", "NightguardPouch"};

    [MenuItem("Tools/AllTheGunz/Build Windows bundle")]
    public static void Build()
    {
        Directory.SetCurrentDirectory(Path.GetDirectoryName(Application.dataPath));
        Directory.CreateDirectory(Source);
        foreach (string model in Models) Sync(model + ".fbx");
        foreach (string id in new[] {"Graphite", "Rubber", "Steel", "Iron", "SmokeGlass", "Leather", "Bronze"})
            Sync(id + ".png");
        foreach (string id in new[] {"Amber", "FrostSteel", "Oxblood", "Rune", "StormIron"})
            Sync(id + ".png");
        foreach (string id in new[] {"BluedIron", "Coal", "Heartwood", "Ivory", "Lichen", "Nickel", "OldGold", "Vermilion"})
            Sync(id + ".png");
        var paths = new List<string>();
        // Keep the same joint names, axes and open glove grips in both builders.
        foreach (string name in Armor)
        {
            string src = "../bin/mesh/" + name + ".bytes";
            if (!File.Exists(src)) throw new FileNotFoundException("Run Art/export_meshes.py in Blender first", src);
            File.Copy(src, Root + name + ".bytes", true);
            paths.Add(Root + name + ".bytes");
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string name in Models)
        {
            string path = Root + name + ".prefab";
            // A hand-authored prefab overrides the generated model.
            if (!File.Exists(path)) path = MakePrefab(name);
            paths.Add(path);
        }
        foreach (string file in new[] {"MuzzleFlash9mm.prefab", "Gunshot9mm.wav"})
            if (File.Exists(Root + file)) paths.Add(Root + file);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Bundles");
        var build = new AssetBundleBuild { assetBundleName = Bundle, assetNames = paths.ToArray() };
        if (!BuildPipeline.BuildAssetBundles("Bundles", new[] {build},
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
            BuildTarget.StandaloneWindows64))
            throw new System.Exception("AssetBundle build failed");

        // Exercise the same short names that Visuals.Attach uses before publishing.
        string output = Path.GetFullPath("Bundles/" + Bundle);
        var bundle = AssetBundle.LoadFromFile(output);
        if (!bundle) throw new InvalidDataException(output);
        try
        {
            foreach (string name in Armor)
                if (!bundle.LoadAsset<TextAsset>(Root.ToLowerInvariant() + name.ToLowerInvariant() + ".bytes"))
                    throw new InvalidDataException("Missing armor data for " + name);
            foreach (string name in Models)
            {
                var prefab = bundle.LoadAsset<GameObject>(name);
                if (!prefab || !prefab.GetComponentInChildren<Renderer>(true))
                    throw new InvalidDataException("Missing model or renderer: " + name);
                if (name == "Pistol9mmModel" && !prefab.transform.Find("Muzzle"))
                    throw new InvalidDataException("Pistol9mmModel requires a direct Muzzle child.");
                foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (!material || !material.shader || material.shader.name == "Hidden/InternalErrorShader")
                            throw new InvalidDataException("Invalid material on " + renderer.name);
            }
        }
        finally { bundle.Unload(true); }
        Directory.CreateDirectory("../bin");
        File.Copy(output, "../bin/" + Bundle, true);
        Debug.Log("AllTheGunz bundle validated and published");
    }

    static void Sync(string file)
    {
        string src = Path.Combine("../Art", file);
        if (!File.Exists(src)) src = Path.Combine("../Art/Carbines", file);
        if (!File.Exists(src)) src = Path.Combine("../Art/Shields", file);
        string dst = Source + file;
        if (!File.Exists(src)) throw new FileNotFoundException(src);
        if (!File.Exists(dst) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(src), File.ReadAllBytes(dst)))
            File.Copy(src, dst, true);
    }

    static string MakePrefab(string name)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source + name + ".fbx");
        if (!model) throw new FileNotFoundException(name + ".fbx");
        var instance = Object.Instantiate(model);
        instance.name = name;
        string path = Generated + name + ".prefab";
        try
        {
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.sharedMaterial) throw new InvalidDataException(renderer.name + " has no material");
                string id = renderer.sharedMaterial.name;
                var texturePath = Source + id + ".png";
                string matPath = Generated + id + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!material)
                {
                    material = new Material(Shader.Find("Standard"));
                    AssetDatabase.CreateAsset(material, matPath);
                }
                material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (!material.mainTexture) throw new InvalidDataException(texturePath);
                material.SetFloat("_Metallic", id == "Oxblood" || id == "Leather" ? .05f : .68f);
                material.SetFloat("_Glossiness", .52f);
                if (id == "Rune")
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", new Color(.06f, 1.6f, 2f));
                }
                EditorUtility.SetDirty(material);
                renderer.sharedMaterial = material;
            }
            if (name == "Pistol9mmModel")
            {
                var muzzle = new GameObject("Muzzle").transform;
                muzzle.SetParent(instance.transform, false);
                muzzle.localPosition = new Vector3(0, .073f, .18f);
                var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Root + "Pistol9mm.controller");
                if (controller)
                {
                    var animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
                    animator.runtimeAnimatorController = controller;
                }
            }
            if (!PrefabUtility.SaveAsPrefabAsset(instance, path)) throw new IOException(path);
            return path;
        }
        finally { Object.DestroyImmediate(instance); }
    }
}

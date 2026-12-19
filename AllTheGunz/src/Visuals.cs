using System.IO;
using BepInEx.Logging;
using Jotunn.Utils;
using UnityEngine;

namespace AllTheGunz
{
    internal static class Visuals
    {
        private static AssetBundle bundle;
        private static ManualLogSource logger;
        private static AudioClip shot;
        private static GameObject flash;
        internal static Material StrapLeather { get; private set; }

        internal static void Load(string dll, ManualLogSource log)
        {
            logger = log;
            var path = Path.Combine(Path.GetDirectoryName(dll), "allthegunz");
            if (!File.Exists(path)) { log.LogInfo("Using vanilla visuals."); return; }
            try
            {
                bundle = AssetUtils.LoadAssetBundle(path);
                if (!bundle) { log.LogWarning("Cannot load allthegunz bundle."); return; }
                shot = bundle.LoadAsset<AudioClip>("Gunshot9mm");
                flash = bundle.LoadAsset<GameObject>("MuzzleFlash9mm");
            }
            catch (System.Exception error) { log.LogWarning(error); bundle = null; }
        }

        // Embed the icons so they also work when the optional model bundle is missing.
        internal static void SetIcon(ItemDrop.ItemData.SharedData item, string name)
        {
            using (var stream = typeof(Plugin).Assembly.GetManifestResourceStream(name + ".png"))
            {
                if (stream == null) { logger.LogWarning("Missing icon for " + name); return; }
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                using (var reader = new BinaryReader(stream))
                {
                    if (!BundledModel.Decode(texture, reader.ReadBytes((int)stream.Length)))
                    {
                        Object.Destroy(texture);
                        logger.LogWarning("Could not decode icon for " + name);
                        return;
                    }
                }
                texture.name = name + "Icon";
                texture.wrapMode = TextureWrapMode.Clamp;
                var icon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
                icon.name = texture.name;
                item.m_icons = new[] { icon };
                logger.LogInfo("Assigned inventory icon " + icon.name);
            }
        }

        internal static GameObject LoadArmor(GameObject prefab, string id)
        {
            try
            {
                var data = bundle ? bundle.LoadAsset<TextAsset>("assets/allthegunz/" +
                    id.ToLowerInvariant() + ".bytes") : null;
                if (data)
                {
                    var model = BundledModel.Create(data, prefab.transform, id);
                    logger.LogInfo("Loaded " + id + " with " + model.transform.childCount + " armor sections.");
                    return model;
                }
            }
            catch (System.Exception error) { logger.LogWarning(error); }
            logger.LogWarning("Missing model for " + id + ". Using iron armor visuals.");
            return null;
        }

        internal static void Attach(GameObject prefab, string name)
        {
            if (!bundle) return;
            var parent = prefab.transform.Find("attach");
            // Some ammo prefabs have only a world model, with no equippable hierarchy.
            if (!parent && name.StartsWith("Ammo")) parent = prefab.transform;
            if (!parent) { logger.LogWarning("Missing attach point for " + name); return; }
            try
            {
                var originals = parent.GetComponentsInChildren<Renderer>(true);
                var data = bundle.LoadAsset<TextAsset>("assets/allthegunz/" + name.ToLowerInvariant() + ".bytes");
                GameObject instance;
                if (data) instance = BundledModel.Create(data, parent, name);
                else
                {
                    var model = bundle.LoadAsset<GameObject>(name);
                    if (!model || !model.GetComponentInChildren<Renderer>(true))
                        throw new InvalidDataException("Missing model " + name);
                    instance = Object.Instantiate(model, parent, false);
                }
                instance.name = name;
                if (name == "Nightguard")
                {
                    // The authored front points towards -Z. Keep the grip to the
                    // right of the forearm strap when seen by the wielder.
                    instance.transform.localScale = new Vector3(1f, 1f, -1f);
                    instance.AddComponent<NightguardPose>();
                }
                if (name == "Ironwatch") instance.AddComponent<IronwatchPose>();
                if (name == "Pistol9mmModel")
                {
                    // Keep the accessory inactive on pickups and ordinary pistols.
                    try
                    {
                        var pouchData = bundle.LoadAsset<TextAsset>("assets/allthegunz/nightguardpouch.bytes");
                        var pouch = pouchData ? BundledModel.Create(pouchData, instance.transform, "NightguardPouch")
                            : bundle.LoadAsset<GameObject>("NightguardPouch");
                        if (pouch)
                        {
                            if (!pouchData) pouch = Object.Instantiate(pouch, instance.transform, false);
                            pouch.name = "NightguardPouch";
                            pouch.SetActive(false);
                            // Share the existing pixel leather with the stowed shield.
                            var leather = pouch.transform.Find("Waist/Leather");
                            var belt = leather ? leather.GetComponent<MeshRenderer>() : null;
                            if (belt) StrapLeather = belt.sharedMaterial;
                            logger.LogInfo("Loaded Nightguard belt pouch.");
                        }
                    }
                    catch (System.Exception error) { logger.LogWarning(error); }
                    // AttachItem takes the first matching child. Give back carry its
                    // own inactive root before "attach", even on Arbalest variants
                    // with a separate vanilla back mesh. Only the equipped clone
                    // is activated by Valheim, never the pickup.
                    var inherited = prefab.transform.Find("attach_back");
                    if (inherited)
                    {
                        inherited.gameObject.SetActive(false);
                        inherited.name = "UnusedArbalestBack";
                    }
                    var carry = Object.Instantiate(instance, prefab.transform, false);
                    carry.name = "attach_back";
                    carry.SetActive(false);
                    carry.transform.SetAsFirstSibling();
                    carry.AddComponent<PistolPose>().Stowed = true;
                    instance.AddComponent<PistolPose>();
                    if (instance.transform.Find("Magazine") && instance.transform.Find("Slide"))
                        logger.LogInfo("Loaded articulated pistol model for reload animation.");
                }
                instance.SetActive(true);
                foreach (var renderer in originals) renderer.enabled = false;
                logger.LogInfo("Attached " + name);
            }
            catch (System.Exception error) { logger.LogWarning(error); }
        }

        internal static void Play(Humanoid owner, bool firing)
        {
            if (!bundle) return;
            if (Magazine.IsRifle(owner.GetCurrentWeapon()))
            {
                var gear = owner.GetVisEquipment();
                if (!gear || !gear.m_rightHand) return;
                var rifle = gear.m_rightHand.GetComponentInChildren<IronwatchPose>();
                if (rifle) rifle.Play(firing);
                return;
            }
            var equipment = owner.GetVisEquipment();
            if (!equipment || !equipment.m_rightHand) return;
            var pose = equipment.m_rightHand.GetComponentInChildren<PistolPose>();
            if (pose)
            {
                if (firing) pose.Fire();
                else pose.BeginReload();
            }
            foreach (var node in equipment.m_rightHand.GetComponentsInChildren<Transform>())
            {
                if (node.name != "Pistol9mmModel") continue;
                var animator = node.GetComponent<Animator>();
                if (animator && animator.runtimeAnimatorController)
                    animator.SetTrigger(firing ? "Fire" : "Reload");
                if (!firing) return;
                if (!pose) PistolEffects(node.Find("Muzzle") ?? node, null);
                return;
            }
        }

        internal static void PistolEffects(Transform muzzle, IronwatchMuzzle fallback)
        {
            if (shot) AudioSource.PlayClipAtPoint(shot, muzzle.position);
            if (flash) Object.Destroy(Object.Instantiate(flash, muzzle.position, muzzle.rotation), 1f);
            else if (fallback) fallback.Fire();
        }
    }
}

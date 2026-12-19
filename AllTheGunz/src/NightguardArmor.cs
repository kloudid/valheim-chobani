using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using Data = ItemDrop.ItemData;

namespace AllTheGunz
{
    internal static class NightguardArmor
    {
        internal static void Register()
        {
            Add("NightguardHelmet", "Nightguard helmet", "Smoked visor and a riveted graphite shell.",
                "HelmetIron", Data.ItemType.Helmet, 8, 3);
            Add("NightguardChest", "Nightguard chest armor", "Segmented riot plates with reinforced shoulders and bracers.",
                "ArmorIronChest", Data.ItemType.Chest, 14, 6);
            Add("NightguardLegs", "Nightguard leg armor", "Strapped thigh guards, articulated knees and steel-toed boots.",
                "ArmorIronLegs", Data.ItemType.Legs, 12, 5);
        }

        private static void Add(string id, string name, string description, string source,
            Data.ItemType slot, int iron, int leather)
        {
            var item = new CustomItem(id, source, new ItemConfig {
                Name = name, Description = description, CraftingStation = "forge", MinStationLevel = 2,
                Amount = 1, Requirements = new[] { new RequirementConfig("Iron", iron),
                    new RequirementConfig("LeatherScraps", leather), new RequirementConfig("Coal", 2) }
            });
            var prefab = item.ItemPrefab;
            var data = item.ItemDrop.m_itemData.m_shared;
            data.m_itemType = slot;
            data.m_maxQuality = 1;
            data.m_armor = 18f;
            data.m_armorPerLevel = 0f;
            data.m_movementModifier = slot == Data.ItemType.Helmet ? 0f : -.04f;
            data.m_maxDurability = 1500f;
            data.m_useDurability = true;
            if (slot == Data.ItemType.Helmet)
                data.m_helmetHideHair = data.m_helmetHideBeard = Data.HelmetHairType.Hidden;
            item.ItemDrop.m_itemData.m_durability = data.m_maxDurability;
            Visuals.SetIcon(data, id);
            var model = Visuals.LoadArmor(prefab, id);
            if (model)
            {
                if (slot != Data.ItemType.Helmet && data.m_armorMaterial)
                    NightguardUndersuit.Apply(data);
                Fit(prefab.transform, model.transform, slot);
            }
            VerifyPickup(prefab, id);
            if (!ItemManager.Instance.AddItem(item))
                throw new System.InvalidOperationException("Could not register " + id);
        }

        // The armour FBX has a shared floor origin. Keep that assembled shape
        // for the pickup and give VisEquipment separate rigid bone attachments.
        private static void Fit(Transform prefab, Transform model, Data.ItemType slot)
        {
            bool head = slot == Data.ItemType.Helmet;
            bool chest = slot == Data.ItemType.Chest;
            // The iron helmet's attach/collider and the other two dropmodel
            // boxes belong to the pickup rigidbody. Hide only the artwork.
            var drop = prefab.Find(head ? "attach" : "dropmodel");
            foreach (var renderer in drop.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            drop.gameObject.SetActive(true);
            if (head)
            {
                // Helmet_attach is centred at the eyes. Keep the lower rim
                // clear of the stock as the head inclines during aiming.
                model.SetParent(drop, false);
                model.localPosition = Vector3.zero;
                var shell = model.Find("Head");
                shell.localScale = new Vector3(.98f, .96f, 1.02f);
                shell.localPosition = new Vector3(0f, -1.75f * .96f, -.025f);
            }
            else
            {
                // Keep the unused skinned clothing out of AttachArmor.
                var skin = prefab.Find("attach_skin");
                if (skin) skin.name = "UnusedIronSkin";
                foreach (Transform part in model) Mount(prefab, part);
                model.name = "Nightguard pickup";
                // Lay the pickup face up in the original horizontal box.
                // Only the dropped copy moves. Bone mounts stay on the prefab.
                var box = drop.GetComponent<BoxCollider>();
                model.SetParent(drop, false);
                model.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                model.localScale = Vector3.one * .58f;
                model.localPosition = box.center + Vector3.forward * ((chest ? 1.205f : .52f) * .58f);
                box.size = new Vector3(box.size.x, .23f, box.size.z);
            }
            model.gameObject.SetActive(true);
        }

        private static void VerifyPickup(GameObject prefab, string id)
        {
            // Jötunn stores templates beneath an inactive parent, so check
            // activeSelf along the path that will actually be spawned.
            var body = prefab.GetComponent<Rigidbody>();
            foreach (var collider in prefab.GetComponentsInChildren<Collider>(true))
            {
                if (!body || !collider.enabled || collider.isTrigger) continue;
                var node = collider.transform;
                while (node != prefab.transform && node.gameObject.activeSelf) node = node.parent;
                if (node != prefab.transform) continue;
                Debug.Log("[AllTheGunz] " + id + " pickup ready: " +
                    collider.GetType().Name + " on " + collider.name);
                return;
            }
            throw new System.InvalidOperationException(id + " has no active solid pickup collider");
        }

        // Convert the model's relaxed stance to the Valheim player bind pose.
        // Offsets live on children because the engine zeros each attach_* root.
        private static void Mount(Transform prefab, Transform part)
        {
            string bone = part.name == "Spine" ? "Spine2" : part.name;
            var root = new GameObject("attach_" + bone);
            root.SetActive(false);
            root.transform.SetParent(prefab, false);
            if (bone == "Spine2" || bone == "Hips")
                root.AddComponent<NightguardFit>().Chest = bone == "Spine2";
            var plate = Object.Instantiate(part, root.transform, false);
            plate.name = bone + " plate";
            float s = bone.StartsWith("Left") ? -1f : 1f;
            var scale = Vector3.one;
            var rotation = Quaternion.identity;
            var offset = Vector3.zero;
            Vector3 pivot;
            if (bone == "Spine2")
            {
                pivot = new Vector3(0f, 1.387f, 0f);
                scale = new Vector3(1.07f, 1.038f, 1.10f);
                offset = Vector3.forward * .018f;
            }
            else if (bone == "Hips")
            {
                pivot = new Vector3(0f, .91f, 0f);
                scale = new Vector3(1.035f, 1.045f, 1.075f);
            }
            else if (bone.EndsWith("ForeArm"))
            {
                pivot = new Vector3(s * .34f, 1.195f, 0f);
                rotation = Align(new Quaternion(-s*.6777f,-.1939f,.6802f,-s*.2012f),
                    new Vector3(s*.06f,-.265f,.07f), new Vector3(s*.1395f,-.2194f,.0023f));
                scale = new Vector3(1.075f,.946f,1.065f);
            }
            else if (bone.EndsWith("Arm"))
            {
                pivot = new Vector3(s*.245f, 1.49f, 0f);
                scale = new Vector3(1.08f, 1.025f, 1.09f);
                rotation = Align(new Quaternion(-s*.6783f,-.192f,.6824f,-s*.1935f),
                    new Vector3(s*.09f,-.305f,0f), new Vector3(s*.1668f,-.2707f,0f));
            }
            else if (bone.EndsWith("Hand"))
            {
                // Local +Y follows the fingers and +Z faces into the palm.
                pivot = new Vector3(s*.45f,.88f,.08f);
                rotation = Quaternion.LookRotation(Vector3.left * s, Vector3.down);
                offset = new Vector3(0f,.055f,-.039f);
                scale = new Vector3(.73f,.94f,.88f);
            }
            else if (bone.EndsWith("UpLeg"))
            {
                pivot = new Vector3(s*.102f,.955f,0f);
                scale = new Vector3(1.05f,1.066f,1.13f);
                offset = new Vector3(s*.007f,0f,.012f);
                rotation = Align(new Quaternion(-s*.0003f,-.0336f,.9994f,-s*.0078f),
                    new Vector3(s*.037f,-.464f,0f), new Vector3(s*.007f,-.4491f,-.0303f));
            }
            else if (bone.EndsWith("Leg"))
            {
                pivot = new Vector3(s*.14f,.52f,0f);
                scale = new Vector3(1.075f,1.11f,1.12f);
                offset = new Vector3(0f,0f,.009f);
                rotation = Align(new Quaternion(-s*.0001f,-.0378f,.9993f,-s*.0044f),
                    Vector3.down, new Vector3(s*.004f,-.4452f,-.0337f));
            }
            else if (bone.EndsWith("Foot"))
            {
                // Centre the sole under the foot and extend the toe box.
                // Preserve ankle height while adding tread below the foot.
                pivot = new Vector3(s*.14f,.125f,-.026f);
                scale = new Vector3(1.09f,1.09f,1.16f);
                var rest = s < 0f ? new Quaternion(.0339f,.4514f,.8916f,-.0154f)
                                  : new Quaternion(-.0341f,.4517f,.8914f,.0152f);
                rotation = Quaternion.Inverse(rest.normalized);
                ReinforceSole(plate, s);
            }
            else throw new System.IO.InvalidDataException("Unknown armor joint " + bone);
            plate.localRotation = rotation;
            plate.localScale = scale;
            plate.localPosition = offset - rotation * Vector3.Scale(scale, pivot);
        }

        private static void ReinforceSole(Transform plate, float side)
        {
            // Modify only the equipped rubber footbed. Pickup and inventory
            // meshes keep their original proportions. MeshFilter.mesh makes
            // one private copy per prefab foot, shared by equipped instances.
            var rubber = plate.Find("Seal");
            if (!rubber) return;
            var mesh = rubber.GetComponent<MeshFilter>().mesh;
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; ++i)
            {
                var p = vertices[i];
                if (p.y > .081f) continue;
                // Broaden the tapered front corners to cover the outer toes.
                float width = p.x - side * .14f;
                if (p.z > .16f && Mathf.Abs(width) > .001f)
                    p.x += Mathf.Sign(width) * .023f;
                if (p.y > .035f && p.y < .045f) p.y += .009f;
                vertices[i] = p;
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static Quaternion Align(Quaternion rest, Vector3 from, Vector3 to)
        {
            return Quaternion.Inverse(rest.normalized) * Quaternion.FromToRotation(from, to);
        }
    }
}

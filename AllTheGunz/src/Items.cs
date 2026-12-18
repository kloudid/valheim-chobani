using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using Data = ItemDrop.ItemData;

namespace AllTheGunz
{
    internal static class Items
    {
        internal const string Caliber = "AllTheGunz_9mm";
        internal static Sprite RoundIcon;

        internal static void Register()
        {
            var ammo = new CustomItem("Ammo9mm", "BoltIron", new ItemConfig {
                Name = "9mm rounds", Description = "A stack of 9mm rounds.",
                CraftingStation = "forge", MinStationLevel = 1, Amount = 30,
                Requirements = new[] { new RequirementConfig("Iron", 1), new RequirementConfig("Coal", 2) }
            });
            var pistol = new CustomItem("Pistol9mm", "CrossbowArbalest", new ItemConfig {
                Name = "9mm pistol", Description = "Hold right-click to aim. Left-click to fire. Reload with "
                    + Plugin.Reload.Value + " after 15 shots.",
                CraftingStation = "forge", MinStationLevel = 1, Amount = 1,
                Requirements = new[] { new RequirementConfig("Iron", 8), new RequirementConfig("FineWood", 4),
                    new RequirementConfig("LeatherScraps", 2) }
            });

            var round = ammo.ItemDrop.m_itemData.m_shared;
            var gun = pistol.ItemDrop.m_itemData.m_shared;
            // Resolve the vanilla projectile through the cloned items to avoid a hardcoded FX name.
            var source = round.m_attack.m_attackProjectile ?? gun.m_attack.m_attackProjectile;
            if (!source) throw new System.InvalidOperationException("No bolt projectile found.");
            var bullet = PrefabManager.Instance.CreateClonedPrefab("ATG_Projectile9mm", source);
            bullet.GetComponent<Projectile>().m_gravity = 0.35f;
            foreach (var mesh in bullet.GetComponentsInChildren<MeshRenderer>(true))
                mesh.enabled = false;
            PrefabManager.Instance.AddPrefab(new CustomPrefab(bullet, false));

            round.m_itemType = Data.ItemType.Ammo;
            round.m_ammoType = gun.m_ammoType = Caliber;
            round.m_maxStackSize = 100;
            round.m_weight = 0.02f;
            round.m_damages = new HitData.DamageTypes { m_pierce = 12 };
            // Ammo velocity and spread are added to the weapon's values.
            round.m_attack = new Attack { m_attackProjectile = bullet, m_projectileVel = 0,
                m_projectileVelMin = 0, m_projectileAccuracy = 0, m_projectileAccuracyMin = 0 };

            // The slot and animation state are independent of the projectile attack.
            gun.m_itemType = Data.ItemType.OneHandedWeapon;
            gun.m_animationState = Data.AnimationState.OneHanded;
            gun.m_weight = 1.5f;
            gun.m_maxQuality = 1;
            gun.m_damages = new HitData.DamageTypes { m_pierce = 28 };
            gun.m_damagesPerLevel = new HitData.DamageTypes();
            gun.m_useDurability = true;
            gun.m_maxDurability = pistol.ItemDrop.m_itemData.m_durability = 300;
            gun.m_useDurabilityDrain = 1f;
            gun.m_secondaryAttack = new Attack();
            var attack = gun.m_attack = gun.m_attack.Clone();
            attack.m_attackType = Attack.AttackType.Projectile;
            attack.m_attackProjectile = bullet;
            attack.m_requiresReload = attack.m_bowDraw = attack.m_loopingAttack = false;
            attack.m_projectiles = attack.m_projectileBursts = 1;
            attack.m_attackStamina = 3;
            // Only reduce the shooter's displacement. Target impact is independent.
            attack.m_recoilPushback *= .2f;
            attack.m_launchAngle = 0;
            attack.m_projectileVel = attack.m_projectileVelMin = 160;
            attack.m_projectileAccuracy = attack.m_projectileAccuracyMin = 0.5f;

            Visuals.SetIcon(gun, "Pistol9mm");
            Visuals.SetIcon(round, "Ammo9mm");
            RoundIcon = ammo.ItemDrop.m_itemData.GetIcon();
            Visuals.Attach(pistol.ItemPrefab, "Pistol9mmModel");
            Visuals.Attach(ammo.ItemPrefab, "Ammo9mmModel");
            if (!ItemManager.Instance.AddItem(ammo) || !ItemManager.Instance.AddItem(pistol))
                throw new System.InvalidOperationException("Item name conflict or invalid item.");
        }
    }
}

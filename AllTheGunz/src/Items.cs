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
        internal const string RifleCaliber = "AllTheGunz_556";
        internal static Sprite RoundIcon, RifleRoundIcon;

        // Keep the inherited shot audio without spawning the Arbalest's smoke.
        // Never edit the shared effect arrays on the source prefab.
        private static EffectList AudioOnly(EffectList source)
        {
            var result = new EffectList();
            if (source != null && source.m_effectPrefabs != null)
                result.m_effectPrefabs = System.Array.FindAll(source.m_effectPrefabs,
                    e => e.m_prefab && (e.m_prefab.name.StartsWith("sfx_", System.StringComparison.OrdinalIgnoreCase)
                        || e.m_prefab.GetComponentInChildren<AudioSource>(true)));
            return result;
        }

        internal static void Register()
        {
            RegisterPair(false);
            RegisterPair(true);
            var shield = new CustomItem("Nightguard", "ShieldIronTower", new ItemConfig {
                Name = "Nightguard",
                Description = "Riot shield. With the 9mm pistol, hold right-click to aim or " +
                    Plugin.Guard.Value + " + right-click to block. Firing briefly reduces block power by 35%.",
                CraftingStation = "forge", MinStationLevel = 1, Amount = 1,
                Requirements = new[] { new RequirementConfig("Iron", 10),
                    new RequirementConfig("FineWood", 6), new RequirementConfig("LeatherScraps", 4) }
            });
            var data = shield.ItemDrop.m_itemData.m_shared;
            data.m_itemType = Data.ItemType.Shield;
            data.m_variants = 1;
            data.m_maxQuality = 1;
            Visuals.SetIcon(data, "Nightguard");
            Visuals.Attach(shield.ItemPrefab, "Nightguard");
            if (!ItemManager.Instance.AddItem(shield))
                throw new System.InvalidOperationException("Nightguard registration failed.");
        }

        internal static bool HasNightguard(Player player)
        {
            var left = player.LeftItem;
            return left != null && left.m_dropPrefab && left.m_dropPrefab.name == "Nightguard";
        }

        private static void RegisterPair(bool rifle)
        {
            string ammoName = rifle ? "Ammo556" : "Ammo9mm";
            string weaponName = rifle ? "Ironwatch" : "Pistol9mm";
            string cartridge = rifle ? "5.56×45mm" : "9mm";
            var ammo = new CustomItem(ammoName, "BoltIron", new ItemConfig {
                Name = cartridge + " rounds", Description = rifle ? "Red-banded rounds for the Ironwatch carbine." : "A stack of 9mm rounds.",
                CraftingStation = "forge", MinStationLevel = 1, Amount = 30,
                Requirements = new[] { new RequirementConfig("Iron", 1), new RequirementConfig("Coal", 2) }
            });
            var weapon = new CustomItem(weaponName, "CrossbowArbalest", new ItemConfig {
                Name = rifle ? "Ironwatch" : "9mm pistol",
                Description = cartridge + ". Hold right-click to aim. " +
                    (rifle ? "Hold left-click for automatic fire." : "Left-click to fire.") + " Reload with "
                    + Plugin.Reload.Value + " after " + (rifle ? 30 : 15) + " shots.",
                CraftingStation = "forge", MinStationLevel = 1, Amount = 1,
                Requirements = new[] { new RequirementConfig("Iron", rifle ? 14 : 8), new RequirementConfig("FineWood", rifle ? 8 : 4),
                    new RequirementConfig("LeatherScraps", 2) }
            });

            var round = ammo.ItemDrop.m_itemData.m_shared;
            var gun = weapon.ItemDrop.m_itemData.m_shared;
            // Resolve the vanilla projectile through the cloned items to avoid a hardcoded FX name.
            var source = round.m_attack.m_attackProjectile ?? gun.m_attack.m_attackProjectile;
            if (!source) throw new System.InvalidOperationException("No bolt projectile found.");
            var bullet = PrefabManager.Instance.CreateClonedPrefab(rifle ? "ATG_Projectile556" : "ATG_Projectile9mm", source);
            bullet.GetComponent<Projectile>().m_gravity = 0.35f;
            foreach (var renderer in bullet.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
            foreach (var particles in bullet.GetComponentsInChildren<ParticleSystem>(true))
            {
                var emission = particles.emission;
                emission.enabled = false;
            }
            PrefabManager.Instance.AddPrefab(new CustomPrefab(bullet, false));

            round.m_itemType = Data.ItemType.Ammo;
            round.m_ammoType = gun.m_ammoType = rifle ? RifleCaliber : Caliber;
            round.m_maxStackSize = 100;
            round.m_weight = 0.02f;
            round.m_damages = new HitData.DamageTypes { m_pierce = rifle ? 16 : 12 };
            // Ammo velocity and spread are added to the weapon's values.
            round.m_attack = new Attack { m_attackProjectile = bullet, m_projectileVel = 0,
                m_projectileVelMin = 0, m_projectileAccuracy = 0, m_projectileAccuracyMin = 0 };

            // The slot and animation state are independent of the projectile attack.
            gun.m_itemType = rifle ? Data.ItemType.TwoHandedWeapon : Data.ItemType.OneHandedWeapon;
            gun.m_animationState = Data.AnimationState.OneHanded;
            gun.m_weight = rifle ? 3.5f : 1.5f;
            gun.m_maxQuality = 1;
            gun.m_damages = new HitData.DamageTypes { m_pierce = rifle ? 36 : 28 };
            gun.m_damagesPerLevel = new HitData.DamageTypes();
            gun.m_useDurability = true;
            gun.m_maxDurability = weapon.ItemDrop.m_itemData.m_durability = rifle ? 1500f : 300f;
            gun.m_useDurabilityDrain = 1f;
            gun.m_secondaryAttack = new Attack();
            var attack = gun.m_attack = gun.m_attack.Clone();
            attack.m_attackType = Attack.AttackType.Projectile;
            attack.m_attackProjectile = bullet;
            attack.m_requiresReload = attack.m_bowDraw = attack.m_loopingAttack = false;
            attack.m_projectiles = attack.m_projectileBursts = 1;
            attack.m_attackStamina = rifle ? 1f : 3f;
            // Only reduce the shooter's displacement. Target impact is independent.
            attack.m_recoilPushback *= rifle ? 0f : .2f;
            attack.m_attackAnimation = rifle ? IronwatchFire.Trigger : IronwatchFire.PistolTrigger;
            attack.m_attackChainLevels = attack.m_attackRandomAnimations = 1;
            gun.m_startEffect = AudioOnly(gun.m_startEffect);
            gun.m_triggerEffect = AudioOnly(gun.m_triggerEffect);
            attack.m_startEffect = AudioOnly(attack.m_startEffect);
            attack.m_triggerEffect = AudioOnly(attack.m_triggerEffect);
            attack.m_burstEffect = AudioOnly(attack.m_burstEffect);
            attack.m_launchAngle = 0;
            attack.m_projectileVel = attack.m_projectileVelMin = 160;
            attack.m_projectileAccuracy = attack.m_projectileAccuracyMin = 0.5f;

            Visuals.SetIcon(gun, weaponName);
            Visuals.SetIcon(round, ammoName);
            if (rifle) RifleRoundIcon = ammo.ItemDrop.m_itemData.GetIcon();
            else RoundIcon = ammo.ItemDrop.m_itemData.GetIcon();
            Visuals.Attach(weapon.ItemPrefab, rifle ? "Ironwatch" : "Pistol9mmModel");
            Visuals.Attach(ammo.ItemPrefab, ammoName + "Model");
            if (!ItemManager.Instance.AddItem(ammo) || !ItemManager.Instance.AddItem(weapon))
                throw new System.InvalidOperationException("Item registration failed for " + weaponName);
        }
    }
}

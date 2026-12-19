using HarmonyLib;
using UnityEngine;
using Data = ItemDrop.ItemData;

namespace AllTheGunz
{
    internal static class Magazine
    {
        private const string Key = Plugin.Id + ".shots";
        internal static int Capacity(Data item) { return item.m_shared.m_ammoType == Items.RifleCaliber ? 30 : 15; }
        private static int spentBeforeReload;
        private static Data reloadingItem;
        private static float reloadDuration = 1.2f;
        private static float readyAt;
        private static float reloadUntil;
        internal static bool Reloading { get { return Time.time < reloadUntil; } }
        internal static float ReloadProgress
        {
            get { return Mathf.Clamp01(1f - (reloadUntil - Time.time) / reloadDuration); }
        }
        internal static bool IsRifle(Data item)
        {
            return item != null && item.m_shared.m_itemType == Data.ItemType.TwoHandedWeapon
                && item.m_shared.m_ammoType == Items.RifleCaliber;
        }

        internal static bool IsFirearm(Data item)
        {
            return item != null && ((item.m_shared.m_itemType == Data.ItemType.OneHandedWeapon
                && item.m_shared.m_ammoType == Items.Caliber) || IsRifle(item));
        }

        private static int Shots(Data item)
        {
            string value;
            int count;
            return item.m_customData.TryGetValue(Key, out value) && int.TryParse(value, out count)
                ? Mathf.Clamp(count, 0, Capacity(item)) : 0;
        }

        internal static bool IsReloading(Data item)
        {
            return Reloading && item == reloadingItem;
        }

        internal static int Ready(Data item, int total)
        {
            int spent = IsReloading(item) ? spentBeforeReload : Shots(item);
            return System.Math.Min(total, Capacity(item) - spent);
        }

        internal static void Reload(Player player)
        {
            if (!player || player.IsDead() || player.InAttack() || Time.time < readyAt ||
                !(bool)AccessTools.Method(typeof(Player), "TakeInput").Invoke(player, null)) return;
            var item = player.GetCurrentWeapon();
            if (!IsFirearm(item) || Shots(item) == 0) return;
            if (player.GetInventory().GetAmmoItem(item.m_shared.m_ammoType, null) == null)
            {
                if (!AmmoHud.ShowsHint(item)) player.Message(MessageHud.MessageType.Center, item.m_shared.m_ammoType == Items.RifleCaliber
                    ? "No 5.56×45mm rounds" : "No 9mm rounds");
                return;
            }
            // Inventory remains the sole source of ammo. Never deduct a second time here.
            spentBeforeReload = Shots(item);
            reloadingItem = item;
            item.m_customData.Remove(Key);
            reloadDuration = IsRifle(item) ? 1.6f : 1.2f;
            readyAt = reloadUntil = Time.time + reloadDuration;
            Visuals.Play(player, false);
        }

        internal static bool CoolingDown { get { return Time.time + .00001f < readyAt; } }

        private static Player brokenRifleOwner;

        // Valheim unequips the broken item inside this method. The item argument
        // still identifies it even when GetCurrentWeapon already returns fists.
        [HarmonyPatch(typeof(Humanoid), "DrainEquipedItemDurability")]
        private static class RifleBreak
        {
            private static void Postfix(Humanoid __instance, Data item)
            {
                if (__instance == Player.m_localPlayer && IsRifle(item) && item.m_durability <= 0f)
                    brokenRifleOwner = Player.m_localPlayer;
            }
        }

        // Keep the pistol's one-shot input. The rifle never buffers a shot on release.
        [HarmonyPatch(typeof(Player), "PlayerAttackInput")]
        private static class FireInput
        {
            private static bool Prefix(Player __instance, bool ___m_attack, ref bool ___m_attackHold,
                ref float ___m_queuedAttackTimer, out bool __state)
            {
                __state = ___m_attackHold;
                if (__instance == brokenRifleOwner)
                {
                    // Clear the old queue. A new press is valid even when release
                    // happened between updates (e.g. while a menu was open).
                    ___m_queuedAttackTimer = 0f;
                    if (!___m_attackHold || ___m_attack || __instance.IsDead())
                        brokenRifleOwner = null;
                    else
                        ___m_attackHold = false;
                }
                var weapon = __instance.GetCurrentWeapon();
                if (__instance == Player.m_localPlayer && IsRifle(weapon))
                {
                    ___m_queuedAttackTimer = 0f;
                    IronwatchFire.Input(__instance, ___m_attack, ___m_attackHold);
                    return false;
                }
                if (__state && IsFirearm(weapon)) ___m_attackHold = false;
                return true;
            }
            private static void Postfix(ref bool ___m_attackHold, bool __state)
            {
                if (__state) ___m_attackHold = true;
            }
        }

        [HarmonyPatch(typeof(Attack), "Start")]
        private static class StartGate
        {
            private static bool Prefix(Humanoid character, Data weapon)
            {
                if (character != Player.m_localPlayer || !IsFirearm(weapon)) return true;
                if (IsRifle(weapon) ? CoolingDown : Time.time < readyAt) return false;
                if (Shots(weapon) < Capacity(weapon)) return true;
                if (!IsRifle(weapon) && Items.HasNightguard(Player.m_localPlayer))
                {
                    // The hotbar hint is driven by ammo state, not repeated trigger presses.
                    if (weapon.m_gridPos.y != 0)
                        character.Message(MessageHud.MessageType.TopLeft, "Reload [" + Plugin.Reload.Value + "]");
                }
                else character.Message(MessageHud.MessageType.Center, "Reload [" + Plugin.Reload.Value + "]");
                return false;
            }
        }

        [HarmonyPatch(typeof(Attack), "UseAmmo")]
        private static class Consumption
        {
            private static bool Prefix(Data ___m_weapon, Humanoid ___m_character)
            {
                return ___m_character != Player.m_localPlayer || !IsFirearm(___m_weapon) ||
                    ((IsRifle(___m_weapon) ? !CoolingDown : Time.time >= readyAt) && Shots(___m_weapon) < Capacity(___m_weapon));
            }

            private static void Postfix(bool __result, Data ___m_weapon, Humanoid ___m_character)
            {
                if (!__result || ___m_character != Player.m_localPlayer || !IsFirearm(___m_weapon)) return;
                int spent = Shots(___m_weapon) + 1;
                ___m_weapon.m_customData[Key] = spent.ToString();
                readyAt = Time.time + (IsRifle(___m_weapon) ? IronwatchFire.Interval : .18f);
                if (!IsRifle(___m_weapon)) NightguardBlock.OnShot(Player.m_localPlayer, ___m_weapon);
                Visuals.Play(___m_character, true);
            }
        }
    }
}

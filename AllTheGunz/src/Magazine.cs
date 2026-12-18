using HarmonyLib;
using UnityEngine;
using Data = ItemDrop.ItemData;

namespace AllTheGunz
{
    internal static class Magazine
    {
        private const string Key = Plugin.Id + ".shots";
        internal const int Capacity = 15;
        private static int spentBeforeReload;
        private static Data reloadingItem;
        private const float ReloadDuration = 1.2f;
        private static float readyAt;
        private static float reloadUntil;
        internal static bool Reloading { get { return Time.time < reloadUntil; } }
        internal static float ReloadProgress
        {
            get { return Mathf.Clamp01(1f - (reloadUntil - Time.time) / ReloadDuration); }
        }
        internal static bool IsPistol(Data item)
        {
            return item != null && item.m_shared.m_itemType == Data.ItemType.OneHandedWeapon
                && item.m_shared.m_ammoType == Items.Caliber;
        }

        private static int Shots(Data item)
        {
            string value;
            int count;
            return item.m_customData.TryGetValue(Key, out value) && int.TryParse(value, out count)
                ? Mathf.Clamp(count, 0, Capacity) : 0;
        }

        internal static bool IsReloading(Data item)
        {
            return Reloading && item == reloadingItem;
        }

        internal static int Ready(Data item, int total)
        {
            int spent = IsReloading(item) ? spentBeforeReload : Shots(item);
            return System.Math.Min(total, Capacity - spent);
        }

        internal static void Reload(Player player)
        {
            if (!player || player.IsDead() || player.InAttack() || Time.time < readyAt ||
                !(bool)AccessTools.Method(typeof(Player), "TakeInput").Invoke(player, null)) return;
            var item = player.GetCurrentWeapon();
            if (!IsPistol(item) || Shots(item) == 0) return;
            if (player.GetInventory().GetAmmoItem(Items.Caliber, null) == null)
            {
                player.Message(MessageHud.MessageType.Center, "No 9mm rounds");
                return;
            }
            // Inventory remains the sole source of ammo. Never deduct a second time here.
            spentBeforeReload = Shots(item);
            reloadingItem = item;
            item.m_customData.Remove(Key);
            readyAt = reloadUntil = Time.time + ReloadDuration;
            Visuals.Play(player, false);
        }

        // Suppress vanilla hold-to-repeat only while processing pistol input.
        [HarmonyPatch(typeof(Player), "PlayerAttackInput")]
        private static class SemiAuto
        {
            private static void Prefix(Player __instance, ref bool ___m_attackHold, out bool __state)
            {
                __state = ___m_attackHold;
                if (__state && IsPistol(__instance.GetCurrentWeapon())) ___m_attackHold = false;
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
                if (character != Player.m_localPlayer || !IsPistol(weapon)) return true;
                if (Time.time < readyAt) return false;
                if (Shots(weapon) < Capacity) return true;
                character.Message(MessageHud.MessageType.Center, "Reload [" + Plugin.Reload.Value + "]");
                return false;
            }
        }

        [HarmonyPatch(typeof(Attack), "UseAmmo")]
        private static class Consumption
        {
            private static bool Prefix(Data ___m_weapon, Humanoid ___m_character)
            {
                return ___m_character != Player.m_localPlayer || !IsPistol(___m_weapon) ||
                    (Time.time >= readyAt && Shots(___m_weapon) < Capacity);
            }

            private static void Postfix(bool __result, Data ___m_weapon, Humanoid ___m_character)
            {
                if (!__result || ___m_character != Player.m_localPlayer || !IsPistol(___m_weapon)) return;
                int spent = Shots(___m_weapon) + 1;
                ___m_weapon.m_customData[Key] = spent.ToString();
                readyAt = Time.time + 0.18f;
                Visuals.Play(___m_character, true);
            }
        }
    }
}

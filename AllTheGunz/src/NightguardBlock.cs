using HarmonyLib;
using UnityEngine;
using Data = ItemDrop.ItemData;

namespace AllTheGunz
{
    // BlockAttack calls this overload on the actual equipped blocker. Leave
    // Valheim in charge of direction, stamina, durability and stagger.
    [HarmonyPatch(typeof(Data), "GetBlockPower", new[] { typeof(float) })]
    internal static class NightguardBlock
    {
        private static Data shield, pistol;
        private static float recoverAt;

        internal static void OnShot(Player player, Data weapon)
        {
            // Only successful ammo consumption starts or extends the penalty.
            if (!player || !Items.HasNightguard(player)) return;
            shield = player.LeftItem;
            pistol = weapon;
            recoverAt = Time.time + .35f;
        }

        internal static bool Firing(Player player)
        {
            return player && player == Player.m_localPlayer && Time.time < recoverAt &&
                shield != null && player.LeftItem == shield && player.GetCurrentWeapon() == pistol;
        }

        private static void Postfix(Data __instance, ref float __result)
        {
            if (__instance == shield && Firing(Player.m_localPlayer) && Player.m_localPlayer.IsBlocking())
                __result *= .65f;
        }
    }
}

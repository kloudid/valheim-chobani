using HarmonyLib;

namespace AllTheGunz
{
    internal static class PistolAim
    {
        private static Player aiming;

        internal static bool Held(Player player)
        {
            return player && player == aiming && player == Player.m_localPlayer &&
                Magazine.IsFirearm(player.GetCurrentWeapon());
        }

        internal static bool Active(Player player) { return !Magazine.Reloading && Held(player); }

        // Use Valheim's filtered input so menus, chat and the console cannot
        // initiate aim. Keep primary attack and the game's dodge chord intact.
        [HarmonyPatch(typeof(Player), "SetControls")]
        private static class ReadControls
        {
            private static void Prefix(Player __instance, ref bool block, ref bool blockHold,
                bool jump, bool dodge, ref bool ___m_blocking)
            {
                if (__instance != Player.m_localPlayer) return;
                aiming = null;
                if (!blockHold || jump || dodge || ZInput.IsGamepadActive() ||
                    !Magazine.IsFirearm(__instance.GetCurrentWeapon())) return;

                // Pass the guard chord through to Valheim's normal shield controls.
                if (Items.HasNightguard(__instance) && BepInEx.UnityInput.Current.GetKey(Plugin.Guard.Value)) return;

                // Also clear a latched block when toggle-block is enabled.
                block = blockHold = ___m_blocking = false;
                if (__instance.IsDead() || __instance.IsTeleporting() || __instance.InCutscene() ||
                    __instance.IsAttached() || __instance.InEmote() || __instance.IsSwimming() ||
                    __instance.InDodge() || __instance.IsStaggering()) return;
                aiming = __instance;
            }
        }

        // Let Valheim's own movement code turn the character toward the reticle.
        [HarmonyPatch(typeof(Player), "AlwaysRotateCamera")]
        private static class FaceCamera
        {
            private static void Postfix(Player __instance, ref bool __result)
            {
                if (!__result && (Active(__instance) ||
                    (NightguardBlock.Firing(__instance) && __instance.IsBlocking()))) __result = true;
            }
        }
    }
}

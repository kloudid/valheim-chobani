using System;
using HarmonyLib;
using UnityEngine;

namespace AllTheGunz
{
    internal static class IronwatchFire
    {
        internal const string Trigger = "AllTheGunz_Ironwatch";
        internal const string PistolTrigger = "AllTheGunz_Pistol9mm";
        internal const float Interval = .10f;
        private static float retryAt;
        private static readonly Func<Player, bool> TakeInput = (Func<Player, bool>)
            Delegate.CreateDelegate(typeof(Func<Player, bool>), AccessTools.Method(typeof(Player), "TakeInput"));
        private static readonly Func<Attack, float> Stamina = (Func<Attack, float>)
            Delegate.CreateDelegate(typeof(Func<Attack, float>), AccessTools.Method(typeof(Attack), "GetAttackStamina"));

        internal static void Input(Player player, bool pressed, bool held)
        {
            if (!pressed && !held) { retryAt = 0f; return; }
            if (pressed) retryAt = 0f;
            if (Time.time < retryAt || Magazine.CoolingDown || Magazine.Reloading ||
                !TakeInput(player) || player.InPlaceMode() || player.IsDead() || player.IsSwimming()
                || player.IsAttached() || player.InEmote() || player.InCutscene() || player.IsTeleporting()
                || player.IsBlocking() || player.InAttack()) return;

            // A failed attack (empty magazine, stamina, etc.) should not spam
            // notifications every physics tick. Y still works while held.
            if (!player.StartAttack(null, false)) retryAt = Time.time + .5f;
        }

        // The unique trigger leaves vanilla validation and facing intact, but
        // never enters the full-body crossbow animation or broadcasts its RPC.
        [HarmonyPatch(typeof(ZSyncAnimation), "SetTrigger")]
        private static class ProceduralTrigger
        {
            private static bool Prefix(string name) { return name != Trigger && name != PistolTrigger; }
        }

        [HarmonyPatch(typeof(Humanoid), "StartAttack")]
        private static class FireImmediately
        {
            private static void Postfix(Humanoid __instance, bool __result, Attack ___m_currentAttack)
            {
                var attack = ___m_currentAttack;
                if (!__result || __instance != Player.m_localPlayer || attack == null ||
                    (attack.m_attackAnimation != Trigger && attack.m_attackAnimation != PistolTrigger)
                    || !Magazine.IsFirearm(__instance.GetCurrentWeapon())) return;

                // Replace the animation event once. OnAttackTrigger owns ammo,
                // projectile creation and wear. Update normally charges stamina
                // on entry to the animation, which this weapon never enters.
                __instance.UseStamina(Stamina(attack));
                __instance.AddNoise(attack.m_attackStartNoise);
                var origin = __instance.transform;
                __instance.GetCurrentWeapon().m_shared.m_startEffect.Create(origin.position, origin.rotation, origin);
                attack.m_startEffect.Create(origin.position, origin.rotation, origin);
                attack.OnAttackTrigger();
                attack.Stop();
            }
        }
    }
}

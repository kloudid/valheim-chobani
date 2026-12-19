using HarmonyLib;
using UnityEngine;

namespace AllTheGunz
{
    [HarmonyPatch(typeof(GameCamera), "GetCameraPosition")]
    internal static class PistolCamera
    {
        private static float blend;

        private static void Postfix(GameCamera __instance, float dt, ref Vector3 pos,
            ref Quaternion rot, float ___m_distance)
        {
            var player = Player.m_localPlayer;
            var item = player ? player.GetCurrentWeapon() : null;
            if (!Magazine.IsFirearm(item) || Magazine.IsRifle(item) || ___m_distance <= 0f ||
                !player.m_eye || player.IsDead() || player.IsTeleporting() || player.InCutscene() ||
                player.IsAttached() || player.IsSwimming() || player.InDodge() || player.IsStaggering())
            {
                blend = 0f;
                return;
            }

            float target = PistolAim.Held(player) ? 1f : Magazine.IsReloading(item) ? .82f : 0f;
            blend = Mathf.MoveTowards(blend, target, dt * 6f);
            if (blend <= 0f) return;

            // Always start from the game's resolved view. Ease out near the player.
            float distance = Vector3.Distance(player.m_eye.position, pos);
            float weight = Mathf.SmoothStep(0f, 1f, blend) * Mathf.InverseLerp(.65f, 1.9f, distance);
            if (weight <= 0f) return;
            var forward = rot * Vector3.forward;
            var originalFocus = pos + forward * (distance + 20f);
            // Lower the eye slightly to keep the magazine exchange in frame.
            var offset = rot * new Vector3(.74f, -.165f, Mathf.Min(1.5f, distance * .20f)) * weight;
            RaycastHit hit;
            if (Physics.SphereCast(pos, .16f, offset.normalized, out hit, offset.magnitude,
                __instance.m_blockCameraMask, QueryTriggerInteraction.Ignore))
                offset = offset.normalized * Mathf.Max(0f, hit.distance - .03f);

            pos += offset;
            // Preserve camera roll and converge on the old sight line, view only.
            rot = Quaternion.FromToRotation(forward, originalFocus - pos) * rot;
        }
    }
}

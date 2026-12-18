using HarmonyLib;
using UnityEngine;

namespace AllTheGunz
{
    [HarmonyPatch(typeof(GameCamera), "GetCameraPosition")]
    internal static class IronwatchCamera
    {
        private static float blend;

        private static void Postfix(GameCamera __instance, float dt, ref Vector3 pos,
            ref Quaternion rot, float ___m_distance)
        {
            var player = Player.m_localPlayer;
            if (!player || !Magazine.IsRifle(player.GetCurrentWeapon()) || player.IsDead()
                || player.InCutscene() || player.IsTeleporting() || ___m_distance <= 0f)
            {
                blend = 0f;
                return;
            }
            bool aiming = PistolAim.Held(player);
            bool loading = Magazine.IsReloading(player.GetCurrentWeapon());
            blend = Mathf.MoveTowards(blend, aiming ? 1f : loading ? .75f : 0f, dt * 6f);
            if (blend <= 0f) return;

            // Start with Valheim's collision-adjusted camera each frame. Fade out
            // at close zoom and shorten the sideways move near walls.
            float distance = Vector3.Distance(pos, player.m_eye.position);
            float weight = Mathf.SmoothStep(0f, 1f, blend) * Mathf.InverseLerp(.6f, 1.8f, distance);
            float shift = .72f * weight;
            // Dolly forward inside the existing camera path. No persistent FOV changes.
            float zoom = Mathf.Min(distance * .18f, 1.4f) * weight;
            pos += rot * Vector3.forward * zoom;
            distance -= zoom;
            var right = rot * Vector3.right;
            RaycastHit hit;
            if (shift > 0f && Physics.SphereCast(pos, .15f, right, out hit, shift,
                __instance.m_blockCameraMask, QueryTriggerInteraction.Ignore))
                shift = Mathf.Max(0f, hit.distance - .025f);
            pos += right * shift;
            // Converge on the original sight line 25 m ahead of the character.
            // This affects only the view, never the player's aim or ballistics.
            rot *= Quaternion.Euler(0f, -Mathf.Atan2(shift, distance + 25f) * Mathf.Rad2Deg, 0f);
        }
    }
}

using UnityEngine;

namespace AllTheGunz
{
    // Lives on the pistol mesh. Dropped items, back slots and vanilla equipment
    // never drive the player's armature.
    [DefaultExecutionOrder(1000)]
    public sealed partial class PistolPose : MonoBehaviour
    {
        private Player player;
        private Transform hand, elbow, shoulder, leftArm, leftElbow, leftHand;
        private float raised;

        private void Start()
        {
            player = GetComponentInParent<Player>();
            if (!player) { enabled = false; return; }
            var equipment = player.GetVisEquipment();
            if (!equipment || !equipment.m_rightHand || !transform.IsChildOf(equipment.m_rightHand))
            {
                enabled = false;
                return;
            }

            // RightHand_Attach X follows the fingers and Z points up through the fist.
            transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
            CacheReloadParts();
            hand = equipment.m_rightHand.parent;
            elbow = hand ? hand.parent : null;
            shoulder = elbow ? elbow.parent : null;
            if (!shoulder || shoulder.name != "RightArm" || elbow.name != "RightForeArm" || hand.name != "RightHand")
            {
                enabled = false;
                return;
            }
            if (equipment.m_leftHand)
            {
                leftHand = equipment.m_leftHand.parent;
                leftElbow = leftHand ? leftHand.parent : null;
                leftArm = leftElbow ? leftElbow.parent : null;
            }
        }

        private static void Point(Transform joint, Transform child, Vector3 direction, float weight)
        {
            var delta = Quaternion.FromToRotation(child.position - joint.position, direction);
            joint.rotation = Quaternion.Slerp(Quaternion.identity, delta, weight) * joint.rotation;
        }

        private void LateUpdate()
        {
            if (!player || !hand || player.IsDead() || player.IsSwimming() || player.IsAttached()
                || player.InEmote() || player.IsBlocking() || player.IsStaggering() || player.InDodge()
                || player.IsTeleporting() || player.InCutscene())
            {
                StopReloadPose();
                raised = 0f;
                return;
            }

            // Use the same pose before and during a shot so held aim stays steady.
            bool pointing = player.InAttack() || PistolAim.Held(player);
            raised = Mathf.MoveTowards(raised, pointing ? 1f : 0f, Time.deltaTime * (pointing ? 14f : 7f));
            if (raised > 0f) ApplyAim();
            if (reloadItem != null) ApplyReload();
        }

        private void ApplyAim()
        {
            var aim = player.GetLookDir().normalized;
            if (aim.sqrMagnitude < .5f) return;
            var right = player.transform.right;
            Point(shoulder, elbow, aim - Vector3.up * .23f + right * .08f, raised);
            Point(elbow, hand, aim + Vector3.up * .11f - right * .12f, raised);
            var target = Quaternion.LookRotation(aim, Vector3.up);
            var adjustment = target * Quaternion.Inverse(transform.rotation);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, adjustment, raised) * hand.rotation;
            if (leftArm && leftArm.name == "LeftArm" && leftElbow && leftHand)
            {
                Point(leftArm, leftElbow, Vector3.down - right * .2f, raised);
                Point(leftElbow, leftHand, Vector3.down + player.transform.forward * .55f, raised);
            }
        }
    }
}

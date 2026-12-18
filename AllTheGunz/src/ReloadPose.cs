using UnityEngine;

namespace AllTheGunz
{
    public sealed partial class PistolPose
    {
        private ItemDrop.ItemData reloadItem;
        private Transform magPart, slidePart, palm, chest;
        private Vector3 magHome, slideHome;
        private int nextCue;

        private void CacheReloadParts()
        {
            palm = player.GetVisEquipment().m_leftHand;
            // A custom Unity controller owns its own mesh tracks, if supplied.
            var animator = GetComponent<Animator>();
            if (animator && animator.runtimeAnimatorController) return;
            magPart = transform.Find("Magazine");
            slidePart = transform.Find("Slide");
            if (magPart) magHome = magPart.localPosition;
            if (slidePart) slideHome = slidePart.localPosition;
        }

        internal void BeginReload()
        {
            if (!isActiveAndEnabled || !player || player != Player.m_localPlayer) return;
            reloadItem = player.GetCurrentWeapon();
            nextCue = 0;
            // Only drive the known upper-spine bone. Never rotate the player root.
            chest = shoulder.parent ? shoulder.parent.parent : null;
            if (chest && chest.name != "Spine2") chest = null;
        }

        private void OnDisable() { StopReloadPose(); }

        private void StopReloadPose()
        {
            if (reloadItem == null) return;
            if (magPart) magPart.localPosition = magHome;
            if (slidePart) slidePart.localPosition = slideHome;
            reloadItem = null;
        }

        private static float Ease(float start, float end, float time)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
        }

        // Solve in world space using this avatar's bone lengths. The elbow pole
        // selects a bend direction, and unreachable goals never stretch the rig.
        private static void Reach(Transform upper, Transform lower, Transform wrist,
            Vector3 goal, Vector3 pole, float weight)
        {
            if (weight <= 0f) return;
            var delta = goal - upper.position;
            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, wrist.position);
            if (a < .005f || b < .005f || delta.sqrMagnitude < .0001f) return;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            var axis = delta.normalized;
            var bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            float along = (a*a - b*b + d*d) / (2f*d);
            var elbowOffset = axis * along + bend * Mathf.Sqrt(Mathf.Max(0f, a*a - along*along));
            var oldUpper = upper.localRotation;
            var oldLower = lower.localRotation;
            Point(upper, lower, elbowOffset, 1f);
            Point(lower, wrist, axis*d - elbowOffset, 1f);
            upper.localRotation = Quaternion.Slerp(oldUpper, upper.localRotation, weight);
            lower.localRotation = Quaternion.Slerp(oldLower, lower.localRotation, weight);
        }

        private void ApplyReload()
        {
            if (!Magazine.Reloading || player.GetCurrentWeapon() != reloadItem)
            {
                StopReloadPose();
                return;
            }

            // All tracks share the gameplay timer, including when the game pauses.
            float t = Magazine.ReloadProgress;
            float lift = Ease(0f, .21f, t) * (1f - Ease(.80f, 1f, t));
            float dip = Ease(.25f, .42f, t) - Ease(.48f, .64f, t);
            float accent = Ease(.66f, .735f, t) - Ease(.735f, .795f, t);
            float sweep = Ease(.07f, .30f, t) - Ease(.61f, .82f, t);
            var right = player.transform.right;
            var forward = player.transform.forward;
            var up = Vector3.up;

            // Turn the chest toward the raised arm so the cape doesn't hide the gesture.
            if (chest)
                chest.rotation = Quaternion.AngleAxis(lift * (13f + 6f*sweep), up) *
                    Quaternion.AngleAxis(-5f*lift, right) * chest.rotation;
            var goal = shoulder.position + forward * (.265f + .035f*dip)
                + up * (.235f - .06f*dip + .04f*accent)
                + right * (.215f - .105f*sweep);
            Reach(shoulder, elbow, hand, goal, right * 1.5f - up, lift);
            var tilt = player.transform.rotation *
                Quaternion.Euler(-49f - 10f*accent + 9f*dip, 42f - 13f*sweep, -22f - 20f*sweep);
            var turn = tilt * Quaternion.Inverse(transform.rotation);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, turn, lift) * hand.rotation;

            var offset = new Vector3(0f, -.128f, -.032f) * dip;
            if (magPart) magPart.localPosition = magHome + offset;
            if (slidePart) slidePart.localPosition = slideHome + Vector3.back * (.032f * accent);

            // Leave an occupied off hand alone. Use the palm attachment as the
            // contact point instead of placing the wrist inside the model.
            if (palm && palm.childCount == 0 && leftArm && leftArm.name == "LeftArm"
                && leftElbow && leftHand)
            {
                float reach = Ease(.025f, .225f, t) * (1f - Ease(.70f, .94f, t));
                float arc = Mathf.Sin(Mathf.PI * reach);
                var contact = transform.TransformPoint(new Vector3(0f, -.066f, -.014f) + offset)
                    - right * (.25f * arc) - up * (.09f * arc);
                var palmDir = (forward * .6f + right + up * .65f).normalized;
                var wrist = contact - palmDir * Vector3.Distance(leftHand.position, palm.position);
                Reach(leftArm, leftElbow, leftHand, wrist, -right * 1.6f - up, reach);
                Point(leftHand, palm, contact - leftHand.position, reach);
            }
            ReloadFeedback.PlayCues(t, ref nextCue);
        }
    }
}

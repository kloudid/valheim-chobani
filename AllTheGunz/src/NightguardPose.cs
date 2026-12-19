using UnityEngine;

namespace AllTheGunz
{
    // Run after the pistol's torso lean. Back carry and left-hand poses are independent.
    [DefaultExecutionOrder(1100)]
    public sealed class NightguardPose : MonoBehaviour
    {
        // Blender Grip marker converted from XYZ to XZY in export_meshes.py.
        private static readonly Vector3 Grip = new Vector3(.11f, -.04f, .14f);
        private Player owner;
        private Transform socket, wrist, elbow, arm, back, chest;
        private Transform leftElbow, rightElbow, leftKnee, rightKnee;
        private Transform leftAnkle, rightAnkle;
        private Transform leftShoulder, rightShoulder;
        private NightguardHarness harness;
        private float backMotion, armOffset, heelLift;
        private float guard, ready, aim, stride, sprint;
        private Quaternion originalChest, appliedChest;
        private bool leaned;

        private void Start()
        {
            owner = GetComponentInParent<Player>();
            var gear = owner ? owner.GetVisEquipment() : null;
            back = gear ? gear.m_backShield : null;
            if (back && transform.IsChildOf(back))
            {
                leftElbow = ElbowOf(gear.m_leftHand);
                rightElbow = ElbowOf(gear.m_rightHand);
                leftShoulder = leftElbow ? leftElbow.parent : null;
                rightShoulder = rightElbow ? rightElbow.parent : null;
                if (leftShoulder && rightShoulder && Visuals.StrapLeather)
                    harness = new NightguardHarness(transform, Visuals.StrapLeather);
                for (var bone = back; bone; bone = bone.parent)
                {
                    if (bone.name != "Hips") continue;
                    leftKnee = bone.Find("LeftUpLeg/LeftLeg");
                    rightKnee = bone.Find("RightUpLeg/RightLeg");
                    if (leftKnee) leftAnkle = leftKnee.Find("LeftFoot");
                    if (rightKnee) rightAnkle = rightKnee.Find("RightFoot");
                    break;
                }
                return;
            }
            socket = gear ? gear.m_leftHand : null;
            if (!socket || !transform.IsChildOf(socket))
            {
                enabled = false;
                return;
            }
            wrist = socket.parent;
            elbow = wrist ? wrist.parent : null;
            arm = elbow ? elbow.parent : null;
            if (!arm || arm.name != "LeftArm" || elbow.name != "LeftForeArm" ||
                wrist.name != "LeftHand") arm = null;
            if (arm && arm.parent) chest = arm.parent.parent;
            if (chest && chest.name != "Spine2") chest = null;
        }

        private void RestoreLean()
        {
            if (leaned && chest && chest.localRotation == appliedChest)
                chest.localRotation = originalChest;
            leaned = false;
        }

        private void Update() { RestoreLean(); }
        private void OnDisable() { RestoreLean(); }

        private static Transform ElbowOf(Transform handSocket)
        {
            return handSocket && handSocket.parent ? handSocket.parent.parent : null;
        }

        private void OnDestroy()
        {
            if (harness != null) harness.Dispose();
        }

        // Signed distance to the tilted panel, accounting for the 15 mm half
        // thickness and the inward fold on the outer 15 cm of each side.
        private static float Clearance(Vector3 joint, float radius, Vector3 pivot, Vector3 up)
        {
            float wing = Mathf.Clamp(Mathf.Abs(joint.x) + radius - .23f, 0f, .15f) * .36f;
            return (joint.z - pivot.z) * up.y + (pivot.y - joint.y) * up.z
                - radius - .028f - wing;
        }

        private static float ArmGap(Transform body, Transform elbow, Vector3 pivot, Vector3 up)
        {
            if (!elbow) return 0f;
            var joint = body.InverseTransformPoint(elbow.position);
            float gap = Clearance(joint, .096f, pivot, up);
            // The upper arm can cross the folded wing before the elbow does.
            if (elbow.parent)
            {
                var shoulder = body.InverseTransformPoint(elbow.parent.position);
                gap = Mathf.Min(gap, Clearance(Vector3.Lerp(joint, shoulder, .33f), .089f, pivot, up));
            }
            return -gap / up.y;
        }

        private static float LegRim(Transform body, Transform knee, Transform ankle,
            Vector3 pivot, Vector3 up)
        {
            if (!knee || !ankle) return 0f;
            var start = body.InverseTransformPoint(knee.position);
            var end = body.InverseTransformPoint(ankle.position);
            float rim = 0f;
            // Include the heel beyond the ankle pivot. Only raise the rim for
            // samples near the panel, so the forward knee cannot lift the pack.
            for (int i = 0; i <= 6; ++i)
            {
                var joint = Vector3.Lerp(start, end, i / 6f);
                float radius = i == 6 ? .145f : .115f;
                float gap = Clearance(joint, radius, pivot, up);
                if (gap < .06f)
                    rim = Mathf.Max(rim, joint.y + radius + .036f - Mathf.Max(0f, gap) * 3f);
            }
            return rim;
        }

        private void Stow(Transform body)
        {
            float dt = Time.deltaTime;
            var velocity = Vector3.ProjectOnPlane(owner.GetVelocity(), body.up);
            float speed = Mathf.Clamp01(velocity.magnitude / 5f);
            backMotion = Mathf.Lerp(backMotion, speed, 1f - Mathf.Exp(-14f * dt));
            float run = ArmPose.Ease(.48f, 1f, backMotion);
            var shoulders = leftShoulder && rightShoulder
                ? body.InverseTransformPoint((leftShoulder.position + rightShoulder.position) * .5f)
                : new Vector3(0f, 1.5f, .16f * run);

            // One angle for both clearance tests. Lift along the panel instead
            // of tipping its top towards the head on every uphill stride.
            float pitch = 1f + 10f * backMotion + 15f * run;
            var rotation = Quaternion.Euler(-pitch, 180f, 0f);
            var up = rotation * Vector3.up;
            float height = Mathf.Clamp(body.InverseTransformPoint(back.position).y - .075f,
                1.08f, 1.2f) + .04f * backMotion;
            height = Mathf.Lerp(height, Mathf.Clamp(shoulders.y - .055f, 1.405f, 1.46f), run);
            var pivot = new Vector3(0f, shoulders.y,
                Mathf.Lerp(-.33f, Mathf.Clamp(shoulders.z - .31f - .045f * run, -.39f, -.085f), backMotion));
            float offset = Mathf.Max(ArmGap(body, leftElbow, pivot, up),
                                     ArmGap(body, rightElbow, pivot, up));
            // Respond immediately on contact, then settle slowly between swings.
            armOffset = Mathf.Max(Mathf.Clamp(offset, 0f, .055f + .14f * run), armOffset - dt * .22f);
            pivot.z -= armOffset;
            float rim = Mathf.Max(LegRim(body, leftKnee, leftAnkle, pivot, up),
                                  LegRim(body, rightKnee, rightAnkle, pivot, up));
            float lift = Mathf.Clamp(rim + .69f * up.y - height, 0f, .18f);
            heelLift = Mathf.Max(lift * run, heelLift - dt * .16f);
            height += heelLift;
            bool armored = NightguardFit.Worn(owner, true);
            if (armored) pivot.z -= .052f;
            var centre = pivot - up * ((pivot.y - height) / up.y);
            transform.SetPositionAndRotation(body.TransformPoint(centre), body.rotation * rotation);
            if (harness != null) harness.Fit(body, leftShoulder, rightShoulder, armored);
        }

        private void LateUpdate()
        {
            if (!owner) return;
            var body = owner.transform;
            if (back && transform.IsChildOf(back))
            {
                Stow(body);
                return;
            }
            if (!socket || !transform.IsChildOf(socket)) return;
            var weapon = owner.GetCurrentWeapon();
            bool paired = Magazine.IsFirearm(weapon) && !Magazine.IsRifle(weapon);
            bool block = owner.IsBlocking();
            bool active = !owner.IsDead() && !owner.IsSwimming() && !owner.IsAttached() &&
                !owner.IsTeleporting() && !owner.InCutscene() && !owner.InDodge() &&
                !owner.IsStaggering() && !owner.InEmote();
            bool shooting = paired && NightguardBlock.Firing(owner);
            bool sighting = paired && (shooting || PistolAim.Active(owner));
            float dt = Time.deltaTime;
            guard = Mathf.MoveTowards(guard, active && block ? 1f : 0f, dt * 8f);
            // The pistol's first shot raises the muzzle immediately. Clear its
            // path on that same frame and ease back after recoil recovery.
            aim = active && shooting ? 1f :
                Mathf.MoveTowards(aim, active && sighting ? 1f : 0f, dt * 10f);
            ready = Mathf.MoveTowards(ready, active && (paired || block || weapon == null ||
                weapon.m_shared.m_skillType == Skills.SkillType.Unarmed) ? 1f : 0f, dt * 8f);
            float cover = Mathf.Max(aim * .65f, guard);
            float speed = Mathf.Clamp01(owner.GetVelocity().magnitude / 4f);
            bool running = active && owner.IsRunning() && !block && !sighting &&
                !(paired && Magazine.IsReloading(weapon));
            sprint = Mathf.MoveTowards(sprint, running ? speed : 0f, dt * 6f);
            float lower = sprint * (1f - cover) * ready;
            stride += dt * (1.6f + speed * 8f);
            float sway = Mathf.Sin(stride) * (.14f + speed * .86f) * (1f - cover);

            // The paired pistol owns the spine when both items are equipped.
            if (!paired && chest && guard > 0f)
            {
                originalChest = chest.localRotation;
                chest.rotation = Quaternion.AngleAxis(8f * guard, body.right) * chest.rotation;
                appliedChest = chest.localRotation;
                leaned = true;
            }

            // Leave the firing lane open on the right. Only the native block
            // state brings the shield across the chest and grants block effects.
            if (arm && ready > 0f)
            {
                // Slide left on a guarded shot so the barrel clears the right edge.
                float lateral = Mathf.Lerp(-.21f, -.105f, aim);
                lateral = Mathf.Lerp(lateral, .13f, guard * (1f - aim)) - .035f * lower;
                var target = body.position + body.right * lateral +
                    body.forward * (.335f + .09f * cover + .016f * sway);
                float eye = owner.m_eye ? owner.m_eye.position.y : arm.position.y + .23f;
                target.y = Mathf.Lerp(arm.position.y - .35f, eye - .47f, cover) + .018f * sway - .085f * lower;
                var rotation = Quaternion.LookRotation(body.right, body.forward);
                var offset = Quaternion.Inverse(wrist.rotation) * (socket.position - wrist.position);
                ArmPose.Reach(arm, elbow, wrist, target - rotation * offset, -body.right - Vector3.up, ready);
                wrist.rotation = Quaternion.Slerp(wrist.rotation, rotation, ready);
            }
            transform.rotation = body.rotation * Quaternion.Euler(7f * lower,
                Mathf.Lerp(-22f, 0f, cover) + 2f * sway - 13f * lower, 1.5f * sway + 6f * lower);
            transform.position = socket.position - transform.TransformVector(Grip);
        }
    }
}

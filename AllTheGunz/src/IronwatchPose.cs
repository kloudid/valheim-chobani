using UnityEngine;

namespace AllTheGunz
{
    // Applied after locomotion. Only a rifle mounted in the right hand owns the pose.
    [DefaultExecutionOrder(1000)]
    public sealed class IronwatchPose : MonoBehaviour
    {
        private Player player;
        private Transform arm, elbow, hand, support, forearm, wrist, palm, chest, magazine;
        private Vector3 home;
        private Quaternion beforeLean, afterLean;
        private Transform head;
        private Quaternion beforeTilt, afterTilt;
        private IronwatchBrass brass;
        private readonly IronwatchGrip gripPose = new IronwatchGrip();
        private readonly System.Random variation = new System.Random();
        private float lift, drift, climb;
        private bool leaned, pendingFlash;
        private IronwatchMuzzle muzzle;
        private float stride, movement;
        private float raised, shotTime = -10f;
        private int nextCue;

        private void Start()
        {
            player = GetComponentInParent<Player>();
            var gear = player ? player.GetVisEquipment() : null;
            if (!gear || !gear.m_rightHand || !gear.m_leftHand || !transform.IsChildOf(gear.m_rightHand))
            {
                enabled = false;
                return;
            }
            palm = gear.m_leftHand;
            hand = gear.m_rightHand.parent;
            elbow = hand ? hand.parent : null;
            arm = elbow ? elbow.parent : null;
            wrist = palm.parent;
            forearm = wrist ? wrist.parent : null;
            support = forearm ? forearm.parent : null;
            if (!arm || arm.name != "RightArm" || !support || support.name != "LeftArm")
            {
                enabled = false;
                return;
            }
            chest = arm.parent ? arm.parent.parent : null;
            if (chest && chest.name != "Spine2") chest = null;
            if (chest)
            {
                foreach (var bone in chest.GetComponentsInChildren<Transform>(true))
                    if (bone.name == "Head") { head = bone; break; }
            }
            gripPose.Bind(wrist);
            transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
            magazine = transform.Find("Magazine");
            if (magazine) home = magazine.localPosition;
            var tip = transform.Find("Muzzle");
            if (tip && player == Player.m_localPlayer) muzzle = tip.gameObject.AddComponent<IronwatchMuzzle>();
            if (player == Player.m_localPlayer) brass = gameObject.AddComponent<IronwatchBrass>();
        }

        internal void Play(bool firing)
        {
            if (firing)
            {
                climb = Time.time - shotTime < .16f ? Mathf.Min(1.65f, climb + .23f) : 0f;
                shotTime = Time.time;
                pendingFlash = true;
                // Cosmetic variation never affects the projectile or Unity's RNG.
                lift = 3.6f + (float)variation.NextDouble() * 1.2f;
                drift = (float)variation.NextDouble() * 1.4f - .7f;
            }
            else { nextCue = 0; climb = 0f; }
        }

        // Undo only our own additive lean if the animator skipped a frame.
        private void Update() { RestoreChest(); }

        private void RestoreChest()
        {
            gripPose.Restore();
            if (leaned && chest && chest.localRotation == afterLean) chest.localRotation = beforeLean;
            if (leaned && head && head.localRotation == afterTilt) head.localRotation = beforeTilt;
            leaned = false;
        }

        private void OnDisable() { ResetPose(); }

        private void ResetPose()
        {
            RestoreChest();
            if (magazine) magazine.localPosition = home;
            pendingFlash = false;
            raised = 0f;
            shotTime = -10f;
            climb = 0f;
        }

        private void LateUpdate()
        {
            if (!player || !arm || !support || player.IsDead() || player.IsSwimming() ||
                player.IsAttached() || player.InEmote() || player.IsBlocking() || player.IsStaggering() ||
                player.InDodge() || player.IsTeleporting() || player.InCutscene() ||
                !Magazine.IsRifle(player.GetCurrentWeapon()))
            {
                ResetPose();
                return;
            }

            float age = Time.time - shotTime;
            if (age > .12f) climb = Mathf.MoveTowards(climb, 0f, Time.deltaTime * 10f);
            bool pointing = PistolAim.Held(player) || age < .22f;
            if (pendingFlash) raised = 1f;
            raised = Mathf.MoveTowards(raised, pointing ? 1f : 0f, Time.deltaTime * (pointing ? 9f : 6f));
            float aim = Mathf.SmoothStep(0f, 1f, raised);
            float kick = ArmPose.Ease(0f, .024f, age) - ArmPose.Ease(.032f, .10f, age);

            // Drive all reload tracks from the same clock as the magazine and HUD.
            bool loading = player == Player.m_localPlayer && Magazine.IsReloading(player.GetCurrentWeapon());
            float t = loading ? Magazine.ReloadProgress : 0f;
            float turn = ArmPose.Ease(0f, .20f, t) - ArmPose.Ease(.79f, 1f, t);
            float grasp = ArmPose.Ease(.02f, .22f, t) - ArmPose.Ease(.80f, .97f, t);
            // Close just before extraction. Release after seating for the palm tap.
            float hold = ArmPose.Ease(.14f, .23f, t) - ArmPose.Ease(.64f, .705f, t);
            float tap = ArmPose.Ease(.745f, .795f, t) - ArmPose.Ease(.795f, .86f, t);
            if (loading) ReloadFeedback.PlayCues(t, ref nextCue);

            var body = player.transform;
            var right = body.right;
            var up = Vector3.up;
            var look = player.GetLookDir();
            if (look.sqrMagnitude < .5f) look = body.forward;
            if (chest)
            {
                // Feet and root motion remain under Valheim's control.
                beforeLean = chest.localRotation;
                float brace = aim * (1f - turn);
                // Let the shoulders settle forward during a burst, with a small
                // reaction to each shot. Leave locomotion and the sight line alone.
                float burst = climb / 1.65f * brace;
                float twist = burst * (.65f + drift * kick);
                chest.rotation = Quaternion.AngleAxis(16f * turn + twist, up) *
                    Quaternion.AngleAxis(7f * brace + 1.3f * burst - (.55f + .45f * burst) * kick, right)
                    * chest.rotation;
                if (head)
                {
                    beforeTilt = head.localRotation;
                    head.rotation = Quaternion.AngleAxis(-13f * brace, body.forward) *
                        Quaternion.AngleAxis(.5f * brace, right) * head.rotation;
                    afterTilt = head.localRotation;
                }
                afterLean = chest.localRotation;
                leaned = true;
            }

            // Rotate about the butt plate, then solve for the wrist using the
            // actual attachment offset rather than an assumed hand length.
            var speed = Vector3.ProjectOnPlane(player.GetVelocity(), up).magnitude;
            movement = Mathf.MoveTowards(movement, Mathf.Clamp01(speed / 4f), Time.deltaTime * 5f);
            stride = (stride + Time.deltaTime * (5f + 3f * movement)) % (2f * Mathf.PI);
            var carry = body.rotation * Quaternion.Euler(14f + 1.6f * movement * Mathf.Sin(2f * stride),
                -36f + 2.2f * movement * Mathf.Sin(stride), 7f);
            var sight = Quaternion.LookRotation(look, up);
            var reload = body.rotation * Quaternion.Euler(-14f - 4.5f * tap, 29f, 26f);
            var rotation = Quaternion.Slerp(Quaternion.Slerp(carry, sight, aim), reload, turn)
                * Quaternion.Euler(-lift * kick - climb, drift * kick, .75f * kick);
            float ready = Mathf.Lerp(aim, .74f, turn);
            var butt = arm.position + body.forward * (.135f - .11f * ready)
                - up * (.115f - .15f * ready) - right * (.084f * ready)
                + (up * .012f - right * .016f) * (aim * (1f - turn))
                - rotation * Vector3.forward * (.029f * kick);
            if (NightguardFit.Worn(player, true))
                butt += body.forward * (.043f * ready) + right * (.018f * ready);
            var grip = butt - rotation * new Vector3(0f, .075f, -.314f);
            var correction = rotation * Quaternion.Inverse(transform.rotation);
            var goal = grip - correction * (transform.position - hand.position);
            ArmPose.Reach(arm, elbow, hand, goal, right * (.45f + .3f * ready) - up, 1f);
            hand.rotation = rotation * Quaternion.Inverse(transform.rotation) * hand.rotation;

            // Extract along the magazine well, sweep to the belt, then align
            // before the short seating stroke. The mesh uses the rifle origin.
            float extract = ArmPose.Ease(.23f, .32f, t) - ArmPose.Ease(.57f, .64f, t);
            float belt = ArmPose.Ease(.32f, .45f, t) - ArmPose.Ease(.48f, .57f, t);
            var seated = transform.TransformPoint(new Vector3(0f, -.10f, .145f));
            var withdrawn = seated + transform.TransformVector(new Vector3(0f, -.135f, .018f) * extract);
            var waist = support.position + body.forward * .22f - up * .46f + right * .14f;
            var magGrip = Vector3.Lerp(withdrawn, waist, belt);
            // Drop the palm clear of the ribbed underside before tapping the base.
            float windup = ArmPose.Ease(.65f, .745f, t) - ArmPose.Ease(.745f, .795f, t);
            var baseTap = magGrip - transform.up * (.055f * windup - .014f * tap);
            var palmOffset = transform.TransformVector(new Vector3(-.017f, .028f, .004f)) * hold;
            var target = Vector3.Lerp(transform.TransformPoint(new Vector3(.012f, .041f, .246f)), baseTap + palmOffset, grasp)
                - (right * .11f + up * .09f) * Mathf.Sin(Mathf.PI * grasp);
            var cradle = gripPose.Direction(transform, wrist, palm, hold);
            float freeHand = grasp * (1f - hold);
            var palmDir = Vector3.Slerp(cradle, (body.forward + right * .62f + up * .7f).normalized, freeHand);
            var wristGoal = target - palmDir * Vector3.Distance(wrist.position, palm.position);
            ArmPose.Reach(support, forearm, wrist, wristGoal, -right * (.25f + .8f * grasp) - up, 1f);
            ArmPose.Point(wrist, palm, target - wrist.position, 1f);
            gripPose.Apply(wrist, 1f - freeHand, hold);
            if (magazine)
            {
                // While detached, keep the mag with the palm even at maximum reach.
                var position = Vector3.Lerp(magGrip, palm.position - palmOffset, extract);
                magazine.localPosition = home + transform.InverseTransformVector(position - seated);
            }
            if (pendingFlash && muzzle) muzzle.Fire();
            if (pendingFlash && brass) brass.Eject(player.GetVelocity());
            pendingFlash = false;
        }
    }
}

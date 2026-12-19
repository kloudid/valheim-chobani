using UnityEngine;

namespace AllTheGunz
{
    // Only an equipped right-hand model can drive the player's arms.
    [DefaultExecutionOrder(1000)]
    public sealed partial class PistolPose : MonoBehaviour
    {
        private Player player;
        private Transform hand, elbow, shoulder, leftArm, leftElbow, leftHand, palm, chest, muzzle;
        private readonly PistolGrip support = new PistolGrip();
        private IronwatchBrass brass;
        private IronwatchMuzzle flash;
        private float raised, shotTime = -10f;
        private bool pendingShot, leaned;
        private Quaternion beforeLean, afterLean;

        private void Start()
        {
            player = GetComponentInParent<Player>();
            var gear = player ? player.GetVisEquipment() : null;
            if (!gear || !gear.m_rightHand || !transform.IsChildOf(gear.m_rightHand))
            {
                enabled = false;
                return;
            }
            hand = gear.m_rightHand.parent;
            elbow = hand ? hand.parent : null;
            shoulder = elbow ? elbow.parent : null;
            if (!shoulder || shoulder.name != "RightArm" || elbow.name != "RightForeArm" || hand.name != "RightHand")
            {
                enabled = false;
                return;
            }
            transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
            chest = shoulder.parent ? shoulder.parent.parent : null;
            if (chest && chest.name != "Spine2") chest = null;
            palm = gear.m_leftHand;
            leftHand = palm ? palm.parent : null;
            leftElbow = leftHand ? leftHand.parent : null;
            leftArm = leftElbow ? leftElbow.parent : null;
            if (leftArm && leftArm.name == "LeftArm") support.Bind(leftHand);
            else leftArm = null;
            CacheReloadParts();
            muzzle = transform.Find("Muzzle");
            if (player == Player.m_localPlayer)
            {
                if (muzzle) flash = muzzle.gameObject.AddComponent<IronwatchMuzzle>();
                brass = gameObject.AddComponent<IronwatchBrass>();
                brass.ConfigurePistol();
            }
        }

        internal void Fire()
        {
            pendingShot = true;
            shotTime = Time.time;
        }

        private void Update() { RestoreUpperBody(); }

        private void RestoreUpperBody()
        {
            support.Restore();
            if (leaned && chest && chest.localRotation == afterLean) chest.localRotation = beforeLean;
            leaned = false;
        }

        private void OnDisable() { ResetPose(); }

        private void ResetPose()
        {
            RestoreUpperBody();
            StopReloadPose();
            pendingShot = false;
            shotTime = -10f;
            raised = 0f;
        }

        private void LateUpdate()
        {
            var item = player ? player.GetCurrentWeapon() : null;
            if (!player || !hand || !Magazine.IsFirearm(item) || Magazine.IsRifle(item) ||
                player.IsDead() || player.IsSwimming() || player.IsAttached() || player.InEmote() ||
                player.IsBlocking() || player.IsStaggering() || player.InDodge() ||
                player.IsTeleporting() || player.InCutscene())
            {
                ResetPose();
                return;
            }

            if (reloadItem != null && (reloadItem != item || !Magazine.IsReloading(item))) StopReloadPose();
            float t = reloadItem != null ? Magazine.ReloadProgress : 0f;
            float lift = ArmPose.Ease(0f, .22f, t) - ArmPose.Ease(.775f, 1f, t);
            float age = Time.time - shotTime;
            bool aiming = PistolAim.Held(player) || age < .28f;
            if (pendingShot) raised = 1f;
            raised = Mathf.MoveTowards(raised, aiming ? 1f : 0f, Time.deltaTime * (aiming ? 9f : 5f));
            float aim = Mathf.SmoothStep(0f, 1f, raised);
            float kick = ArmPose.Ease(0f, .033f, age) - ArmPose.Ease(.04f, .17f, age);
            float settle = ArmPose.Ease(.10f, .15f, age) - ArmPose.Ease(.15f, .22f, age);
            bool free = leftArm && leftHand && palm && palm.childCount == 0;
            var body = player.transform;
            var right = body.right;
            var up = Vector3.up;
            var look = player.GetLookDir().normalized;
            if (look.sqrMagnitude < .5f) look = body.forward;

            if (chest)
            {
                beforeLean = chest.localRotation;
                chest.rotation = Quaternion.AngleAxis(12f * lift, up) *
                    Quaternion.AngleAxis((free ? 8f : 6f) * aim * (1f - lift) - 1.1f * kick, right) * chest.rotation;
                afterLean = chest.localRotation;
                leaned = true;
            }

            // One-handed low carry. Bring the grip toward centre only when
            // both arms can reach it. Keep the slide clear of the support palm.
            float walk = Mathf.Clamp01(player.GetVelocity().magnitude / 4f);
            float sway = walk * Mathf.Sin(Time.time * 8f);
            var carry = body.rotation * Quaternion.Euler(48f + 3f * sway, 9f, -7f);
            var sight = Quaternion.LookRotation(look, up) *
                Quaternion.Euler(-(free ? 10f : 12.5f) * kick + settle, .8f * kick, -2f * kick + .65f * settle);
            var rotation = Quaternion.Slerp(carry, sight, aim);
            var low = shoulder.position + body.forward * (.305f + .035f * sway) - up * .41f + right * .07f;
            var high = shoulder.position + look * ((free ? .615f : .61f) - .048f * kick)
                + up * ((free ? .065f : .045f) + .021f * kick) - right * (free ? .13f : .04f);
            var grip = Vector3.Lerp(low, high, aim);
            float seatTap = ArmPose.Ease(.70f, .75f, t) - ArmPose.Ease(.75f, .81f, t);
            // Make room for the magazine alongside the forearm. Bring the elbow
            // under the wrist as the pistol comes in, reducing sideways wrist bend.
            var work = shoulder.position + body.forward * .395f + right * .075f + up * (.15f + .012f * seatTap);
            grip = Vector3.Lerp(grip, work, lift);
            rotation = Quaternion.Slerp(rotation, body.rotation * Quaternion.Euler(-30f - 2f * seatTap, 25f, 15f), lift);
            var delta = rotation * Quaternion.Inverse(transform.rotation);
            var wristGoal = grip - delta * (transform.position - hand.position);
            float flare = .62f - (free ? .4f : .3f) * aim;
            if (free) flare += .065f * kick - .018f * settle;
            ArmPose.Reach(shoulder, elbow, hand, wristGoal, right * Mathf.Lerp(flare, .12f, lift) - up, 1f);
            hand.rotation = rotation * Quaternion.Inverse(transform.rotation) * hand.rotation;

            ApplyParts(item, t, age, aim, free);
            if (pendingShot) Visuals.PistolEffects(muzzle ? muzzle : transform, flash);
            if (pendingShot && brass) brass.Eject(player.GetVelocity());
            pendingShot = false;
        }
    }
}

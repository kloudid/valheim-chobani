using UnityEngine;

namespace AllTheGunz
{
    // Stowed instances only position the model. Only the right hand drives the arms.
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
            if (Stowed)
            {
                if (gear) BindHolster(gear);
                else enabled = false;
                return;
            }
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
            BindPouch();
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
            if (pouch && pouch.gameObject.activeSelf) pouch.gameObject.SetActive(false);
            RestoreUpperBody();
            StopReloadPose();
            pendingShot = false;
            shotTime = -10f;
            raised = 0f;
        }

        private void LateUpdate()
        {
            if (Stowed)
            {
                if (player) PlaceHolster();
                return;
            }
            var item = player ? player.GetCurrentWeapon() : null;
            bool shield = player && Items.HasNightguard(player);
            if (!player || !hand || !Magazine.IsFirearm(item) || Magazine.IsRifle(item) ||
                player.IsDead() || player.IsSwimming() || player.IsAttached() || player.InEmote() ||
                (player.IsBlocking() && !shield) || player.IsStaggering() || player.InDodge() ||
                player.IsTeleporting() || player.InCutscene())
            {
                ResetPose();
                return;
            }

            if (reloadItem != null && (reloadItem != item || !Magazine.IsReloading(item))) StopReloadPose();
            float t = reloadItem != null ? Magazine.ReloadProgress : 0f;
            float lift = ArmPose.Ease(0f, .22f, t) - ArmPose.Ease(.775f, 1f, t);
            float age = Time.time - shotTime;
            bool guarding = shield && player.IsBlocking();
            bool aiming = PistolAim.Held(player) || age < (guarding ? .35f : .28f);
            if (pendingShot) raised = 1f;
            raised = Mathf.MoveTowards(raised, aiming ? 1f : 0f, Time.deltaTime * (aiming ? 9f : 5f));
            float aim = Mathf.SmoothStep(0f, 1f, raised);
            float kick = ArmPose.Ease(0f, .033f, age) - ArmPose.Ease(.04f, .17f, age);
            float settle = ArmPose.Ease(.10f, .15f, age) - ArmPose.Ease(.15f, .22f, age);
            bool free = leftArm && leftHand && palm && palm.childCount == 0 && !shield;
            var body = player.transform;
            if (shield && spare) LocateBelt(body);
            else if (pouch && pouch.gameObject.activeSelf) pouch.gameObject.SetActive(false);
            var right = body.right;
            var up = Vector3.up;
            var look = player.GetLookDir().normalized;
            if (look.sqrMagnitude < .5f) look = body.forward;

            if (chest)
            {
                beforeLean = chest.localRotation;
                float lean = guarding ? 10f : (free ? 8f : 6f) * aim * (1f - lift);
                chest.rotation = Quaternion.AngleAxis((shield ? 3f : 12f) * lift, up) *
                    Quaternion.AngleAxis(lean - 1.1f * kick, right) * chest.rotation;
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
            if (shield)
            {
                high += right * .125f + look * .035f;
                if (guarding)
                    low = shoulder.position + body.forward * .23f - up * .21f - right * .035f;
            }
            var grip = Vector3.Lerp(low, high, aim);
            float seatTap = ArmPose.Ease(.70f, .75f, t) - ArmPose.Ease(.75f, .81f, t);
            // Make room for the magazine alongside the forearm. Bring the elbow
            // under the wrist as the pistol comes in, reducing sideways wrist bend.
            var work = shoulder.position + body.forward * .395f + right * .075f + up * (.15f + .012f * seatTap);
            var workRotation = body.rotation * Quaternion.Euler(-30f - 2f * seatTap, 25f, 15f);
            if (shield && reloadItem != null)
            {
                // Dock at the belt inside the shield. Lift the pistol clear of
                // the retained magazine and press down onto the next one.
                lift = ArmPose.Ease(0f, .25f, t) - ArmPose.Ease(.76f, 1f, t);
                workRotation = (spare ? beltRotation : body.rotation * Quaternion.Euler(0f, 8f, 0f))
                    * Quaternion.Euler(-14f, 0f, 0f);
                var belt = body.position + right * .225f + body.forward * .215f;
                belt.y = shoulder.position.y - .43f;
                if (spare) belt = BeltStation(t);
                work = belt + workRotation * (BeltTravel(t) - MagazineSeat);
            }
            grip = Vector3.Lerp(grip, work, lift);
            rotation = Quaternion.Slerp(rotation, workRotation, lift);
            var delta = rotation * Quaternion.Inverse(transform.rotation);
            var wristGoal = grip - delta * (transform.position - hand.position);
            float flare = .62f - (free ? .4f : .3f) * aim;
            if (free) flare += .065f * kick - .018f * settle;
            ArmPose.Reach(shoulder, elbow, hand, wristGoal, right * Mathf.Lerp(flare, .12f, lift) - up, 1f);
            hand.rotation = rotation * Quaternion.Inverse(transform.rotation) * hand.rotation;

            ApplyParts(item, t, age, aim, free, shield);
            if (pendingShot) Visuals.PistolEffects(muzzle ? muzzle : transform, flash);
            if (pendingShot && brass) brass.Eject(player.GetVelocity());
            pendingShot = false;
        }
    }
}

using UnityEngine;

namespace AllTheGunz
{
    public sealed partial class PistolPose
    {
        private ItemDrop.ItemData reloadItem;
        private Transform magPart, slidePart;
        private Vector3 magHome, slideHome;
        private int nextCue;

        private void CacheReloadParts()
        {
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
        }

        private void StopReloadPose()
        {
            if (exchanged) returnSlot = -returnSlot;
            exchanged = false;
            if (magPart) magPart.localPosition = magHome;
            if (slidePart) slidePart.localPosition = slideHome;
            reloadItem = null;
        }

        private static readonly Vector3 MagazineSeat = new Vector3(0f, -.053f, -.013f);

        private static Vector3 BeltTravel(float t)
        {
            float extract = ArmPose.Ease(.25f, .38f, t) - ArmPose.Ease(.51f, .64f, t);
            float press = ArmPose.Ease(.51f, .64f, t) - ArmPose.Ease(.69f, .75f, t);
            return new Vector3(0f, 1f, .25f) * (.125f * extract + .026f * press);
        }

        private void ApplyParts(ItemDrop.ItemData item, float t, float age, float aim, bool free, bool shield)
        {
            // Keep the slide back after the last shot until the magazine is seated.
            float cycle = ArmPose.Ease(0f, .022f, age) - ArmPose.Ease(.05f, .122f, age);
            float rack = ArmPose.Ease(.68f, .75f, t) - ArmPose.Ease(.75f, .795f, t);
            bool empty = player == Player.m_localPlayer && Magazine.Ready(item, Magazine.Capacity(item)) == 0;
            if (empty) rack = ArmPose.Ease(0f, .022f, age) * (1f - ArmPose.Ease(.75f, .795f, t));
            if (slidePart) slidePart.localPosition = slideHome + Vector3.back * (.039f * Mathf.Max(cycle, rack));
            if (reloadItem != null) ReloadFeedback.PlayCues(t, ref nextCue);
            if (shield)
            {
                // Counter the pistol's travel so the magazine stays at the belt.
                if (spare) PlacePouch(t);
                else if (magPart) magPart.localPosition = magHome - BeltTravel(t);
                return;
            }

            float pull = ArmPose.Ease(.25f, .355f, t) - ArmPose.Ease(.54f, .64f, t);
            float dip = ArmPose.Ease(.38f, .45f, t) - ArmPose.Ease(.45f, .52f, t);
            float reach = ArmPose.Ease(.015f, .22f, t) - ArmPose.Ease(.755f, .96f, t);
            float cup = ArmPose.Ease(.64f, .71f, t);
            float hold = ArmPose.Ease(.14f, .23f, t) * (1f - .56f * cup);
            float windup = ArmPose.Ease(.64f, .70f, t) - ArmPose.Ease(.70f, .75f, t);
            var body = player.transform;
            var seat = transform.TransformPoint(MagazineSeat);
            // Stop just short on insertion. The palm drives the last 12 mm home
            // on the existing seating tap, before the slide returns.
            float press = free ? ArmPose.Ease(.54f, .64f, t) - ArmPose.Ease(.70f, .75f, t) : 0f;
            var mag = seat + transform.TransformVector(new Vector3(0f, -1f, -.25f)) * (.15f * pull + .012f * press);
            if (free)
            {
                // Clear the grip along its axis first. Show the tube on the
                // camera-facing side, then realign before it enters the grip.
                float clear = ArmPose.Ease(.318f, .38f, t) - ArmPose.Ease(.52f, .575f, t);
                var belt = body.position + body.forward * .32f + body.right * .15f;
                belt.y = leftArm.position.y - .255f;
                mag = Vector3.Lerp(mag + body.right * (.075f * clear), belt, dip);
                float weight = Mathf.Lerp(aim, 1f, reach);
                if (weight > 0f)
                {
                    // Wrap the firing hand below the trigger guard. During reload,
                    // follow the baseplate, close on the tube, then tap from below.
                    var rest = transform.TransformPoint(new Vector3(-.036f, -.024f, .032f));
                    var offset = transform.TransformVector(new Vector3(-.019f * (1f - cup),
                        -.006f * pull - .015f * cup - .022f * windup, -.0015f * pull));
                    var arc = Vector3.Lerp(body.right * .08f + Vector3.up * .06f,
                        body.right * .018f + Vector3.up * .012f, cup);
                    var target = Vector3.Lerp(rest, mag + offset, reach)
                        - arc * Mathf.Sin(Mathf.PI * reach);
                    support.Solve(leftArm, leftElbow, leftHand, palm, transform, target,
                        -body.right * (.2f + .51f * reach) - Vector3.up, weight, reach, hold, cup);
                    // An unreachable hand target must not leave the magazine floating.
                    mag = Vector3.Lerp(mag, palm.position - offset, clear);
                }
            }
            if (magPart) magPart.localPosition = magHome + transform.InverseTransformVector(mag - seat);
        }
    }
}

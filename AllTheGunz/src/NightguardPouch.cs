using UnityEngine;

namespace AllTheGunz
{
    public sealed partial class PistolPose
    {
        // The pouch lives under the equipped model for automatic cleanup. Its
        // world pose is reapplied after the wrist solver moves the pistol.
        private Transform pouch, spare, hips;
        private Vector3 beltOrigin;
        private Quaternion beltRotation;
        private float returnSlot = -1f;
        private bool exchanged;
        [SerializeField] internal bool Stowed;

        private static Transform FindHips(Transform bone)
        {
            for (; bone; bone = bone.parent)
                if (bone.name == "Hips") return bone;
            return null;
        }

        private void BindHolster(VisEquipment gear)
        {
            // Move the entire tracked instance so unequipping also removes
            // the leather rig. Never move a shared equipment socket.
            hips = FindHips(transform.parent) ?? FindHips(gear.m_rightHand);
            if (hips) transform.SetParent(hips, true);
            pouch = transform.Find("NightguardPouch");
            if (pouch)
            {
                var pockets = pouch.Find("Pockets");
                if (pockets && pouch.Find("Holster")) pockets.gameObject.SetActive(false);
                else pouch = null; // Older bundle with no separate holster mesh.
            }
            PlaceHolster();
            if (player == Player.m_localPlayer)
                Debug.Log("[AllTheGunz] Pistol carry on " + transform.parent.name +
                    ", leather holster " + (pouch ? "active" : "unavailable"));
        }

        private void PlaceHolster()
        {
            var body = player.transform;
            LocateBelt(body);
            // Positive pitch points the pistol's +Z muzzle down. Its slide
            // sits between the leather side panels with the grip exposed.
            var origin = waist + body.rotation * new Vector3(.22f, .055f, -.11f);
            transform.SetPositionAndRotation(origin, body.rotation * Quaternion.Euler(90f, 0f, 0f));
            if (!pouch) return;
            pouch.SetPositionAndRotation(beltOrigin, beltRotation);
            if (!pouch.gameObject.activeSelf) pouch.gameObject.SetActive(true);
        }

        private void BindPouch()
        {
            pouch = transform.Find("NightguardPouch");
            if (!pouch || !magPart) return;
            var holster = pouch.Find("Holster");
            if (holster) holster.gameObject.SetActive(false);
            hips = FindHips(shoulder);
            spare = Object.Instantiate(magPart, pouch, false);
            spare.name = "Spare magazine";
            spare.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        }

        private Vector3 waist;

        private void LocateBelt(Transform body)
        {
            waist = hips ? hips.position : body.TransformPoint(Vector3.up * 1.01f);
            // Raise the holster and both reload stations together above the thigh plates.
            waist += body.up * (NightguardFit.Worn(player, false) ? .112f : .04f);
            beltRotation = body.rotation * Quaternion.Euler(0f, 65f, 0f);
            beltOrigin = waist + beltRotation * Vector3.forward * .24f;
        }

        private Vector3 BeltStation(float t)
        {
            // Move across the 80 mm gap only while the pistol is clear of both magazines.
            float slide = ArmPose.Ease(.38f, .51f, t);
            return beltOrigin + beltRotation * Vector3.right * (.04f * returnSlot * (1f - 2f * slide));
        }

        private void PlacePouch(float t)
        {
            pouch.SetPositionAndRotation(beltOrigin, beltRotation);
            if (!pouch.gameObject.activeSelf) pouch.gameObject.SetActive(true);
            // Swap identical meshes at full clearance. Both slots stay occupied
            // during the handoff, with no inventory objects created or consumed.
            exchanged = t >= .445f;
            float slot = exchanged ? -returnSlot : returnSlot;
            spare.localPosition = Vector3.left * (.04f * slot) + spare.localRotation * (magHome - MagazineSeat);
            if (t >= .25f && t <= .75f)
            {
                var dock = pouch.TransformPoint(Vector3.right * (.04f * slot));
                magPart.localPosition = magHome + transform.InverseTransformPoint(dock) - MagazineSeat;
            }
            else magPart.localPosition = magHome;
        }
    }
}

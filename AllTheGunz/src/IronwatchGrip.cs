using System.Collections.Generic;
using UnityEngine;

namespace AllTheGunz
{
    // The stock player rig points local Y along each finger and local Z
    // through the palm. Cache the joints once per equipped rifle.
    internal sealed class IronwatchGrip
    {
        private sealed class Joint
        {
            internal Transform bone;
            internal Quaternion target, magazine, before, applied;
        }

        private readonly List<Joint> joints = new List<Joint>(16);
        private bool posed;

        internal void Bind(Transform wrist)
        {
            joints.Add(new Joint { bone = wrist });
            BindFinger(wrist, "Index", 39f, 53f, 42f, -3f, new Vector3(49f, 64f, 38f));
            BindFinger(wrist, "Middle", 41f, 55f, 43f, 0f, new Vector3(52f, 68f, 41f));
            BindFinger(wrist, "Ring", 43f, 55f, 45f, 1f, new Vector3(54f, 69f, 43f));
            BindFinger(wrist, "Pinky", 46f, 52f, 41f, 4f, new Vector3(57f, 65f, 40f));
            BindFinger(wrist, "Thumb", 34f, 18f, 14f, -48f, new Vector3(47f, 28f, 20f));
        }

        private void BindFinger(Transform wrist, string finger, float first, float second,
            float third, float spread, Vector3 curl)
        {
            var parent = wrist;
            for (int i = 1; i <= 3; ++i)
            {
                var bone = parent.Find("LeftHand" + finger + i);
                if (!bone) break;
                joints.Add(new Joint {
                    bone = bone,
                    magazine = Quaternion.Euler(curl[i - 1], 0f, i == 1 ? spread : 0f),
                    target = Quaternion.Euler(i == 1 ? first : i == 2 ? second : third,
                        0f, i == 1 ? spread : 0f)
                });
                parent = bone;
            }
        }

        internal Vector3 Direction(Transform rifle, Transform wrist, Transform palm, float hold)
        {
            // Seat the palm under the ribs, with the thumb toward the muzzle.
            var across = rifle.TransformDirection(new Vector3(1f, .16f, .34f)).normalized;
            var normal = Vector3.ProjectOnPlane(rifle.up, across).normalized;
            // Rotate the palm onto the left face of the magazine. Fingers
            // run toward its front edge and curl around the narrow side.
            var wrap = Quaternion.LookRotation(rifle.right, rifle.forward);
            joints[0].target = Quaternion.Slerp(Quaternion.LookRotation(normal, across), wrap, hold);
            return joints[0].target * wrist.InverseTransformDirection(palm.position - wrist.position).normalized;
        }

        internal void Apply(Transform wrist, float weight, float hold)
        {
            if (weight <= 0f) return;
            foreach (var joint in joints)
            {
                joint.before = joint.bone.localRotation;
                var goal = joint.bone == wrist ? Quaternion.Inverse(wrist.parent.rotation) * joint.target
                    : Quaternion.Slerp(joint.target, joint.magazine, hold);
                joint.bone.localRotation = Quaternion.Slerp(joint.before, goal, weight);
                joint.applied = joint.bone.localRotation;
            }
            posed = true;
        }

        // Release the pose before the next animator pass and on weapon changes.
        internal void Restore()
        {
            if (!posed) return;
            foreach (var joint in joints)
                if (joint.bone && joint.bone.localRotation == joint.applied)
                    joint.bone.localRotation = joint.before;
            posed = false;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace AllTheGunz
{
    // Independent of the rifle grip. Left-hand local +Y follows the fingers,
    // +Z points out through the palm and +X points toward the thumb.
    internal sealed class PistolGrip
    {
        private sealed class Joint
        {
            internal Transform bone;
            internal Quaternion brace, wrap, open, previous, applied;
        }

        private readonly List<Joint> joints = new List<Joint>(16);
        private bool posed;

        internal void Bind(Transform wrist)
        {
            joints.Add(new Joint { bone = wrist });
            // Thumb stays forward below the slide, fingers curl over the right knuckles.
            Finger(wrist, "Thumb", -20f, new Vector3(12, 9, 8), new Vector3(38, 26, 16));
            Finger(wrist, "Index", -2f, new Vector3(32, 51, 35), new Vector3(52, 65, 39));
            Finger(wrist, "Middle", 0f, new Vector3(37, 57, 39), new Vector3(55, 69, 43));
            Finger(wrist, "Ring", 1f, new Vector3(41, 61, 42), new Vector3(57, 72, 46));
            Finger(wrist, "Pinky", 3f, new Vector3(47, 63, 45), new Vector3(60, 70, 45));
        }

        private void Finger(Transform parent, string name, float spread, Vector3 brace, Vector3 wrap)
        {
            for (int i = 0; i < 3; ++i)
            {
                parent = parent.Find("LeftHand" + name + (i + 1));
                if (!parent) break;
                float angle = i == 0 ? spread : 0f;
                joints.Add(new Joint {
                    bone = parent,
                    brace = Quaternion.Euler(brace[i], 0, angle),
                    wrap = Quaternion.Euler(wrap[i], 0, angle * 1.6f),
                    open = Quaternion.Euler(12f, 0, angle)
                });
            }
        }

        internal void Solve(Transform arm, Transform elbow, Transform wrist, Transform palm,
            Transform pistol, Vector3 target, Vector3 pole, float weight, float reach, float hold, float tap)
        {
            // Rotate the palm around the grip, then cup the magazine base for seating.
            var brace = Quaternion.LookRotation(new Vector3(.79f, .15f, -.59f), new Vector3(.74f, -.06f, 1f));
            var wrap = Quaternion.LookRotation(Vector3.right, new Vector3(0f, .24f, 1f));
            var cup = Quaternion.LookRotation(Vector3.up, new Vector3(.82f, 0f, .55f));
            // Return directly from the seating pose without twisting back through the magazine grip.
            var rotation = pistol.rotation * Quaternion.Slerp(brace, Quaternion.Slerp(wrap, cup, tap), reach);
            var localPalm = Quaternion.Inverse(wrist.rotation) * (palm.position - wrist.position);
            ArmPose.Reach(arm, elbow, wrist, target - rotation * localPalm, pole, weight);
            foreach (var joint in joints)
            {
                joint.previous = joint.bone.localRotation;
                var goal = joint.bone == wrist ? Quaternion.Inverse(elbow.rotation) * rotation :
                    Quaternion.Slerp(joint.brace, Quaternion.Slerp(joint.open, joint.wrap, hold), reach);
                joint.bone.localRotation = Quaternion.Slerp(joint.previous, goal, weight);
                joint.applied = joint.bone.localRotation;
            }
            posed = true;
        }

        internal void Restore()
        {
            if (!posed) return;
            foreach (var joint in joints)
                if (joint.bone && joint.bone.localRotation == joint.applied)
                    joint.bone.localRotation = joint.previous;
            posed = false;
        }
    }
}

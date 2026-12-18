using UnityEngine;

namespace AllTheGunz
{
    internal static class ArmPose
    {
        internal static void Point(Transform joint, Transform child, Vector3 direction, float weight)
        {
            var delta = Quaternion.FromToRotation(child.position - joint.position, direction);
            joint.rotation = Quaternion.Slerp(Quaternion.identity, delta, weight) * joint.rotation;
        }

        internal static float Ease(float start, float end, float time)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
        }

        // Solve in world space using this avatar's bone lengths. The elbow pole
        // selects a bend direction, and unreachable goals never stretch the rig.
        internal static void Reach(Transform upper, Transform lower, Transform wrist,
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
    }
}

using UnityEngine;

namespace AllTheGunz
{
    // Two continuous leather loops in one mesh, owned by the back instance.
    // The end rings follow the mounting bars while the middle follows the torso.
    internal sealed class NightguardHarness
    {
        private const int Rings = 14;
        private readonly Transform shield;
        private readonly Mesh mesh;
        private readonly Vector3[] vertices = new Vector3[2 * Rings * 4];
        private readonly Vector3[] path = new Vector3[Rings];

        internal NightguardHarness(Transform panel, Material leather)
        {
            shield = panel;
            var straps = new GameObject("Nightguard shoulder straps");
            straps.transform.SetParent(panel, false);
            mesh = new Mesh { name = "Nightguard leather harness" };
            mesh.MarkDynamic();
            var uv = new Vector2[vertices.Length];
            var indices = new int[2 * (Rings - 1) * 4 * 6];
            int cursor = 0;
            for (int ring = 0; ring < 2 * Rings; ++ring)
            for (int side = 0; side < 4; ++side)
            {
                int a = 4 * ring + side;
                int b = 4 * ring + (side + 1) % 4;
                uv[a] = new Vector2(side == 0 || side == 3 ? 0f : 1f, (ring % Rings) * .7f);
                if (ring % Rings == Rings - 1) continue;
                // Conversion into the mirrored shield reverses winding.
                indices[cursor++] = a;
                indices[cursor++] = a + 4;
                indices[cursor++] = b;
                indices[cursor++] = b;
                indices[cursor++] = a + 4;
                indices[cursor++] = b + 4;
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
            straps.AddComponent<MeshFilter>().sharedMesh = mesh;
            straps.AddComponent<MeshRenderer>().sharedMaterial = leather;
        }

        internal void Fit(Transform body, Transform left, Transform right, bool armored)
        {
            var toBody = body.worldToLocalMatrix * shield.localToWorldMatrix;
            var toShield = shield.worldToLocalMatrix * body.localToWorldMatrix;
            var l = body.InverseTransformPoint(left.position);
            var r = body.InverseTransformPoint(right.position);
            var middle = (l + r) * .5f;
            var across = (r - l).normalized;
            var front = Vector3.Cross(across, Vector3.up).normalized;
            FitLoop(0, -1f, middle, across, front, toBody, toShield, armored);
            FitLoop(Rings * 4, 1f, middle, across, front, toBody, toShield, armored);
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void FitLoop(int offset, float sign, Vector3 centre, Vector3 across,
            Vector3 front, Matrix4x4 toBody, Matrix4x4 toShield, bool armored)
        {
            // Nightguard's mirrored Z scale puts the mounting bars on the
            // wearer side. Its local X runs opposite the player's right.
            var outward = across * sign;
            var shoulder = centre + outward * .146f;
            var ribs = centre + Vector3.down * .28f - front * Mathf.Clamp(centre.z * .55f, 0f, .14f);
            path[0] = toBody.MultiplyPoint3x4(new Vector3(-sign * .20f, .13f, .022f));
            var rear = shoulder - front * .13f + Vector3.up * .035f;
            path[1] = Vector3.Lerp(path[0], rear, .55f) - Vector3.up * .014f;
            path[2] = rear;
            path[3] = shoulder - front * .065f + Vector3.up * .099f;
            path[4] = shoulder + front * .025f + Vector3.up * .112f;
            path[5] = shoulder + front * .12f + Vector3.up * .055f;
            path[6] = Vector3.Lerp(shoulder, ribs + outward * .15f, .4f) + front * .17f;
            path[7] = ribs + outward * .183f + front * .112f;
            path[8] = ribs + outward * .211f + front * .025f - Vector3.up * .038f;
            path[9] = ribs + outward * .207f - front * .074f - Vector3.up * .052f;
            if (armored)
            {
                for (int i = 2; i <= 5; ++i) path[i] += Vector3.up * .035f;
                path[2] -= front * .066f;
                path[5] += front * .065f;
                path[6] += front * .084f;
                path[7] += front * .069f;
                for (int i = 7; i <= 9; ++i) path[i] += outward * .044f;
            }
            path[13] = toBody.MultiplyPoint3x4(new Vector3(-sign * .20f, -.21f, .022f));
            // Round the rib cage and lift into the lower stud. Take up slack
            // as the shield moves away instead of stretching a horizontal bar.
            float span = Vector3.Distance(path[9], path[13]);
            float sag = Mathf.Lerp(.052f, .016f, ArmPose.Ease(.14f, .42f, span));
            for (int i = 1; i < 4; ++i)
            {
                float t = i * .25f;
                path[9 + i] = Vector3.Lerp(path[9], path[13], t)
                    - (Vector3.up * sag + outward * .018f) * (4f * t * (1f - t));
            }
            for (int i = 0; i < Rings; ++i)
            {
                var along = (path[Mathf.Min(i + 1, Rings - 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                var axis = Vector3.Lerp(across, Vector3.down * sign, ArmPose.Ease(5, 8, i));
                float padding = ArmPose.Ease(1, 3, i) * (1f - ArmPose.Ease(5, 8, i));
                var width = Vector3.ProjectOnPlane(axis, along).normalized * (.024f + .007f * padding);
                var thickness = Vector3.Cross(along, width).normalized * .005f;
                vertices[offset++] = toShield.MultiplyPoint3x4(path[i] - width - thickness);
                vertices[offset++] = toShield.MultiplyPoint3x4(path[i] + width - thickness);
                vertices[offset++] = toShield.MultiplyPoint3x4(path[i] + width + thickness);
                vertices[offset++] = toShield.MultiplyPoint3x4(path[i] - width + thickness);
            }
        }

        internal void Dispose() { Object.Destroy(mesh); }
    }
}

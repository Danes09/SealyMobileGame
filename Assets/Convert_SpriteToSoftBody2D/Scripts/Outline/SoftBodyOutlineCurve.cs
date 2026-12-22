using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    public static class SoftBodyOutlineCurve
    {
        /// <summary>Bakes the rest contour relative to the ring's smooth interpolating curve.</summary>
        public static Vector2[] Bake(Vector2[] contour, int ringCount, int subdivisions, float tension)
        {
            int sampleCount = ringCount * subdivisions;
            if (contour == null)
            {
                contour = new Vector2[sampleCount];
                for (int i = 0; i < sampleCount; i++)
                {
                    float angle = 2f * Mathf.PI * i / sampleCount;
                    contour[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
            }

            var offsets = new Vector2[sampleCount];
            for (int ring = 0; ring < ringCount; ring++)
            {
                int first = ring * subdivisions;
                Vector2 previous = contour[((ring + ringCount - 1) % ringCount) * subdivisions];
                Vector2 start = contour[first];
                Vector2 end = contour[((ring + 1) % ringCount) * subdivisions];
                Vector2 next = contour[((ring + 2) % ringCount) * subdivisions];
                Vector2 axis = end - start;
                float lengthSquared = axis.sqrMagnitude;
                if (lengthSquared <= Mathf.Epsilon)
                    continue;

                Vector2 normal = Vector2.Perpendicular(axis);
                var curve = new SegmentCurve(previous, start, end, next, tension);
                for (int sample = 1; sample < subdivisions; sample++)
                {
                    Vector2 residual = contour[first + sample] - (Vector2)curve.Evaluate(sample / (float)subdivisions);
                    // Dimensionless offsets rotate and stretch with the live chord.
                    offsets[first + sample] = new Vector2(Vector2.Dot(residual, axis), Vector2.Dot(residual, normal)) / lengthSquared;
                }
            }
            return offsets;
        }

        /// <summary>Evaluates one deformed segment using its baked contour offsets.</summary>
        public static void WriteSegment(Vector3 previous, Vector3 start, Vector3 end, Vector3 next,
            Vector2[] offsets, int segment, int subdivisions, float tension, Matrix4x4 localToWorld, Vector3[] output)
        {
            int first = segment * subdivisions;
            var curve = new SegmentCurve(previous, start, end, next, tension);
            Vector3 axis = end - start;
            Vector3 normal = new Vector3(-axis.y, axis.x, 0f);
            output[first] = localToWorld.MultiplyPoint3x4(start);
            for (int sample = 1; sample < subdivisions; sample++)
            {
                Vector2 offset = offsets[first + sample];
                Vector3 position = curve.Evaluate(sample / (float)subdivisions) + axis * offset.x + normal * offset.y;
                output[first + sample] = localToWorld.MultiplyPoint3x4(position);
            }
        }

        private readonly struct SegmentCurve
        {
            private readonly Vector3 start;
            private readonly Vector3 linear;
            private readonly Vector3 quadratic;
            private readonly Vector3 cubic;

            public SegmentCurve(Vector3 previous, Vector3 start, Vector3 end, Vector3 next, float tension)
            {
                this.start = start;
                float tangentScale = 0.5f * (1f - tension);
                linear = (end - previous) * tangentScale;
                Vector3 endTangent = (next - start) * tangentScale;
                Vector3 delta = end - start;
                quadratic = 3f * delta - 2f * linear - endTangent;
                cubic = -2f * delta + linear + endTangent;
            }

            public Vector3 Evaluate(float t) => start + t * (linear + t * (quadratic + t * cubic));
        }
    }
}

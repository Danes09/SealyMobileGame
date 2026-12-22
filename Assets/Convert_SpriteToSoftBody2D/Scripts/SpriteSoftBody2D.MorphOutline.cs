using System.Collections.Generic;
using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    public partial class SpriteSoftBody2D
    {
        private const float MorphOutlineTolerance = 0.00001f;
        private const float MorphRadiusCalibrationMultiplier = 1.2f;
        private const int MorphContourResolution = 96;
        private const int MorphContourPaddingCells = 2;

        private Vector2[] _morphSourceOutline;
        private Vector2[] _morphLiveOutline;
        private Vector2[] _morphRestDisplacements;
        private int[] _morphOutlineBindingEdges;
        private float[] _morphOutlineBindingWeights;
        private float[] _morphContourDistances;
        private bool _morphContourDirty = true;
        private float _morphContourOuterOffset = float.NaN;

        private void ClearMorphOutline()
        {
            _morphSourceOutline = null;
            _morphLiveOutline = null;
            _morphRestDisplacements = null;
            _morphOutlineBindingEdges = null;
            _morphOutlineBindingWeights = null;
            _morphContourDistances = null;
            _morphContourDirty = true;
        }

        /// <summary>
        /// Retains the sprite's full primary Physics Shape, rather than reducing the boundary
        /// to the physics ring's point count. Without a usable shape, uses the spawn ring.
        /// All positions are centroid-relative local coordinates, like the deformation handles.
        /// </summary>
        private void BuildMorphOutline(Vector2[] spawnPositions)
        {
            _morphSourceOutline = null;
            _morphLiveOutline = null;
            _morphContourDirty = true;
            if (spawnPositions == null || spawnPositions.Length < 3) return;

            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            Sprite sprite = spriteRenderer != null ? spriteRenderer.sprite : null;
            List<Vector2> primaryShape = null;
            if (sprite != null)
            {
                var shape = new List<Vector2>();
                float longestPerimeter = 0f;
                for (int shapeIndex = 0; shapeIndex < sprite.GetPhysicsOutlineCount(); shapeIndex++)
                {
                    shape.Clear();
                    sprite.GetPhysicsOutline(shapeIndex, shape);
                    float perimeter = PolyPerimeter(shape);
                    if (shape.Count < 3 || perimeter <= longestPerimeter) continue;
                    longestPerimeter = perimeter;
                    primaryShape = new List<Vector2>(shape);
                }
            }

            if (primaryShape != null)
            {
                _morphSourceOutline = new Vector2[primaryShape.Count];
                for (int vertexIndex = 0; vertexIndex < primaryShape.Count; vertexIndex++)
                    _morphSourceOutline[vertexIndex] =
                        (primaryShape[vertexIndex] - _outlineCentroid) * outlineScale + outlineOffset;
            }
            else
            {
                _morphSourceOutline = (Vector2[])spawnPositions.Clone();
            }

            int vertexCount = _morphSourceOutline.Length;
            _morphLiveOutline = new Vector2[vertexCount];
            _morphRestDisplacements = new Vector2[spawnPositions.Length];
            _morphOutlineBindingEdges = new int[vertexCount];
            _morphOutlineBindingWeights = new float[vertexCount];

            // Bind each source vertex to its closest spawn edge. Interpolated rest-anchor
            // displacement preserves the detailed contour while following animated bones.
            for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
            {
                float closestDistanceSquared = float.PositiveInfinity;
                for (int edgeIndex = 0; edgeIndex < spawnPositions.Length; edgeIndex++)
                {
                    Vector2 edgeStart = spawnPositions[edgeIndex];
                    Vector2 edge = spawnPositions[(edgeIndex + 1) % spawnPositions.Length] - edgeStart;
                    float weight = edge.sqrMagnitude > MorphOutlineTolerance * MorphOutlineTolerance
                        ? Mathf.Clamp01(Vector2.Dot(_morphSourceOutline[vertexIndex] - edgeStart, edge) / edge.sqrMagnitude)
                        : 0f;
                    float distanceSquared = (_morphSourceOutline[vertexIndex] - edgeStart - edge * weight).sqrMagnitude;
                    if (distanceSquared >= closestDistanceSquared) continue;
                    closestDistanceSquared = distanceSquared;
                    _morphOutlineBindingEdges[vertexIndex] = edgeIndex;
                    _morphOutlineBindingWeights[vertexIndex] = weight;
                }
            }
            RefreshMorphOutline(spawnPositions, false);
        }

        /// <summary>Updates the shared local-space contour from live rest anchors, never from the jiggling physics ring.</summary>
        private void RefreshMorphOutline(Vector2[] spawnPositions, bool followRestAnchors)
        {
            if (_morphSourceOutline == null || spawnPositions == null) return;
            for (int pointIndex = 0; pointIndex < spawnPositions.Length; pointIndex++)
            {
                bool hasRestAnchor = followRestAnchors && restPoints != null
                    && pointIndex < restPoints.Length && restPoints[pointIndex] != null;
                _morphRestDisplacements[pointIndex] = hasRestAnchor
                    ? (Vector2)transform.InverseTransformPoint(restPoints[pointIndex].transform.position)
                        - _outlineCentroid - spawnPositions[pointIndex]
                    : Vector2.zero;
            }
            for (int vertexIndex = 0; vertexIndex < _morphSourceOutline.Length; vertexIndex++)
            {
                int edgeIndex = _morphOutlineBindingEdges[vertexIndex];
                int nextIndex = (edgeIndex + 1) % spawnPositions.Length;
                Vector2 livePosition = _morphSourceOutline[vertexIndex]
                    + Vector2.Lerp(_morphRestDisplacements[edgeIndex], _morphRestDisplacements[nextIndex],
                        _morphOutlineBindingWeights[vertexIndex]);
                if ((_morphLiveOutline[vertexIndex] - livePosition).sqrMagnitude > 0f)
                    _morphContourDirty = true;
                _morphLiveOutline[vertexIndex] = livePosition;
            }
        }

        /// <summary>
        /// Tests distance from the continuous contour. Negative distance is inside the sprite.
        /// Interior lattice handles belong inside the core, so only ring handles use the inner limit.
        /// </summary>
        private bool IsWithinMorphOutline(Vector2 localPosition, bool isInteriorPoint)
        {
            if (_morphLiveOutline == null || _morphLiveOutline.Length < 3) return true;
            float signedDistance = GetMorphOutlineSignedDistance(localPosition);
            if (signedDistance > Mathf.Max(0f, morphOuterOffset) + MorphOutlineTolerance) return false;
            return isInteriorPoint || morphInnerOffset <= 0f
                || signedDistance >= -morphInnerOffset - MorphOutlineTolerance;
        }

        private float GetMorphOutlineSignedDistance(Vector2 localPosition)
        {
            float distanceSquared = float.PositiveInfinity;
            for (int vertexIndex = 0; vertexIndex < _morphLiveOutline.Length; vertexIndex++)
            {
                Vector2 edgeStart = _morphLiveOutline[vertexIndex];
                Vector2 edge = _morphLiveOutline[(vertexIndex + 1) % _morphLiveOutline.Length] - edgeStart;
                float weight = edge.sqrMagnitude > MorphOutlineTolerance * MorphOutlineTolerance
                    ? Mathf.Clamp01(Vector2.Dot(localPosition - edgeStart, edge) / edge.sqrMagnitude)
                    : 0f;
                distanceSquared = Mathf.Min(distanceSquared, (localPosition - edgeStart - edge * weight).sqrMagnitude);
            }
            float distance = Mathf.Sqrt(distanceSquared);
            return IsInsidePolygon(localPosition, _morphLiveOutline) ? -distance : distance;
        }

        /// <summary>
        /// Draws isocontours of the same signed-distance field used by the runtime test.
        /// Unlike radial vertex offsets, this also handles concave shapes and disappearing inner cores.
        /// The preview is grid-approximated; runtime checks use exact point-to-segment distance.
        /// </summary>
        private void DrawMorphOutlineContours()
        {
            if (_morphLiveOutline == null || _morphLiveOutline.Length < 3) return;
            Vector2 minimum = _morphLiveOutline[0];
            Vector2 maximum = minimum;
            for (int vertexIndex = 1; vertexIndex < _morphLiveOutline.Length; vertexIndex++)
            {
                minimum = Vector2.Min(minimum, _morphLiveOutline[vertexIndex]);
                maximum = Vector2.Max(maximum, _morphLiveOutline[vertexIndex]);
            }
            float outerOffset = Mathf.Max(0f, morphOuterOffset);
            float longestSide = Mathf.Max(maximum.x - minimum.x, maximum.y - minimum.y);
            float padding = outerOffset + Mathf.Max(longestSide, MorphOutlineTolerance)
                * MorphContourPaddingCells / MorphContourResolution;
            minimum -= Vector2.one * padding;
            maximum += Vector2.one * padding;
            Vector2 step = (maximum - minimum) / MorphContourResolution;
            int rowLength = MorphContourResolution + 1;
            int sampleCount = rowLength * rowLength;
            if (_morphContourDistances == null || _morphContourDistances.Length != sampleCount)
                _morphContourDistances = new float[sampleCount];

            if (_morphContourDirty || _morphContourOuterOffset != outerOffset)
            {
                for (int row = 0; row < rowLength; row++)
                    for (int column = 0; column < rowLength; column++)
                        _morphContourDistances[row * rowLength + column] = GetMorphOutlineSignedDistance(
                            minimum + new Vector2(column * step.x, row * step.y));
                _morphContourDirty = false;
                _morphContourOuterOffset = outerOffset;
            }

            DrawMorphDistanceContour(minimum, step, rowLength, outerOffset, new Color(0.15f, 1f, 0.15f, 0.85f));
            if (morphInnerOffset > 0f)
                DrawMorphDistanceContour(minimum, step, rowLength, -morphInnerOffset, new Color(1f, 0.15f, 0.15f, 0.85f));
        }

        private void DrawMorphDistanceContour(Vector2 minimum, Vector2 step, int rowLength, float level, Color color)
        {
            Gizmos.color = color;
            for (int row = 0; row < MorphContourResolution; row++)
            {
                for (int column = 0; column < MorphContourResolution; column++)
                {
                    int bottomLeftIndex = row * rowLength + column;
                    int topLeftIndex = bottomLeftIndex + rowLength;
                    Vector2 bottomLeft = minimum + new Vector2(column * step.x, row * step.y);
                    Vector2 bottomRight = bottomLeft + new Vector2(step.x, 0f);
                    Vector2 topLeft = bottomLeft + new Vector2(0f, step.y);
                    Vector2 topRight = bottomLeft + step;
                    float bottomLeftDistance = _morphContourDistances[bottomLeftIndex] - level;
                    float bottomRightDistance = _morphContourDistances[bottomLeftIndex + 1] - level;
                    float topLeftDistance = _morphContourDistances[topLeftIndex] - level;
                    float topRightDistance = _morphContourDistances[topLeftIndex + 1] - level;
                    DrawMorphContourTriangle(bottomLeft, bottomRight, topRight,
                        bottomLeftDistance, bottomRightDistance, topRightDistance);
                    DrawMorphContourTriangle(bottomLeft, topRight, topLeft,
                        bottomLeftDistance, topRightDistance, topLeftDistance);
                }
            }
        }

        private void DrawMorphContourTriangle(Vector2 first, Vector2 second, Vector2 third,
            float firstDistance, float secondDistance, float thirdDistance)
        {
            bool firstInside = firstDistance <= 0f;
            bool secondInside = secondDistance <= 0f;
            bool thirdInside = thirdDistance <= 0f;
            if (firstInside == secondInside && secondInside == thirdInside) return;

            // Every crossed triangle has exactly two crossed edges, including saddle cells.
            Vector2 start;
            Vector2 end;
            if (firstInside != secondInside)
            {
                start = Vector2.Lerp(first, second, firstDistance / (firstDistance - secondDistance));
                end = secondInside != thirdInside
                    ? Vector2.Lerp(second, third, secondDistance / (secondDistance - thirdDistance))
                    : Vector2.Lerp(third, first, thirdDistance / (thirdDistance - firstDistance));
            }
            else
            {
                start = Vector2.Lerp(second, third, secondDistance / (secondDistance - thirdDistance));
                end = Vector2.Lerp(third, first, thirdDistance / (thirdDistance - firstDistance));
            }
            Gizmos.DrawLine(SpawnLocalToWorld(start), SpawnLocalToWorld(end));
        }
    }
}

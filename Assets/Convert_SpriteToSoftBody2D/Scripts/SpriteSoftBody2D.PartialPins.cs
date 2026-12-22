using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    public partial class SpriteSoftBody2D
    {
        private RigidbodyType2D?[] _partialOriginalBodyTypes;
        private bool[] _partialFrozenRing;
        private Vector3[] _partialAnchorOffsets;
        private int[] _partialVertexOwners;
        private float[,] _partialOwnerRingWeights;
        private int[][] _partialOwnerLatticeMap;

        private void DrivePartialRingAnchors()
        {
            if (pointBodies == null || (!usePartialSoftBody && _partialOriginalBodyTypes == null)) return;
            int count = pointBodies.Length;
            if (_partialOriginalBodyTypes == null || _partialOriginalBodyTypes.Length != count)
                _partialOriginalBodyTypes = new RigidbodyType2D?[count];

            for (int point = 0; point < count; point++)
            {
                Rigidbody2D body = pointBodies[point];
                if (body == null) continue;
                Transform anchor = GetPartialRingAnchor(point);
                bool pin = anchor != null && IsPointFrozen(point, count);
                PartialSoftBodyPins.UpdateBody(body, pin ? (Vector2)anchor.position : default, pin,
                    ref _partialOriginalBodyTypes[point]);
            }
        }

        private Transform GetPartialRingAnchor(int point)
        {
            return restPoints != null && point < restPoints.Length && restPoints[point] != null
                ? restPoints[point].transform
                : null;
        }

        private bool CollectPartialVertexPins()
        {
            if (!usePartialSoftBody || !useRestPositionSprings || pointCount < 1) return false;
            if (_partialFrozenRing == null || _partialFrozenRing.Length != pointCount)
                _partialFrozenRing = new bool[pointCount];

            bool hasPins = false;
            for (int point = 0; point < pointCount; point++)
            {
                _partialFrozenRing[point] = IsPointFrozen(point, pointCount) && GetPartialRingAnchor(point) != null;
                hasPins |= _partialFrozenRing[point];
            }
            return hasPins;
        }

        private void PinPartialMeshVertices(bool hasLatticeMap)
        {
            int[][] latticeOwners = hasLatticeMap ? _voronoiOwner : null;
            if (_partialVertexOwners == null || _partialVertexOwners.Length != vertexCount ||
                _partialOwnerRingWeights != vertexWeights || _partialOwnerLatticeMap != latticeOwners)
            {
                _partialVertexOwners = new int[vertexCount];
                _partialOwnerRingWeights = vertexWeights;
                _partialOwnerLatticeMap = latticeOwners;
                for (int vertex = 0; vertex < vertexCount; vertex++)
                {
                    if (latticeOwners == null)
                    {
                        _partialVertexOwners[vertex] = PartialSoftBodyPins.StrongestOwner(vertexWeights, vertex);
                        continue;
                    }

                    int[] owners = latticeOwners[vertex];
                    float[] weights = _voronoiWeight[vertex];
                    int strongestOwner = -1;
                    float highestWeight = 0f;
                    for (int influence = 0; influence < owners.Length; influence++)
                    {
                        if (weights[influence] <= highestWeight) continue;
                        highestWeight = weights[influence];
                        strongestOwner = owners[influence];
                    }
                    _partialVertexOwners[vertex] = strongestOwner;
                }
            }

            Vector3[] offsets = null;
            if (useBoneTracking && _localSpawnPositions != null && _localSpawnPositions.Length == pointCount)
            {
                if (_partialAnchorOffsets == null || _partialAnchorOffsets.Length != pointCount)
                    _partialAnchorOffsets = new Vector3[pointCount];
                for (int point = 0; point < pointCount; point++)
                {
                    if (_partialFrozenRing[point])
                        _partialAnchorOffsets[point] = transform.InverseTransformPoint(GetPartialRingAnchor(point).position)
                            - (Vector3)(_localSpawnPositions[point] + _outlineCentroid);
                }
                offsets = _partialAnchorOffsets;
            }

            for (int vertex = 0; vertex < vertexCount; vertex++)
                _deformVerts[vertex] = PartialSoftBodyPins.PinVertex(_deformVerts[vertex], baseVertices[vertex],
                    _partialVertexOwners[vertex], _partialFrozenRing, offsets);
        }

        private bool IsPinnedPartialVertex(int vertex)
        {
            int owner = _partialVertexOwners[vertex];
            return owner >= 0 && owner < _partialFrozenRing.Length && _partialFrozenRing[owner];
        }
    }
}

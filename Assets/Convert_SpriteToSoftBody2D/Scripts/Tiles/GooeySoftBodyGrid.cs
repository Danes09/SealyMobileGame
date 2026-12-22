using System.Collections.Generic;
using UnityEngine;
using Side = RoundBoxGames.SpriteSoftBody2D.GooeySoftBodyTile.Side;

namespace RoundBoxGames.SpriteSoftBody2D
{
    [RequireComponent(typeof(Grid))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)] // Collect all soft-body sleep decisions before Unity simulates physics.
    public sealed partial class GooeySoftBodyGrid : MonoBehaviour
    {
        private const float DefaultFrequency = 5f;
        private const float DefaultDamping = 0.7f;
        private const float DefaultPairTolerance = 0.1f;

        private const float RigidWeldFrequency = 0f;
        private enum SeamMode { Weld, Spring }

        [Header("Grid Placement")]
        [SerializeField, Tooltip("Resolve painted tiles from their Tilemap cell or placed position. Leave off for manually authored logical cells.")]
        private bool usePlacedCells;

        [Header("Seam Connections")]
        [SerializeField, Tooltip("Weld holds painted point pairs together. Spring lets the seam stretch and preserves the authored rest distance.")]
        private SeamMode seamMode = SeamMode.Weld;
        [SerializeField, Min(0f), Tooltip("Maximum world-space distance between paired rest points. A seam is rejected if any pair exceeds this distance.")]
        private float maxPairDistance = DefaultPairTolerance;

        [Header("Spring Mode Only")]
        [SerializeField, Min(0.01f), Tooltip("Spring frequency of the links between neighboring soft bodies.")]
        private float frequency = DefaultFrequency;
        [SerializeField, Range(0f, 1f), Tooltip("Damping of the links between neighboring soft bodies.")]
        private float damping = DefaultDamping;

        private readonly HashSet<GooeySoftBodyTile> tiles = new();
        private readonly Dictionary<Vector3Int, GooeySoftBodyTile> cells = new();
        private readonly HashSet<Vector3Int> duplicateCells = new();
        private readonly List<SeamLink> joints = new();
        private readonly Dictionary<GooeySoftBodyTile, List<GooeySoftBodyTile>> weldedNeighbors = new();
        private readonly List<List<SpriteSoftBody2D>> sleepSections = new();
        private bool rebuildRequested = true;

        private readonly struct SeamLink
        {
            public readonly GooeySoftBodyTile First;
            public readonly GooeySoftBodyTile Second;
            public readonly AnchoredJoint2D Joint;
            public readonly Vector2 RestMidpoint;

            public SeamLink(GooeySoftBodyTile first, GooeySoftBodyTile second, AnchoredJoint2D joint, Vector2 restMidpoint)
            {
                First = first;
                Second = second;
                Joint = joint;
                RestMidpoint = restMidpoint;
            }
        }

        private readonly struct EdgePoint
        {
            public readonly Rigidbody2D Body;
            public readonly Vector2 RestPosition;
            public readonly float AlongEdge;

            public EdgePoint(Rigidbody2D body, Vector2 restPosition, float alongEdge)
            {
                Body = body;
                RestPosition = restPosition;
                AlongEdge = alongEdge;
            }
        }

        /// <summary>Registers a tile for seam linking.</summary>
        public void Register(GooeySoftBodyTile tile)
        {
            if (tile != null && tiles.Add(tile)) RequestRebuild();
        }

        /// <summary>Removes this tile's seam joints without touching its original joints.</summary>
        public void Unregister(GooeySoftBodyTile tile)
        {
            if (!tiles.Remove(tile)) return;
            for (int i = joints.Count - 1; i >= 0; i--)
            {
                if (joints[i].First != tile && joints[i].Second != tile) continue;
#if GOOEY_LOCAL_WELDED_SLEEP
                RemoveLocalBoundary(joints[i].Joint);
#endif
                RemoveJoint(joints[i].Joint);
                joints.RemoveAt(i);
            }
            RequestRebuild();
        }

        internal void RequestRebuild() => rebuildRequested = true;
        private void OnEnable()
        {
            RequestRebuild();
#if UNITY_EDITOR && GOOEY_WELD_OVERLAY
            UnityEditor.SceneView.duringSceneGui += DrawWeldSceneOverlay;
#endif
        }

        private void OnValidate() => RequestRebuild();
        private void OnDisable()
        {
#if UNITY_EDITOR && GOOEY_WELD_OVERLAY
            UnityEditor.SceneView.duringSceneGui -= DrawWeldSceneOverlay;
#endif
            ClearJoints();
            ClearSleepSections();
            ClearVisualSeams();
        }

        private static readonly System.Action SyncWokenTransforms = Physics2D.SyncTransforms;

        private void FixedUpdate() => UpdateWeldedSleep(SyncWokenTransforms);

        private void UpdateWeldedSleep(System.Action syncTransforms)
        {
            if (rebuildRequested) RebuildSeams();
            bool wokeAnyBody = false;
#if GOOEY_LOCAL_WELDED_SLEEP
            if (useLocalWeldedSleep && localWeldedSleepAllSections)
                ApplyLocalWeldedSleep(null, ref wokeAnyBody);
            else
#endif
                ApplyScopedWeldedSleep(ref wokeAnyBody);

            // The grid runs before Physics 2D; publish all restored poses together.
            if (wokeAnyBody) syncTransforms();
        }

        private void ApplyScopedWeldedSleep(ref bool wokeAnyBody)
        {
            foreach (var section in sleepSections)
            {
#if GOOEY_LOCAL_WELDED_SLEEP
                if (TryApplyLocalWeldedSleep(section, ref wokeAnyBody)) continue;
#endif
                bool sleep = true;
                foreach (var body in section)
                {
                    if (body == null || !body.isActiveAndEnabled || !body.IsSetup) continue;
                    if (body.WantsPhysicsSleepForSeams) continue;
                    sleep = false;
                    break;
                }

                foreach (var body in section)
                {
                    if (body == null || body.SeamSleepGrid != this) continue;
                    if (!sleep && body.IsPhysicsSleeping && body.VisualSeamGrid == this)
                        refreshVisualsThroughFrame = Mathf.Max(refreshVisualsThroughFrame, Time.frameCount);
                    wokeAnyBody |= body.ApplySeamSleep(sleep);
                }
            }
        }

        private void LateUpdate()
        {
            foreach (var tile in tiles)
                if (tile != null && tile.ObserveRingChange()) RequestRebuild();
            for (int i = 0; !rebuildRequested && i < joints.Count; i++)
                if (joints[i].Joint == null || joints[i].Joint.connectedBody == null) RequestRebuild();
            if (rebuildRequested) RebuildSeams();
            UpdateVisualSeams();
        }

        /// <summary>Rebuilds this connector's seam joints from the current tile configuration.</summary>
        public void RebuildSeams()
        {
            if (!isActiveAndEnabled) return;
            rebuildRequested = false;
            ClearJoints();
            ClearSleepSections();
            ClearVisualSeams();
            weldedNeighbors.Clear();
            cells.Clear();
            duplicateCells.Clear();
            Grid grid = GetComponent<Grid>();
            if (grid.cellLayout != GridLayout.CellLayout.Rectangle)
            {
                Debug.LogWarning("Gooey seams require a rectangular Grid.", this);
                return;
            }

            foreach (var tile in tiles)
            {
                if (tile == null || !tile.isActiveAndEnabled) continue;
                Vector3Int cell = tile.ResolveCell(grid, usePlacedCells);
                if (duplicateCells.Contains(cell) || cells.TryAdd(cell, tile)) continue;
                cells.Remove(cell);
                duplicateCells.Add(cell);
                Debug.LogWarning($"More than one gooey tile uses cell {cell}. This cell will not be linked.", tile);
            }

            Matrix4x4 worldToGrid = grid.transform.worldToLocalMatrix;
            foreach (var entry in cells)
            {
                if (cells.TryGetValue(entry.Key + Vector3Int.right, out var east))
                    TryLink(entry.Value, Side.East, east, Side.West, entry.Key, worldToGrid, true);
                if (cells.TryGetValue(entry.Key + Vector3Int.up, out var north))
                    TryLink(entry.Value, Side.North, north, Side.South, entry.Key, worldToGrid, false);
            }
            BuildSleepSections();
        }

        private void BuildSleepSections()
        {
            if (weldedNeighbors.Count == 0) return;
            var visited = new HashSet<GooeySoftBodyTile>();
            var pending = new Stack<GooeySoftBodyTile>();
            foreach (var tile in weldedNeighbors.Keys)
            {
                if (!visited.Add(tile)) continue;
                var section = new List<SpriteSoftBody2D>();
                pending.Push(tile);
                while (pending.Count > 0)
                {
                    var member = pending.Pop();
                    member.Body.SeamSleepGrid = this;
                    section.Add(member.Body);
                    foreach (var neighbor in weldedNeighbors[member])
                        if (visited.Add(neighbor)) pending.Push(neighbor);
                }
                sleepSections.Add(section);
            }
        }

        private void ClearSleepSections()
        {
            foreach (var section in sleepSections)
                foreach (var body in section)
                    if (body != null && body.SeamSleepGrid == this) body.SeamSleepGrid = null;
            sleepSections.Clear();
        }

        private void AddWeldedNeighbor(GooeySoftBodyTile tile, GooeySoftBodyTile neighbor)
        {
            if (!weldedNeighbors.TryGetValue(tile, out var neighbors))
            {
                neighbors = new List<GooeySoftBodyTile>();
                weldedNeighbors.Add(tile, neighbors);
            }
            neighbors.Add(neighbor);
        }

        private void TryLink(GooeySoftBodyTile first, Side firstSide, GooeySoftBodyTile second, Side secondSide,
            Vector3Int firstCell, Matrix4x4 worldToGrid, bool verticalEdge)
        {
            if (!first.TryGetOpenEdge(firstSide, out int[] firstIndices) ||
                !second.TryGetOpenEdge(secondSide, out int[] secondIndices) ||
                !first.IsRingReady || !second.IsRingReady) return;

            Vector3Int secondCell = firstCell + (verticalEdge ? Vector3Int.right : Vector3Int.up);
            bool unequalWeld = seamMode == SeamMode.Weld && firstIndices?.Length != secondIndices?.Length;
            if (firstIndices == null || secondIndices == null || firstIndices.Length == 0 || secondIndices.Length == 0 ||
                (!unequalWeld && firstIndices.Length != secondIndices.Length) ||
                !TryCollectEdge(first, firstIndices, worldToGrid, verticalEdge, out var firstPoints) ||
                !TryCollectEdge(second, secondIndices, worldToGrid, verticalEdge, out var secondPoints))
            {
                string requiredLists = unequalWeld ? "nonempty, valid point lists" : "equally sized, valid point lists";
                Debug.LogWarning($"Gooey seam {firstCell} {firstSide} ↔ {secondCell} {secondSide} needs {requiredLists}.", first);
                return;
            }

            float distanceSquared = maxPairDistance * maxPairDistance;
            int firstJointIndex = joints.Count;
            bool allPairsFit = !unequalWeld;
            for (int i = 0; allPairsFit && i < firstPoints.Count; i++)
                allPairsFit = (firstPoints[i].RestPosition - secondPoints[i].RestPosition).sqrMagnitude <= distanceSquared;

            if (allPairsFit)
            {
                for (int i = 0; i < firstPoints.Count; i++)
                    AddSeamJoint(first, second, firstPoints[i], secondPoints[i]);
            }
            else if (seamMode == SeamMode.Weld)
            {
                // A single misaligned sample must not discard the rest of an otherwise valid seam.
                foreach (var (firstIndex, secondIndex) in MatchWeldPoints(firstPoints, secondPoints, distanceSquared))
                    AddSeamJoint(first, second, firstPoints[firstIndex], secondPoints[secondIndex]);
            }

            if (joints.Count == firstJointIndex)
            {
                string reason = unequalWeld ? "has no rest point pairs within the maximum distance" : "has rest points too far apart";
                Debug.LogWarning($"Gooey seam {firstCell} {firstSide} ↔ {secondCell} {secondSide} {reason}. Check tile alignment and edge indices.", first);
                return;
            }

            if (seamMode == SeamMode.Weld)
            {
                AddWeldedNeighbor(first, second);
                AddWeldedNeighbor(second, first);
                RegisterVisualSeam(firstCell, secondCell, verticalEdge, firstJointIndex);
            }
        }

        private void AddSeamJoint(GooeySoftBodyTile first, GooeySoftBodyTile second, EdgePoint a, EdgePoint b)
        {
            joints.Add(new SeamLink(first, second, CreateSeamJoint(a, b), (a.RestPosition + b.RestPosition) * 0.5f));
        }

        private static IEnumerable<(int FirstIndex, int SecondIndex)> MatchWeldPoints(List<EdgePoint> firstPoints,
            List<EdgePoint> secondPoints, float maxDistanceSquared)
        {
            // Score each pair of suffixes by maximizing matches, then minimizing their total squared distance.
            var best = new (int Count, double Cost)[firstPoints.Count + 1, secondPoints.Count + 1];
            for (int i = firstPoints.Count - 1; i >= 0; i--)
            {
                for (int j = secondPoints.Count - 1; j >= 0; j--)
                {
                    var score = best[i + 1, j];
                    var skipSecond = best[i, j + 1];
                    if (IsBetterWeldScore(skipSecond, score)) score = skipSecond;

                    float separationSquared = (firstPoints[i].RestPosition - secondPoints[j].RestPosition).sqrMagnitude;
                    if (separationSquared <= maxDistanceSquared)
                    {
                        var suffix = best[i + 1, j + 1];
                        var match = (suffix.Count + 1, suffix.Cost + separationSquared);
                        if (IsBetterWeldScore(match, score)) score = match;
                    }
                    best[i, j] = score;
                }
            }

            // Skip points wherever the optimal score is unchanged. A match consumes one point on each edge.
            int firstIndex = 0;
            int secondIndex = 0;
            while (best[firstIndex, secondIndex].Count > 0)
            {
                var score = best[firstIndex, secondIndex];
                if (score == best[firstIndex + 1, secondIndex]) firstIndex++;
                else if (score == best[firstIndex, secondIndex + 1]) secondIndex++;
                else yield return (firstIndex++, secondIndex++);
            }
        }

        private static bool IsBetterWeldScore((int Count, double Cost) candidate, (int Count, double Cost) current) =>
            candidate.Count > current.Count || (candidate.Count == current.Count && candidate.Cost < current.Cost);

        private AnchoredJoint2D CreateSeamJoint(EdgePoint a, EdgePoint b)
        {
            AnchoredJoint2D joint;
            Vector2 anchor = Vector2.zero;
            Vector2 connectedAnchor = Vector2.zero;
            if (seamMode == SeamMode.Spring)
            {
                var spring = a.Body.gameObject.AddComponent<SpringJoint2D>();
                spring.autoConfigureDistance = false;
                spring.distance = Vector2.Distance(a.RestPosition, b.RestPosition);
                spring.frequency = frequency;
                spring.dampingRatio = damping;
                joint = spring;
            }
            else
            {
                var weld = a.Body.gameObject.AddComponent<FixedJoint2D>();
                weld.frequency = RigidWeldFrequency;
                joint = weld;

                // Attach at the shared rest midpoint without pulling either ring off its own rest pose.
                Vector2 toMidpoint = (b.RestPosition - a.RestPosition) * 0.5f;
                anchor = a.Body.transform.InverseTransformVector(toMidpoint);
                connectedAnchor = b.Body.transform.InverseTransformVector(-toMidpoint);
            }

            joint.autoConfigureConnectedAnchor = false;
            joint.connectedBody = b.Body;
            joint.anchor = anchor;
            joint.connectedAnchor = connectedAnchor;
            joint.enableCollision = false;
            return joint;
        }

        private static bool TryCollectEdge(GooeySoftBodyTile tile, int[] indices, Matrix4x4 worldToGrid,
            bool verticalEdge, out List<EdgePoint> points)
        {
            points = new List<EdgePoint>(indices.Length);
            var uniqueIndices = new HashSet<int>();
            foreach (int index in indices)
            {
                if (!uniqueIndices.Add(index) || !tile.TryGetPoint(index, out var body, out Vector2 rest)) return false;
                Vector3 gridPosition = worldToGrid.MultiplyPoint3x4(rest);
                points.Add(new EdgePoint(body, rest, verticalEdge ? gridPosition.y : gridPosition.x));
            }
            points.Sort((a, b) => a.AlongEdge.CompareTo(b.AlongEdge));
            for (int i = 1; i < points.Count; i++)
                if (Mathf.Approximately(points[i].AlongEdge, points[i - 1].AlongEdge)) return false;
            return true;
        }

        private void ClearJoints()
        {
#if GOOEY_LOCAL_WELDED_SLEEP
            ClearLocalBoundaries();
#endif
            foreach (SeamLink link in joints) RemoveJoint(link.Joint);
            joints.Clear();
        }

        private static void RemoveJoint(AnchoredJoint2D joint)
        {
            if (joint == null) return;
            joint.enabled = false;
            if (Application.isPlaying) Destroy(joint);
            else DestroyImmediate(joint);
        }
    }
}

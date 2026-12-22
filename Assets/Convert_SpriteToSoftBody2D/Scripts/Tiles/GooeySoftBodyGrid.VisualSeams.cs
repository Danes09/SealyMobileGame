using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    public sealed partial class GooeySoftBodyGrid
    {
        private const float VisualEdgeBandFraction = 0.075f;
        private const float MinimumVisualSpan = 0.0001f;

        [SerializeField, Tooltip("Make both welded mesh boundaries follow one shared edge. Uses synchronized CPU deformation for participating tiles while awake.")]
        private bool stitchWeldedMeshEdges;

#if GOOEY_GPU_STITCHING
        [SerializeField, Tooltip("Prototype: use GPU visual interpolation with stitched edges on compute-capable devices. CPU mesh bridges must be disabled on this Grid.")]
        private bool useGpuVisualStitching;

        /// <summary>Whether the Grid permits GPU stitching without CPU bridge readers.</summary>
        public bool AllowsGpuVisualStitching => useGpuVisualStitching && stitchWeldedMeshEdges && !MeshBridgeEnabled;

        // Enable GOOEY_MESH_BRIDGE only with the optional prototype partial class installed.
#if GOOEY_MESH_BRIDGE
        private bool MeshBridgeEnabled => usePrototypeMeshBridge;
#else
        private bool MeshBridgeEnabled => false;
#endif
#else
        /// <summary>This distribution only includes CPU stitching for welded edges.</summary>
        public bool AllowsGpuVisualStitching => false;
#endif

        internal void RequestVisualSeamRefresh() =>
            refreshVisualsThroughFrame = Mathf.Max(refreshVisualsThroughFrame, Time.frameCount + 1);

        [SerializeField, Min(1), Tooltip("Render-frame interval shared by all stitched tiles on this Grid. 1 updates every frame. Does not change physics, sleep, or collider updates.")]
        private int weldedVisualUpdateInterval = 1;
        private int refreshVisualsThroughFrame = -1;

        internal bool ShouldUpdateWeldedVisuals(int frame) =>
            frame <= refreshVisualsThroughFrame || frame % Mathf.Max(1, weldedVisualUpdateInterval) == 0;

        private readonly List<VisualSeam> visualSeams = new();
        private readonly Dictionary<SpriteSoftBody2D, Mesh> visualMeshes = new();

        private sealed class VisualSeam
        {
            public VisualEdge First;
            public VisualEdge Second;
            public AnchoredJoint2D FirstJoint;
            public AnchoredJoint2D LastJoint;
            public Vector3 FirstRestAnchor;
            public Vector3 LastRestAnchor;
            public Vector3 Start;
            public Vector3 End;
#if GOOEY_MESH_BRIDGE
            public MeshBridge Bridge;
#endif
            public bool HasStitchedLine;
            public Vector3 LastStitchedStart;
            public Vector3 LastStitchedEnd;
        }

        private sealed class VisualEdge
        {
            public SpriteSoftBody2D Body;
            public Mesh Mesh;
            public Transform Space;
            public int[] Indices;
            public float[] Parameters;
            public HashSet<(int, int)> Segments;
        }

        private void ClearVisualSeams()
        {
#if GOOEY_MESH_BRIDGE
            foreach (var seam in visualSeams) seam.Bridge?.Release();
#endif
            foreach (var entry in visualMeshes)
                if (entry.Key != null && entry.Key.VisualSeamGrid == this) entry.Key.VisualSeamGrid = null;
            visualMeshes.Clear();
            visualSeams.Clear();
        }

        private void RegisterVisualSeam(Vector3Int firstCell, Vector3Int secondCell, bool vertical, int firstJointIndex)
        {
            if (!stitchWeldedMeshEdges) return;
            var grid = GetComponent<Grid>();
            var firstLink = joints[firstJointIndex];
            var lastLink = joints[joints.Count - 1];
            var firstCenter = transform.InverseTransformPoint(grid.GetCellCenterWorld(firstCell));
            var secondCenter = transform.InverseTransformPoint(grid.GetCellCenterWorld(secondCell));
            var center = (firstCenter + secondCenter) * 0.5f;
            float plane = Across(center, vertical);
            float band = Mathf.Abs(Across(secondCenter - firstCenter, vertical)) * VisualEdgeBandFraction;
            Vector3 firstRest = ToGridAnchor(firstLink.RestMidpoint, firstLink.First.transform.position.z);
            Vector3 lastRest = ToGridAnchor(lastLink.RestMidpoint, lastLink.First.transform.position.z);
            float start = Along(firstRest, vertical);
            float end = Along(lastRest, vertical);
            if (Mathf.Abs(end - start) < MinimumVisualSpan)
            {
                // A single matched sample can translate the edge, but cannot provide a direction.
                start = Along(center, vertical);
                end = start + Mathf.Abs(Along(grid.cellSize, vertical));
            }
            if (Mathf.Abs(end - start) < MinimumVisualSpan ||
                !TryGetVisualEdge(firstLink.First.Body, vertical, plane, band, start, end, out var first) ||
                !TryGetVisualEdge(firstLink.Second.Body, vertical, plane, band, start, end, out var second)) return;

            visualSeams.Add(new VisualSeam
            {
                First = first, Second = second,
                FirstJoint = firstLink.Joint, LastJoint = lastLink.Joint,
                FirstRestAnchor = firstRest, LastRestAnchor = lastRest,
                Start = GridEdgePoint(plane, start, center.z, vertical),
                End = GridEdgePoint(plane, end, center.z, vertical),
#if GOOEY_MESH_BRIDGE
                Bridge = usePrototypeMeshBridge && (bridgeAllWeldedMeshEdges ||
                    (firstCell == meshBridgeFirstCell && secondCell == meshBridgeSecondCell))
                    ? MeshBridge.TryCreate(transform, first, second, vertical,
                        Mathf.Abs(Across(secondCenter - firstCenter, vertical)) * MaximumBridgeGapInCells)
                    : null
#endif
            });
            // Registration can happen in LateUpdate after tiles have already rendered this frame.
            refreshVisualsThroughFrame = Mathf.Max(refreshVisualsThroughFrame, Time.frameCount + 1);
            first.Body.VisualSeamGrid = second.Body.VisualSeamGrid = this;
            visualMeshes[first.Body] = first.Mesh;
            visualMeshes[second.Body] = second.Mesh;
        }

        private Vector3 ToGridAnchor(Vector2 point, float worldZ) =>
            transform.InverseTransformPoint(new Vector3(point.x, point.y, worldZ));

        private bool TryGetVisualEdge(SpriteSoftBody2D body, bool vertical, float plane, float band,
            float start, float end, out VisualEdge edge)
        {
            edge = null;
            if (!body.TryGetVisualSeamMesh(out var mesh, out var space, out var vertices)) return false;
            var edgeUse = new Dictionary<(int, int), int>();
            var triangles = mesh.triangles;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                CountEdge(triangles[i], triangles[i + 1]);
                CountEdge(triangles[i + 1], triangles[i + 2]);
                CountEdge(triangles[i + 2], triangles[i]);
            }

            var inBand = new bool[vertices.Length];
            var along = new float[vertices.Length];
            Matrix4x4 meshToGrid = transform.worldToLocalMatrix * space.localToWorldMatrix;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 point = meshToGrid.MultiplyPoint3x4(vertices[i]);
                inBand[i] = Mathf.Abs(Across(point, vertical) - plane) <= band;
                along[i] = Along(point, vertical);
            }

            var boundary = new HashSet<int>();
            var segments = new HashSet<(int, int)>();
            foreach (var entry in edgeUse)
            {
                var (a, b) = entry.Key;
                if (entry.Value != 1 || !inBand[a] || !inBand[b]) continue;
                segments.Add(entry.Key);
                boundary.Add(a);
                boundary.Add(b);
            }
            if (boundary.Count < 2) return false;

            var indices = new int[boundary.Count];
            boundary.CopyTo(indices);
            var parameters = new float[indices.Length];
            for (int i = 0; i < indices.Length; i++) parameters[i] = (along[indices[i]] - start) / (end - start);
            edge = new VisualEdge { Body = body, Mesh = mesh, Space = space, Indices = indices, Parameters = parameters, Segments = segments };
            return true;

            void CountEdge(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                edgeUse.TryGetValue(key, out int count);
                edgeUse[key] = count + 1;
            }
        }

        private static readonly ProfilerMarker VisualSeamsMarker = new("Gooey.GridVisualSeams");
#if GOOEY_MESH_BRIDGE
        private static readonly ProfilerMarker VisualBridgesMarker = new("Gooey.MeshBridges");
#endif

        private void UpdateVisualSeams()
        {
            using var sample = VisualSeamsMarker.Auto();
            foreach (var seam in visualSeams)
            {
                if (seam.FirstJoint == null || seam.LastJoint == null ||
                    seam.FirstJoint.connectedBody == null || seam.LastJoint.connectedBody == null)
                {
#if GOOEY_MESH_BRIDGE
                    seam.Bridge?.Hide();
#endif
                    continue;
                }
#if GOOEY_MESH_BRIDGE
                if (seam.Bridge != null) continue;
#endif
                var first = seam.First;
                var second = seam.Second;
                if (first.Body == null || second.Body == null) continue;
                var firstVertices = first.Body.GetVisualSeamVertices(first.Mesh);
                var secondVertices = second.Body.GetVisualSeamVertices(second.Mesh);
                bool firstReady = firstVertices != null;
                bool secondReady = secondVertices != null;
#if GOOEY_GPU_STITCHING
                firstReady = firstReady || first.Body.HasGpuStitchVertices(first.Mesh);
                secondReady = secondReady || second.Body.HasGpuStitchVertices(second.Mesh);
#endif
                Vector3 start;
                Vector3 end;
                if (first.Body.IsPhysicsSleeping != second.Body.IsPhysicsSleeping)
                {
                    if (!firstReady && !secondReady) continue;
                    // Hold the active edge on the last line it shared with the frozen tile.
                    start = seam.HasStitchedLine ? seam.LastStitchedStart : seam.Start;
                    end = seam.HasStitchedLine ? seam.LastStitchedEnd : seam.End;
                }
                else
                {
                    if (!firstReady || !secondReady) continue;
                    start = seam.Start + AnchorDelta(seam.FirstJoint, seam.FirstRestAnchor);
                    end = seam.End + AnchorDelta(seam.LastJoint, seam.LastRestAnchor);
                    seam.HasStitchedLine = true;
                    seam.LastStitchedStart = start;
                    seam.LastStitchedEnd = end;
                }

                start = transform.TransformPoint(start);
                end = transform.TransformPoint(end);
                if (firstReady) ApplyVisualSeamSide(first, firstVertices, start, end);
                if (secondReady) ApplyVisualSeamSide(second, secondVertices, start, end);
            }

            foreach (var entry in visualMeshes)
            {
                if (entry.Key == null) continue;
#if GOOEY_GPU_STITCHING
                entry.Key.FlushGpuStitchVertices(entry.Value);
#endif
                entry.Key.UploadVisualSeamVertices(entry.Value);
            }

#if GOOEY_MESH_BRIDGE
            // Read the final edges after the regular stitches on any adjacent sides.
            if (!usePrototypeMeshBridge) return;
            using var bridgeSample = VisualBridgesMarker.Auto();
            foreach (var seam in visualSeams)
                if (seam.Bridge != null && seam.FirstJoint != null && seam.LastJoint != null &&
                    seam.FirstJoint.connectedBody != null && seam.LastJoint.connectedBody != null)
                    seam.Bridge.Update(transform);
#endif
        }

        private static void ApplyVisualSeamSide(VisualEdge edge, Vector3[] vertices, Vector3 worldStart, Vector3 worldEnd)
        {
            Vector3 start = edge.Space.InverseTransformPoint(worldStart);
            Vector3 end = edge.Space.InverseTransformPoint(worldEnd);
            if (vertices != null) ApplyVisualEdge(vertices, edge.Indices, edge.Parameters, start, end);
#if GOOEY_GPU_STITCHING
            else edge.Body.QueueGpuStitchVertices(edge.Mesh, edge.Indices, edge.Parameters, start, end);
#endif
        }

        private Vector3 AnchorDelta(AnchoredJoint2D joint, Vector3 rest)
        {
            Vector3 a = joint.transform.TransformPoint(joint.anchor);
            Vector3 b = joint.connectedBody.transform.TransformPoint(joint.connectedAnchor);
            Vector3 delta = transform.InverseTransformPoint((a + b) * 0.5f) - rest;
            delta.z = 0f; // Preserve each mesh's render depth.
            return delta;
        }

        private static float Along(Vector3 point, bool vertical) => vertical ? point.y : point.x;
        private static float Across(Vector3 point, bool vertical) => vertical ? point.x : point.y;
        private static Vector3 GridEdgePoint(float across, float along, float depth, bool vertical) =>
            vertical ? new Vector3(across, along, depth) : new Vector3(along, across, depth);

        private static void ApplyVisualEdge(Vector3[] vertices, int[] indices, float[] parameters, Vector3 start, Vector3 end)
        {
            for (int i = 0; i < indices.Length; i++)
            {
                int index = indices[i];
                Vector3 point = Vector3.LerpUnclamped(start, end, parameters[i]);
                point.z = vertices[index].z;
                vertices[index] = point;
            }
        }
    }
}

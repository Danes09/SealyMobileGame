using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RoundBoxGames.SpriteSoftBody2D
{
    [RequireComponent(typeof(SpriteSoftBody2D))]
    public sealed class GooeySoftBodyTile : MonoBehaviour
    {
        [Serializable]
        private sealed class Edge
        {
            public bool open;
            public int[] pointIndices = Array.Empty<int>();
        }

        [Header("Grid Placement")]
        [SerializeField, Tooltip("Leave empty to use the nearest parent Gooey Soft Body Grid.")]
        private GooeySoftBodyGrid connector;
        [SerializeField, Tooltip("Keep the explicit cell for this tile even when the connector uses placed cells.")]
        private bool useManualCell;
        [SerializeField, Tooltip("Explicit logical cell used when placed cells are off or Use Manual Cell is checked. Does not move the tile.")]
        private Vector3Int cell;

        [Header("Connection Edges (Grid Directions)")]
        [SerializeField, Tooltip("North edge. Index values are the numbers in SoftPoint_N.")] private Edge north = new Edge();
        [SerializeField, Tooltip("East edge. Index values are the numbers in SoftPoint_N.")] private Edge east = new Edge();
        [SerializeField, Tooltip("South edge. Index values are the numbers in SoftPoint_N.")] private Edge south = new Edge();
        [SerializeField, Tooltip("West edge. Index values are the numbers in SoftPoint_N.")] private Edge west = new Edge();

        internal enum Side { North, East, South, West }
        private GooeySoftBodyGrid registeredGrid;
        private Grid placementGrid;
        private Vector3Int placedCell;
        private SpriteSoftBody2D softBody;
        private GameObject[] observedRing;
        internal SpriteSoftBody2D Body => softBody != null ? softBody : (softBody = GetComponent<SpriteSoftBody2D>());

        private void OnEnable()
        {
            registeredGrid = connector != null ? connector : GetComponentInParent<GooeySoftBodyGrid>();
            if (registeredGrid != null) registeredGrid.Register(this);
        }

        private void OnDisable()
        {
            if (registeredGrid != null) registeredGrid.Unregister(this);
            registeredGrid = null;
        }

        private void OnValidate()
        {
            if (registeredGrid != null) registeredGrid.RequestRebuild();
        }

        internal Vector3Int ResolveCell(Grid grid, bool usePlacedCells)
        {
            if (!usePlacedCells || useManualCell) return cell;
            if (placementGrid == grid) return placedCell;

            // Resolve at the first seam rebuild, after Tilemap startup has positioned spawned objects.
            Vector3 position = transform.position;
            placedCell = TryGetTilemapCell(grid, position, out Vector3Int tilemapCell)
                ? tilemapCell
                : grid.WorldToCell(position);
            placementGrid = grid;
            return placedCell;
        }

        private bool TryGetTilemapCell(Grid grid, Vector3 position, out Vector3Int gridCell)
        {
            gridCell = default;
            var tilemap = GetComponentInParent<Tilemap>();
            if (tilemap == null) return false;

            Vector3 cellCenter = grid.GetLayoutCellCenter();
            Vector3 localPosition = tilemap.WorldToLocal(position);
            Vector3Int tileCell = tilemap.LocalToCell(localPosition);
            if (tilemap.GetInstantiatedObject(tileCell) != gameObject)
            {
                // Rule Tile startup uses tileAnchor and the orientation translation, which can place
                // the object's pivot outside the cell that owns it. Check ownership, not parentage.
                Vector3 anchorOffset = tilemap.CellToLocalInterpolated(tilemap.tileAnchor - cellCenter);
                Vector3 orientationOffset = tilemap.orientationMatrix.GetColumn(3);
                tileCell = tilemap.LocalToCell(localPosition - anchorOffset - orientationOffset);
                if (tilemap.GetInstantiatedObject(tileCell) != gameObject) return false;
            }

            Vector3 tileCellCenter = tilemap.CellToLocalInterpolated((Vector3)tileCell + cellCenter);
            gridCell = grid.WorldToCell(tilemap.LocalToWorld(tileCellCenter));
            return true;
        }

        internal bool ObserveRingChange()
        {
            var current = Body.isActiveAndEnabled && Body.IsSetup ? Body.PhysicsPoints : null;
            if (ReferenceEquals(current, observedRing)) return false;
            observedRing = current;
            return true;
        }

        internal bool TryGetOpenEdge(Side side, out int[] indices)
        {
            Edge edge = side switch
            {
                Side.North => north,
                Side.East => east,
                Side.South => south,
                _ => west
            };
            indices = edge?.pointIndices;
            return edge != null && edge.open;
        }

        internal bool CanSleepLocally => Body.isActiveAndEnabled && Body.IsSetup &&
            Body.WantsPhysicsSleepForSeams && Body.HasPlatformSafeSeamSleep;

        internal bool IsRingReady => Body.isActiveAndEnabled && Body.IsSetup && Body.PhysicsPoints != null;
        internal bool TryGetPoint(int index, out Rigidbody2D body, out Vector2 restPosition) =>
            Body.TryGetRingPoint(index, out body, out restPosition);

#if UNITY_EDITOR
        private const float PhysicsSleepGizmoFillAlpha = 0.2f;

        [Header("Debug Gizmos")]
        [SerializeField, Tooltip("Show the tile's physics sleep state in the Scene view during Play Mode.")]
        private bool showPhysicsSleepGizmo = true;

        /// <summary>Returns the debug outline color for the current physics sleep state.</summary>
        public Color GetPhysicsSleepGizmoColor() => Body.IsPhysicsSleeping ? Color.red : Color.green;

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || !showPhysicsSleepGizmo || !isActiveAndEnabled ||
                !Body.isActiveAndEnabled || !Body.IsSetup) return;

            Renderer tileRenderer = null;
            if (Body.TryGetVisualSeamMesh(out _, out Transform meshTransform, out _))
                meshTransform.TryGetComponent(out tileRenderer);
            if (tileRenderer == null && !TryGetComponent(out tileRenderer)) return;

            Bounds bounds = tileRenderer.bounds;
            Rect rectangle = Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
            Color outline = GetPhysicsSleepGizmoColor();
            Color fill = outline;
            fill.a = PhysicsSleepGizmoFillAlpha;

            var previousDepthTest = UnityEditor.Handles.zTest;
            try
            {
                UnityEditor.Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;
                var plane = Matrix4x4.Translate(new Vector3(0f, 0f, bounds.center.z));
                using (new UnityEditor.Handles.DrawingScope(Color.white, plane))
                    UnityEditor.Handles.DrawSolidRectangleWithOutline(rectangle, fill, outline);
            }
            finally
            {
                UnityEditor.Handles.zTest = previousDepthTest;
            }
        }

        private void OnDrawGizmosSelected()
        {
            const float markerRadius = 0.025f;
            Color previous = Gizmos.color;
            DrawEdge(Side.North, Color.cyan, markerRadius);
            DrawEdge(Side.East, Color.yellow, markerRadius);
            DrawEdge(Side.South, Color.magenta, markerRadius);
            DrawEdge(Side.West, Color.green, markerRadius);
            Gizmos.color = previous;
        }

        private void DrawEdge(Side side, Color color, float radius)
        {
            if (!TryGetOpenEdge(side, out int[] indices) || indices == null) return;
            Gizmos.color = color;
            foreach (int index in indices)
            {
                if (!TryGetPoint(index, out _, out Vector2 rest)) continue;
                var position = new Vector3(rest.x, rest.y, transform.position.z);
                Gizmos.DrawSphere(position, radius);
                UnityEditor.Handles.Label(position, $"{side}: {index}");
            }
        }
#endif
    }
}

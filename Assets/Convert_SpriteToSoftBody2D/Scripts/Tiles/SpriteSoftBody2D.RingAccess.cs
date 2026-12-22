using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    public partial class SpriteSoftBody2D
    {
        internal GooeySoftBodyGrid SeamSleepGrid { get; set; }
        internal GooeySoftBodyGrid VisualSeamGrid { get; set; }
        private int visualSeamFrame = -1;
        internal int VisualSeamGeometryVersion { get; private set; }

        internal bool TryGetVisualSeamMesh(out Mesh mesh, out Transform meshTransform, out Vector3[] restVertices)
        {
            mesh = softMesh;
            meshTransform = meshChild != null ? meshChild.transform : null;
            restVertices = baseVertices;
            return renderMode == SoftBodyRenderMode.MeshDeformation && mesh != null && meshTransform != null &&
                restVertices != null && restVertices.Length == mesh.vertexCount;
        }

        internal Vector3[] GetVisualSeamVertices(Mesh mesh) =>
            mesh == softMesh && visualSeamFrame == Time.frameCount ? _deformVerts : null;

        internal void UploadVisualSeamVertices(Mesh mesh)
        {
            var vertices = GetVisualSeamVertices(mesh);
            if (vertices == null) return;
            mesh.vertices = vertices;
            hasGpuVisualMesh = false;
            mesh.RecalculateBounds();
            VisualSeamGeometryVersion++;
        }
        internal bool WantsPhysicsSleepForSeams { get; private set; }
        internal bool HasPlatformSafeSeamSleep => enablePhysicsSleep && physicsSleepKeepColliders &&
            useSingleColliderSleepProxy && physicsPoints != null && physicsPoints.Length >= MinimumSleepCollisionProxyPoints;

        internal bool ApplySeamSleep(bool sleep)
        {
            if (!isActiveAndEnabled || !isSetup || _physicsCurrentlySleeping == sleep) return false;
            SetPhysicsSleep(sleep, deferWakeTransformSync: true);
            return !sleep;
        }

        /// <summary>Gets a ready ring body and its undeformed position in world space.</summary>
        public bool TryGetRingPoint(int index, out Rigidbody2D body, out Vector2 restPosition)
        {
            body = null;
            restPosition = default;
            if (!isSetup || pointBodies == null || _localSpawnPositions == null || index < 0 ||
                index >= pointBodies.Length || index >= _localSpawnPositions.Length)
                return false;

            body = pointBodies[index];
            if (body == null) return false;
            restPosition = SpawnLocalToWorld(_localSpawnPositions[index]);
            return true;
        }
    }
}

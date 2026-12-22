using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace RoundBoxGames.SpriteSoftBody2D
{
    public partial class SpriteSoftBody2D
    {
        private const string GPUVisualInterpolationResourceName = "SpriteSoftBodyVisualInterpolation";
        private const string GPUDeformKernelName = "DeformVertices";
        private const string GPUSmoothKernelName = "SmoothVertices";
        private const string GPUCopyKernelName = "CopyVerticesToMesh";
        private const int GPUThreadGroupSize = 64;
        private const float GPUMinimumBoundsSize = 0.01f;
        private const float GPUBoundsPadding = 0.05f;

        [StructLayout(LayoutKind.Sequential)]
        private struct GPUVertexInfluence
        {
            public Vector4 offsetAndWeight;
            public int handleIndex;
        }

        private ComputeShader _gpuVisualInterpolationShader;
        private GraphicsBuffer _gpuMeshVertexBuffer;
        private ComputeBuffer _gpuInfluenceBuffer;
        private ComputeBuffer _gpuVertexRangeBuffer;
        private ComputeBuffer _gpuHandlePositionBuffer;
        private ComputeBuffer _gpuHandleAngleBuffer;
        private ComputeBuffer _gpuNeighborBuffer;
        private ComputeBuffer _gpuNeighborRangeBuffer;
        private ComputeBuffer _gpuSmoothingReadBuffer;
        private ComputeBuffer _gpuSmoothingWriteBuffer;
        private Vector3[] _gpuHandlePositions;
        private float[] _gpuHandleAngles;
        private int _gpuDeformKernel = -1;
        private int _gpuSmoothKernel = -1;
        private int _gpuCopyKernel = -1;
        private int _gpuPositionStream;
        private int _gpuPositionOffset;
        private int _gpuVertexStride;
        private int _gpuResourceVertexCount;
        private int _gpuResourceHandleCount;
        private float _gpuMaximumOffsetMagnitude;
        private bool _gpuResourcesReady;
        private bool _gpuFallbackWarningLogged;

        private bool hasGpuVisualMesh;
        private static readonly Unity.Profiling.ProfilerMarker VisualDeformationMarker = new("Gooey.VisualDeformation");

        private bool TryDeformMeshOnGPU(bool stitchEdges)
        {
            if (!EnsureDeformationMapping())
                return false;

            if (!EnsureGPUVisualInterpolationResources())
                return false;

            try
            {
#if GOOEY_GPU_STITCHING
                if (stitchEdges && gpuStitchKernel < 0)
                {
                    if (!_gpuVisualInterpolationShader.HasKernel(GpuStitchKernelName))
                    {
                        gpuStitchFailed = true;
                        LogGPUFallbackOnce("GPU weld stitching kernel is unavailable; this tile will use CPU stitching.");
                        return false;
                    }
                    gpuStitchKernel = _gpuVisualInterpolationShader.FindKernel(GpuStitchKernelName);
                }
#endif

                bool hasVoronoi = HasGPUVoronoiMapping();
                PrepareGPUHandleData(hasVoronoi);
                _gpuHandlePositionBuffer.SetData(_gpuHandlePositions);
                _gpuHandleAngleBuffer.SetData(_gpuHandleAngles);

                _gpuVisualInterpolationShader.SetInt("_VertexCount", vertexCount);
                _gpuVisualInterpolationShader.SetInt("_VertexStride", _gpuVertexStride);
                _gpuVisualInterpolationShader.SetInt("_PositionOffset", _gpuPositionOffset);
                _gpuVisualInterpolationShader.SetInt("_RingHandleCount", pointCount);
                _gpuVisualInterpolationShader.SetFloat("_TangentRotationStrength",
                    enableTangentRotation ? tangentRotationStrength : 0f);
                _gpuVisualInterpolationShader.SetBuffer(_gpuDeformKernel, "_VertexRanges", _gpuVertexRangeBuffer);
                _gpuVisualInterpolationShader.SetBuffer(_gpuDeformKernel, "_Influences", _gpuInfluenceBuffer);
                _gpuVisualInterpolationShader.SetBuffer(_gpuDeformKernel, "_HandlePositions", _gpuHandlePositionBuffer);
                _gpuVisualInterpolationShader.SetBuffer(_gpuDeformKernel, "_HandleAngles", _gpuHandleAngleBuffer);
                _gpuVisualInterpolationShader.SetBuffer(_gpuDeformKernel, "_MeshVertexBuffer", _gpuMeshVertexBuffer);
                _gpuVisualInterpolationShader.Dispatch(_gpuDeformKernel,
                    Mathf.CeilToInt(vertexCount / (float)GPUThreadGroupSize), 1, 1);

                DispatchGPULaplacianSmoothing();
                UpdateGPUDeformationBounds();
                hasGpuVisualMesh = true;
#if GOOEY_GPU_STITCHING
                if (stitchEdges) BeginGpuStitchFrame();
#endif
                return true;
            }
            catch (Exception exception)
            {
                LogGPUFallbackOnce($"GPU visual interpolation failed and has switched to the CPU path. {exception.Message}");
                ReleaseGPUVisualInterpolationResources();
                return false;
            }
        }

        private bool EnsureGPUVisualInterpolationResources()
        {
            bool hasVoronoi = HasGPUVoronoiMapping();
            int handleCount = hasVoronoi && _latticePoints != null
                ? pointCount + _latticePoints.Length
                : pointCount;

            if (_gpuResourcesReady && _gpuResourceVertexCount == vertexCount &&
                _gpuResourceHandleCount == handleCount && _gpuMeshVertexBuffer != null)
                return true;

            ReleaseGPUVisualInterpolationResources();

            if (!SystemInfo.supportsComputeShaders)
            {
                LogGPUFallbackOnce("GPU visual interpolation requires compute-shader support. This device will use CPU deformation.");
                return false;
            }

            _gpuVisualInterpolationShader = Resources.Load<ComputeShader>(GPUVisualInterpolationResourceName);
            if (_gpuVisualInterpolationShader == null)
            {
                LogGPUFallbackOnce($"Could not load Resources/{GPUVisualInterpolationResourceName}.compute. CPU deformation will be used.");
                return false;
            }

            if (softMesh == null || !softMesh.isReadable || vertexCount <= 0 || handleCount <= 0)
            {
                LogGPUFallbackOnce("The runtime mesh is not readable or has no deformation data. CPU deformation will be used.");
                return false;
            }

            _gpuPositionStream = softMesh.GetVertexAttributeStream(VertexAttribute.Position);
            VertexAttributeFormat positionFormat = softMesh.GetVertexAttributeFormat(VertexAttribute.Position);
            int positionDimension = softMesh.GetVertexAttributeDimension(VertexAttribute.Position);
            if (positionFormat != VertexAttributeFormat.Float32 || positionDimension < 3)
            {
                LogGPUFallbackOnce("The mesh position stream is not Float32 XYZ. CPU deformation will be used.");
                return false;
            }

            try
            {
                _gpuDeformKernel = _gpuVisualInterpolationShader.FindKernel(GPUDeformKernelName);
                _gpuSmoothKernel = _gpuVisualInterpolationShader.FindKernel(GPUSmoothKernelName);
                _gpuCopyKernel = _gpuVisualInterpolationShader.FindKernel(GPUCopyKernelName);
                _gpuPositionOffset = softMesh.GetVertexAttributeOffset(VertexAttribute.Position);
                _gpuVertexStride = softMesh.GetVertexBufferStride(_gpuPositionStream);
                softMesh.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
                _gpuMeshVertexBuffer = softMesh.GetVertexBuffer(_gpuPositionStream);

                BuildGPUInfluenceBuffers(hasVoronoi, handleCount);
                BuildGPUNeighborBuffers();

                _gpuResourceVertexCount = vertexCount;
                _gpuResourceHandleCount = handleCount;
                _gpuResourcesReady = true;
                _gpuFallbackWarningLogged = false;
                return true;
            }
            catch (Exception exception)
            {
                LogGPUFallbackOnce($"GPU resources could not be created. CPU deformation will be used. {exception.Message}");
                ReleaseGPUVisualInterpolationResources();
                return false;
            }
        }

        private bool HasGPUVoronoiMapping()
        {
            return enableInteriorLattice && _voronoiOwner != null && _voronoiOffset != null &&
                   _voronoiWeight != null && _latticePoints != null;
        }

        private void BuildGPUInfluenceBuffers(bool hasVoronoi, int handleCount)
        {
            var influences = new List<GPUVertexInfluence>(vertexCount * Mathf.Max(1, pointCount));
            var vertexRanges = new Vector2Int[vertexCount];
            _gpuMaximumOffsetMagnitude = 0f;

            for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
            {
                int startIndex = influences.Count;
                if (hasVoronoi)
                {
                    int[] owners = _voronoiOwner[vertexIndex];
                    Vector3[] offsets = _voronoiOffset[vertexIndex];
                    float[] weights = _voronoiWeight[vertexIndex];
                    int influenceCount = Mathf.Min(owners.Length, Mathf.Min(offsets.Length, weights.Length));
                    for (int influenceIndex = 0; influenceIndex < influenceCount; influenceIndex++)
                    {
                        int owner = owners[influenceIndex];
                        if (owner < 0 || owner >= handleCount)
                            continue;

                        AddGPUInfluence(influences, owner, offsets[influenceIndex], weights[influenceIndex]);
                    }
                }
                else
                {
                    for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
                        AddGPUInfluence(influences, pointIndex, vertexOffsets[vertexIndex, pointIndex],
                            vertexWeights[vertexIndex, pointIndex]);
                }

                vertexRanges[vertexIndex] = new Vector2Int(startIndex, influences.Count - startIndex);
            }

            if (influences.Count == 0)
                throw new InvalidOperationException("No valid GPU vertex influences were generated.");

            _gpuInfluenceBuffer = new ComputeBuffer(influences.Count, Marshal.SizeOf<GPUVertexInfluence>());
            _gpuInfluenceBuffer.SetData(influences);
            _gpuVertexRangeBuffer = new ComputeBuffer(vertexRanges.Length, sizeof(int) * 2);
            _gpuVertexRangeBuffer.SetData(vertexRanges);
            _gpuHandlePositionBuffer = new ComputeBuffer(handleCount, sizeof(float) * 3);
            _gpuHandleAngleBuffer = new ComputeBuffer(handleCount, sizeof(float));
            _gpuHandlePositions = new Vector3[handleCount];
            _gpuHandleAngles = new float[handleCount];
        }

        private void AddGPUInfluence(List<GPUVertexInfluence> influences, int handleIndex, Vector3 offset, float weight)
        {
            influences.Add(new GPUVertexInfluence
            {
                offsetAndWeight = new Vector4(offset.x, offset.y, offset.z, weight),
                handleIndex = handleIndex
            });
            _gpuMaximumOffsetMagnitude = Mathf.Max(_gpuMaximumOffsetMagnitude, offset.magnitude);
        }

        private void BuildGPUNeighborBuffers()
        {
            if (_meshNeighbors == null || _meshNeighbors.Length != vertexCount)
                BuildMeshNeighbors();

            var neighbors = new List<int>();
            var neighborRanges = new Vector2Int[vertexCount];
            for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
            {
                int startIndex = neighbors.Count;
                int[] vertexNeighbors = _meshNeighbors != null ? _meshNeighbors[vertexIndex] : null;
                if (vertexNeighbors != null)
                    neighbors.AddRange(vertexNeighbors);
                neighborRanges[vertexIndex] = new Vector2Int(startIndex, neighbors.Count - startIndex);
            }

            _gpuNeighborBuffer = new ComputeBuffer(Mathf.Max(1, neighbors.Count), sizeof(int));
            _gpuNeighborBuffer.SetData(neighbors.Count > 0 ? neighbors.ToArray() : new[] { 0 });
            _gpuNeighborRangeBuffer = new ComputeBuffer(neighborRanges.Length, sizeof(int) * 2);
            _gpuNeighborRangeBuffer.SetData(neighborRanges);
            _gpuSmoothingReadBuffer = new ComputeBuffer(vertexCount, sizeof(float) * 3);
            _gpuSmoothingWriteBuffer = new ComputeBuffer(vertexCount, sizeof(float) * 3);
        }

        private void PrepareGPUHandleData(bool hasVoronoi)
        {
            Array.Clear(_gpuHandleAngles, 0, _gpuHandleAngles.Length);
            if (hasVoronoi)
                PrepareGPULatticeHandlePositions();
            else
                PrepareGPUClassicHandlePositions();

            bool shouldRotateTangents = enableTangentRotation && tangentRotationStrength > 0f &&
                                        _ringRestTangentAngles != null && pointCount >= 3;
            if (!shouldRotateTangents)
                return;

            for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                int previousIndex = (pointIndex - 1 + pointCount) % pointCount;
                int nextIndex = (pointIndex + 1) % pointCount;
                Vector3 tangent = _gpuHandlePositions[nextIndex] - _gpuHandlePositions[previousIndex];
                float liveAngle = Mathf.Atan2(tangent.y, tangent.x);
                _gpuHandleAngles[pointIndex] = Mathf.DeltaAngle(
                    _ringRestTangentAngles[pointIndex] * Mathf.Rad2Deg,
                    liveAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            }
        }

        private void PrepareGPUClassicHandlePositions()
        {
            Vector3 centroidShift = new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);
            for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                if (physicsPoints[pointIndex] == null)
                {
                    _gpuHandlePositions[pointIndex] = _localSpawnPositions != null
                        ? (Vector3)_localSpawnPositions[pointIndex]
                        : Vector3.zero;
                    continue;
                }

                if (usePartialSoftBody && useRestPositionSprings && restPoints != null &&
                    restPoints[pointIndex] != null && IsPointFrozen(pointIndex, pointCount))
                {
                    _gpuHandlePositions[pointIndex] = transform.InverseTransformPoint(
                        restPoints[pointIndex].transform.position) - centroidShift;
                }
                else if (enableMorphBounds && _pointOutOfMorphBounds != null &&
                         _pointOutOfMorphBounds[pointIndex])
                {
                    if (restPoints != null && restPoints[pointIndex] != null)
                        _gpuHandlePositions[pointIndex] = transform.InverseTransformPoint(
                            restPoints[pointIndex].transform.position) - centroidShift;
                    else if (_lastGoodLocalPositions != null)
                        _gpuHandlePositions[pointIndex] = new Vector3(
                            _lastGoodLocalPositions[pointIndex].x + _outlineCentroid.x,
                            _lastGoodLocalPositions[pointIndex].y + _outlineCentroid.y, 0f);
                    else
                        _gpuHandlePositions[pointIndex] = transform.InverseTransformPoint(
                            physicsPoints[pointIndex].transform.position);
                }
                else
                {
                    _gpuHandlePositions[pointIndex] = transform.InverseTransformPoint(
                        physicsPoints[pointIndex].transform.position);
                }
            }

            SmoothGPURingHandles();
        }

        private void PrepareGPULatticeHandlePositions()
        {
            Vector3 centroidShift = new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);
            for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                if (physicsPoints[pointIndex] == null)
                {
                    _gpuHandlePositions[pointIndex] = (Vector3)_localSpawnPositions[pointIndex];
                    continue;
                }

                if (usePartialSoftBody && useRestPositionSprings && restPoints != null &&
                    restPoints[pointIndex] != null && IsPointFrozen(pointIndex, pointCount))
                    _gpuHandlePositions[pointIndex] = transform.InverseTransformPoint(
                        restPoints[pointIndex].transform.position) - centroidShift;
                else if (enableMorphBounds && _pointOutOfMorphBounds != null && _pointOutOfMorphBounds[pointIndex])
                {
                    if (restPoints != null && restPoints[pointIndex] != null)
                        _gpuHandlePositions[pointIndex] = transform.InverseTransformPoint(
                            restPoints[pointIndex].transform.position) - centroidShift;
                    else if (_lastGoodLocalPositions != null)
                        _gpuHandlePositions[pointIndex] = new Vector3(
                            _lastGoodLocalPositions[pointIndex].x,
                            _lastGoodLocalPositions[pointIndex].y, 0f);
                }
                else
                    _gpuHandlePositions[pointIndex] = transform.InverseTransformPoint(
                        physicsPoints[pointIndex].transform.position) - centroidShift;
            }

            for (int latticeIndex = 0; latticeIndex < _latticePoints.Length; latticeIndex++)
            {
                int handleIndex = pointCount + latticeIndex;
                if (_latticePoints[latticeIndex] == null)
                {
                    _gpuHandlePositions[handleIndex] = _latticeLocalRestPositions != null &&
                                                       latticeIndex < _latticeLocalRestPositions.Length
                        ? (Vector3)_latticeLocalRestPositions[latticeIndex]
                        : Vector3.zero;
                }
                else if (enableMorphBounds && _latticePointOutOfMorphBounds != null &&
                         latticeIndex < _latticePointOutOfMorphBounds.Length &&
                         _latticePointOutOfMorphBounds[latticeIndex])
                {
                    if (_latticeRestPoints != null && latticeIndex < _latticeRestPoints.Length &&
                        _latticeRestPoints[latticeIndex] != null)
                        _gpuHandlePositions[handleIndex] = transform.InverseTransformPoint(
                            _latticeRestPoints[latticeIndex].transform.position) - centroidShift;
                    else if (_latticeLastGoodLocalPositions != null)
                        _gpuHandlePositions[handleIndex] = (Vector3)_latticeLastGoodLocalPositions[latticeIndex];
                }
                else
                    _gpuHandlePositions[handleIndex] = transform.InverseTransformPoint(
                        _latticePoints[latticeIndex].transform.position) - centroidShift;
            }

            if (latticeArrangement == LatticeArrangement.UniformGrid ||
                latticeArrangement == LatticeArrangement.SkinnedMeshVertices)
                SmoothGPURingHandles();
        }

        private void SmoothGPURingHandles()
        {
            if (!enableRingSmoothing || ringSmoothStrength <= 0f || pointCount <= 2)
                return;

            if (_ringSmoothBuffer == null || _ringSmoothBuffer.Length < pointCount)
                _ringSmoothBuffer = new Vector3[pointCount];

            for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                int previousIndex = (pointIndex - 1 + pointCount) % pointCount;
                int nextIndex = (pointIndex + 1) % pointCount;
                _ringSmoothBuffer[pointIndex] = Vector3.Lerp(
                    _gpuHandlePositions[pointIndex],
                    (_gpuHandlePositions[previousIndex] + _gpuHandlePositions[pointIndex] +
                     _gpuHandlePositions[nextIndex]) / 3f,
                    ringSmoothStrength);
            }

            Array.Copy(_ringSmoothBuffer, _gpuHandlePositions, pointCount);
        }

        private void DispatchGPULaplacianSmoothing()
        {
            if (!enableLaplacianSmoothing || _meshNeighbors == null || laplacianStrength <= 0f ||
                laplacianIterations <= 0)
                return;

            _gpuVisualInterpolationShader.SetInt("_VertexCount", vertexCount);
            _gpuVisualInterpolationShader.SetInt("_VertexStride", _gpuVertexStride);
            _gpuVisualInterpolationShader.SetInt("_PositionOffset", _gpuPositionOffset);
            _gpuVisualInterpolationShader.SetFloat("_LaplacianStrength", laplacianStrength);
            _gpuVisualInterpolationShader.SetBuffer(_gpuSmoothKernel, "_NeighborRanges", _gpuNeighborRangeBuffer);
            _gpuVisualInterpolationShader.SetBuffer(_gpuSmoothKernel, "_Neighbors", _gpuNeighborBuffer);
            _gpuVisualInterpolationShader.SetBuffer(_gpuSmoothKernel, "_MeshVertexBuffer", _gpuMeshVertexBuffer);

            int dispatchCount = Mathf.CeilToInt(vertexCount / (float)GPUThreadGroupSize);
            for (int iteration = 0; iteration < laplacianIterations; iteration++)
            {
                _gpuVisualInterpolationShader.SetBuffer(_gpuSmoothKernel, "_SmoothedVertices", _gpuSmoothingWriteBuffer);
                _gpuVisualInterpolationShader.Dispatch(_gpuSmoothKernel, dispatchCount, 1, 1);
                _gpuVisualInterpolationShader.SetBuffer(_gpuCopyKernel, "_SmoothedVertices", _gpuSmoothingWriteBuffer);
                _gpuVisualInterpolationShader.SetBuffer(_gpuCopyKernel, "_MeshVertexBuffer", _gpuMeshVertexBuffer);
                _gpuVisualInterpolationShader.Dispatch(_gpuCopyKernel, dispatchCount, 1, 1);
            }
        }

        private void UpdateGPUDeformationBounds()
        {
            if (_gpuHandlePositions == null || _gpuHandlePositions.Length == 0)
                return;

            Vector3 minimum = _gpuHandlePositions[0];
            Vector3 maximum = _gpuHandlePositions[0];
            for (int handleIndex = 1; handleIndex < _gpuHandlePositions.Length; handleIndex++)
            {
                minimum = Vector3.Min(minimum, _gpuHandlePositions[handleIndex]);
                maximum = Vector3.Max(maximum, _gpuHandlePositions[handleIndex]);
            }

            float padding = _gpuMaximumOffsetMagnitude + GPUBoundsPadding;
            Vector3 size = maximum - minimum + Vector3.one * (padding * 2f);
            size.x = Mathf.Max(size.x, GPUMinimumBoundsSize);
            size.y = Mathf.Max(size.y, GPUMinimumBoundsSize);
            size.z = Mathf.Max(size.z, GPUMinimumBoundsSize);
            softMesh.bounds = new Bounds((minimum + maximum) * 0.5f, size);
        }

        private void LogGPUFallbackOnce(string message)
        {
            if (_gpuFallbackWarningLogged)
                return;

            _gpuFallbackWarningLogged = true;
            Debug.LogWarning($"[SpriteSoftBody2D] '{name}': {message}", this);
        }


        private void OnDisable()
        {
            ReleaseGPUVisualInterpolationResources();
        }

        private void ReleaseGPUVisualInterpolationResources()
        {
#if GOOEY_GPU_STITCHING
            ReleaseGpuStitchResources();
#endif
            _gpuMeshVertexBuffer?.Dispose();
            _gpuInfluenceBuffer?.Release();
            _gpuVertexRangeBuffer?.Release();
            _gpuHandlePositionBuffer?.Release();
            _gpuHandleAngleBuffer?.Release();
            _gpuNeighborBuffer?.Release();
            _gpuNeighborRangeBuffer?.Release();
            _gpuSmoothingReadBuffer?.Release();
            _gpuSmoothingWriteBuffer?.Release();

            _gpuMeshVertexBuffer = null;
            _gpuInfluenceBuffer = null;
            _gpuVertexRangeBuffer = null;
            _gpuHandlePositionBuffer = null;
            _gpuHandleAngleBuffer = null;
            _gpuNeighborBuffer = null;
            _gpuNeighborRangeBuffer = null;
            _gpuSmoothingReadBuffer = null;
            _gpuSmoothingWriteBuffer = null;
            _gpuHandlePositions = null;
            _gpuHandleAngles = null;
            _gpuResourcesReady = false;
            _gpuResourceVertexCount = 0;
            _gpuResourceHandleCount = 0;
            _gpuMaximumOffsetMagnitude = 0f;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[DisallowMultipleComponent]
public class PSBSilhouetteOutline2D : MonoBehaviour
{
    [Header("Targets")]
    public Transform targetRoot;
    public LineRenderer lineRenderer;

    [Header("Outline Shape")]
    [Min(0f)] public float outlineThickness = 0.10f;
    [Range(0, 4)] public int smoothingIterations = 3;
    [Range(32, 256)] public int maxGridResolution = 160;

    [Header("Silhouette Sampling")]
    public bool useAlphaMask = true;
    [Range(0.01f, 0.9f)] public float alphaThreshold = 0.1f;
    public bool includeInactive = false;

    [Header("LineRenderer Visuals")]
    [Tooltip("Thin stroke width in world units. Keep this small (0.02–0.05); use Outline Thickness for aura distance.")]
    [Min(0.001f)] public float lineWidth = 0.035f;
    public Color lineColor = new Color(0.2f, 0.9f, 1f, 1f);
    public bool drawBehindTarget = true;
    public int sortingOrderOffset = -1;

    [Header("Performance")]
    [Range(1, 10)] public int updateEveryNFrames = 1;

    // Buffers
    private bool[] _mask;
    private int[] _dist;
    private readonly List<Vector2> _contour = new List<Vector2>(512);
    private readonly List<Vector2> _temp = new List<Vector2>(512);

    private readonly Dictionary<Texture2D, Color32[]> _alphaCache = new Dictionary<Texture2D, Color32[]>();
    private readonly HashSet<Texture2D> _alphaFailed = new HashSet<Texture2D>();

    private Mesh _bakedMesh;
    private readonly HashSet<SkinnedMeshRenderer> _processedSmrs = new HashSet<SkinnedMeshRenderer>();
    private readonly List<Renderer> _renderers = new List<Renderer>();
    private readonly List<GeomPiece> _pieces = new List<GeomPiece>();
    private int _frameCounter;
    private Material _runtimeMaterial;

    private static readonly int[] NX = { 1, 1, 0, -1, -1, -1, 0, 1 };
    private static readonly int[] NY = { 0, -1, -1, -1, 0, 1, 1, 1 };

    private struct GeomPiece
    {
        public Vector3[] verts;
        public int[] tris;
        public Vector2[] uvs;
        public Color32[] alphaPixels;
        public int texW, texH;
        public bool useAlpha;
    }

    private void Awake()
    {
        if (targetRoot == null) targetRoot = transform;
        EnsureLineRenderer();
    }

    private void OnEnable()
    {
        if (targetRoot == null) targetRoot = transform;
        EnsureLineRenderer();
        RebuildOutline();
    }

    private void OnValidate()
    {
        if (targetRoot == null) targetRoot = transform;
        if (isActiveAndEnabled) RebuildOutline();
    }

    private void LateUpdate()
    {
        if (Application.isPlaying)
        {
            _frameCounter++;
            if (_frameCounter % Mathf.Max(1, updateEveryNFrames) != 0) return;
        }
        RebuildOutline();
    }

    private void OnDestroy()
    {
        if (_runtimeMaterial != null)
        {
            if (Application.isPlaying) Destroy(_runtimeMaterial);
            else DestroyImmediate(_runtimeMaterial);
        }
        if (_bakedMesh != null)
        {
            if (Application.isPlaying) Destroy(_bakedMesh);
            else DestroyImmediate(_bakedMesh);
        }
    }

    [ContextMenu("Force Rebuild Outline")]
    public void RebuildOutline()
    {
        if (targetRoot == null) targetRoot = transform;
        EnsureLineRenderer();

        CollectRenderers();
        CollectGeometry(out Vector2 worldMin, out Vector2 worldMax);

        if (_pieces.Count == 0)
        {
            lineRenderer.enabled = false;
            lineRenderer.positionCount = 0;
            return;
        }

        lineRenderer.enabled = true;

        float pad = outlineThickness + 0.08f;
        worldMin -= new Vector2(pad, pad);
        worldMax += new Vector2(pad, pad);

        float worldW = Mathf.Max(0.001f, worldMax.x - worldMin.x);
        float worldH = Mathf.Max(0.001f, worldMax.y - worldMin.y);
        float cellSize = Mathf.Max(worldW, worldH) / Mathf.Max(8, maxGridResolution);

        int gridW = Mathf.Max(4, Mathf.CeilToInt(worldW / cellSize));
        int gridH = Mathf.Max(4, Mathf.CeilToInt(worldH / cellSize));
        int maskW = gridW + 2;
        int maskH = gridH + 2;

        EnsureMaskBuffers(maskW, maskH);

        for (int i = 0; i < _pieces.Count; i++)
            RasterizeGeometry(_pieces[i], worldMin, cellSize, maskW, maskH);

        float effectiveThickness = outlineThickness + (smoothingIterations > 0 ? cellSize * 0.5f : 0f);
        ChamferDilate(effectiveThickness, cellSize, maskW, maskH);

        TraceOuterContour(maskW, maskH, _contour);
        if (_contour.Count < 3)
        {
            lineRenderer.positionCount = 0;
            return;
        }

        RemoveHairpins(_contour);
        SmoothContour(_contour, smoothingIterations);
        ApplyToLineRenderer(_contour, worldMin, cellSize);
    }

    // ── Geometry collection ─────────────────────────────────────────────────

    private void CollectRenderers()
    {
        _renderers.Clear();
        targetRoot.GetComponentsInChildren(includeInactive, _renderers);
    }

    private void CollectGeometry(out Vector2 worldMin, out Vector2 worldMax)
    {
        _pieces.Clear();
        _processedSmrs.Clear();

        bool hasAny = false;
        worldMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        worldMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

        for (int r = 0; r < _renderers.Count; r++)
        {
            Renderer rend = _renderers[r];
            if (rend == null) continue;
            if (!includeInactive && !rend.gameObject.activeInHierarchy) continue;
            if (!rend.enabled) continue;

            SkinnedMeshRenderer smr = rend as SkinnedMeshRenderer;
            if (smr != null)
            {
                if (!_processedSmrs.Add(smr)) continue;
                AddSkinnedMesh(smr, ref hasAny, ref worldMin, ref worldMax);
                continue;
            }

            SpriteRenderer sr = rend as SpriteRenderer;
            if (sr != null)
            {
                SkinnedMeshRenderer siblingSmr = sr.GetComponent<SkinnedMeshRenderer>();
                if (siblingSmr != null && siblingSmr.enabled) continue;

                AddSpriteRenderer(sr, ref hasAny, ref worldMin, ref worldMax);
                continue;
            }

            MeshFilter mf = rend.GetComponent<MeshFilter>();
            MeshRenderer mr = rend as MeshRenderer;
            if (mr != null && mf != null && mf.sharedMesh != null)
                AddMesh(mf.sharedMesh, rend.transform.localToWorldMatrix, null, ref hasAny, ref worldMin, ref worldMax);
        }
    }

    private void AddSpriteRenderer(SpriteRenderer sr, ref bool hasAny, ref Vector2 worldMin, ref Vector2 worldMax)
    {
        Sprite sprite = sr.sprite;
        if (sprite == null) return;
        if (sr.color.a < 0.005f) return;

        var rawVerts = sprite.vertices;
        if (rawVerts == null || rawVerts.Length == 0) return;

        Vector3[] localVerts = new Vector3[rawVerts.Length];
        for (int i = 0; i < rawVerts.Length; i++)
        {
            Vector2 v2 = rawVerts[i];
            localVerts[i] = new Vector3(v2.x, v2.y, 0f);
        }

        Vector2[] localUvs = sprite.uv;
        ushort[] trisU = sprite.triangles;
        if (localUvs == null || localUvs.Length != localVerts.Length || trisU == null || trisU.Length < 3)
            return;

        Matrix4x4 m = sr.transform.localToWorldMatrix;
        bool flipX = sr.flipX;
        bool flipY = sr.flipY;

        Vector3[] worldVerts = new Vector3[localVerts.Length];
        for (int i = 0; i < localVerts.Length; i++)
        {
            Vector3 v = localVerts[i];
            if (flipX) v.x = -v.x;
            if (flipY) v.y = -v.y;
            v = m.MultiplyPoint3x4(v);
            worldVerts[i] = v;
            ExpandBounds(v, ref hasAny, ref worldMin, ref worldMax);
        }

        int[] tris = new int[trisU.Length];
        for (int i = 0; i < trisU.Length; i++) tris[i] = trisU[i];

        Color32[] alphaPixels = null;
        bool useAlpha = false;
        if (useAlphaMask && sprite.texture != null)
        {
            alphaPixels = GetReadableAlphaPixels(sprite.texture);
            if (alphaPixels != null)
            {
                useAlpha = true;
                if (flipX || flipY)
                {
                    Vector2[] flipped = new Vector2[localUvs.Length];
                    for (int i = 0; i < localUvs.Length; i++)
                    {
                        float u = flipX ? 1f - localUvs[i].x : localUvs[i].x;
                        float v = flipY ? 1f - localUvs[i].y : localUvs[i].y;
                        flipped[i] = new Vector2(u, v);
                    }
                    localUvs = flipped;
                }
            }
        }

        _pieces.Add(new GeomPiece
        {
            verts = worldVerts,
            tris = tris,
            uvs = localUvs,
            alphaPixels = alphaPixels,
            texW = sprite.texture != null ? sprite.texture.width : 0,
            texH = sprite.texture != null ? sprite.texture.height : 0,
            useAlpha = useAlpha
        });
    }

    private void AddSkinnedMesh(SkinnedMeshRenderer smr, ref bool hasAny, ref Vector2 worldMin, ref Vector2 worldMax)
    {
        if (_bakedMesh == null) _bakedMesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };

        // Bake in SMR local space (no scale); localToWorldMatrix applies scale once.
        smr.BakeMesh(_bakedMesh, false);
        Mesh mesh = _bakedMesh;
        if (mesh == null || mesh.vertexCount == 0) return;

        // Resolve texture from sibling SpriteRenderer or shared material.
        Texture2D tex = null;
        SpriteRenderer sr = smr.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
            tex = sr.sprite.texture;
        if (tex == null && smr.sharedMaterial != null)
            tex = smr.sharedMaterial.mainTexture as Texture2D;

        AddMesh(mesh, smr.transform.localToWorldMatrix, tex, ref hasAny, ref worldMin, ref worldMax);
    }

    private void AddMesh(Mesh mesh, Matrix4x4 matrix, Texture2D tex,
        ref bool hasAny, ref Vector2 worldMin, ref Vector2 worldMax)
    {
        Vector3[] localVerts = mesh.vertices;
        int[] tris = mesh.triangles;
        if (localVerts == null || localVerts.Length == 0 || tris == null || tris.Length < 3)
            return;

        Vector2[] uvs = mesh.uv;
        Vector3[] worldVerts = new Vector3[localVerts.Length];

        for (int i = 0; i < localVerts.Length; i++)
        {
            Vector3 v = matrix.MultiplyPoint3x4(localVerts[i]);
            worldVerts[i] = v;
            ExpandBounds(v, ref hasAny, ref worldMin, ref worldMax);
        }

        Color32[] alphaPixels = null;
        bool useAlpha = false;
        if (useAlphaMask && tex != null && uvs != null && uvs.Length == localVerts.Length)
        {
            alphaPixels = GetReadableAlphaPixels(tex);
            if (alphaPixels != null) useAlpha = true;
        }

        _pieces.Add(new GeomPiece
        {
            verts = worldVerts,
            tris = tris,
            uvs = uvs,
            alphaPixels = alphaPixels,
            texW = tex != null ? tex.width : 0,
            texH = tex != null ? tex.height : 0,
            useAlpha = useAlpha
        });
    }

    private static void ExpandBounds(Vector3 v, ref bool hasAny, ref Vector2 min, ref Vector2 max)
    {
        if (!hasAny)
        {
            min = max = new Vector2(v.x, v.y);
            hasAny = true;
        }
        else
        {
            if (v.x < min.x) min.x = v.x;
            if (v.y < min.y) min.y = v.y;
            if (v.x > max.x) max.x = v.x;
            if (v.y > max.y) max.y = v.y;
        }
    }

    // ── Alpha cache ─────────────────────────────────────────────────────────

    private Color32[] GetReadableAlphaPixels(Texture2D tex)
    {
        if (tex == null) return null;
        if (_alphaCache.TryGetValue(tex, out Color32[] cached)) return cached;
        if (_alphaFailed.Contains(tex)) return null;

        Color32[] pixels = null;
        if (tex.isReadable)
        {
            try { pixels = tex.GetPixels32(); }
            catch { pixels = null; }
        }

        if (pixels == null)
        {
            try
            {
                RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(tex, rt);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;

                Texture2D readable = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0, false);
                readable.Apply(false, false);
                pixels = readable.GetPixels32();

                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                if (Application.isPlaying) Destroy(readable);
                else DestroyImmediate(readable);
            }
            catch { pixels = null; }
        }

        if (pixels != null)
        {
            _alphaCache[tex] = pixels;
            return pixels;
        }

        _alphaFailed.Add(tex);
        return null;
    }

    // ── Rasterization ───────────────────────────────────────────────────────

    private void EnsureMaskBuffers(int w, int h)
    {
        int len = w * h;
        if (_mask == null || _mask.Length != len) _mask = new bool[len];
        else System.Array.Clear(_mask, 0, len);
        if (_dist == null || _dist.Length != len) _dist = new int[len];
    }

    private void RasterizeGeometry(GeomPiece g, Vector2 worldMin, float cellSize, int maskW, int maskH)
    {
        Vector3[] verts = g.verts;
        int[] tris = g.tris;
        float invCell = 1f / cellSize;

        for (int t = 0; t < tris.Length; t += 3)
        {
            int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
            if (i0 >= verts.Length || i1 >= verts.Length || i2 >= verts.Length) continue;

            Vector2 p0 = new Vector2((verts[i0].x - worldMin.x) * invCell + 1f, (verts[i0].y - worldMin.y) * invCell + 1f);
            Vector2 p1 = new Vector2((verts[i1].x - worldMin.x) * invCell + 1f, (verts[i1].y - worldMin.y) * invCell + 1f);
            Vector2 p2 = new Vector2((verts[i2].x - worldMin.x) * invCell + 1f, (verts[i2].y - worldMin.y) * invCell + 1f);

            float minX = Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x));
            float maxX = Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x));
            float minY = Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y));
            float maxY = Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y));

            int x0 = Mathf.Clamp(Mathf.FloorToInt(minX), 0, maskW - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX), 0, maskW - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(minY), 0, maskH - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(maxY), 0, maskH - 1);

            float area = Edge(p0, p1, p2);
            if (Mathf.Abs(area) < 1e-6f) continue;
            float invArea = 1f / area;

            bool alpha = g.useAlpha && g.uvs != null && g.alphaPixels != null && g.texW > 0 && g.texH > 0;
            Vector2 uv0 = Vector2.zero, uv1 = Vector2.zero, uv2 = Vector2.zero;
            if (alpha)
            {
                if (i0 >= g.uvs.Length || i1 >= g.uvs.Length || i2 >= g.uvs.Length) alpha = false;
                else { uv0 = g.uvs[i0]; uv1 = g.uvs[i1]; uv2 = g.uvs[i2]; }
            }

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int idx = x + y * maskW;
                    if (_mask[idx]) continue;

                    Vector2 p = new Vector2(x, y);
                    float w0 = Edge(p1, p2, p) * invArea;
                    float w1 = Edge(p2, p0, p) * invArea;
                    float w2 = 1f - w0 - w1;
                    if (w0 < -0.001f || w1 < -0.001f || w2 < -0.001f) continue;

                    if (alpha)
                    {
                        float u = uv0.x * w0 + uv1.x * w1 + uv2.x * w2;
                        float v = uv0.y * w0 + uv1.y * w1 + uv2.y * w2;
                        int tx = Mathf.Clamp((int)(u * (g.texW - 1)), 0, g.texW - 1);
                        int ty = Mathf.Clamp((int)(v * (g.texH - 1)), 0, g.texH - 1);
                        if (g.alphaPixels[tx + ty * g.texW].a < alphaThreshold * 255f) continue;
                    }

                    _mask[idx] = true;
                }
            }
        }
    }

    private static float Edge(Vector2 a, Vector2 b, Vector2 c)
    {
        return (c.x - a.x) * (b.y - a.y) - (c.y - a.y) * (b.x - a.x);
    }

    // ── Chamfer 3-4 dilation (smooth rounded) ───────────────────────────────

    private void ChamferDilate(float radiusWorld, float cellSize, int maskW, int maskH)
    {
        if (radiusWorld <= 0f) return;

        const int INF = 1000000;
        const int O = 3; // orthogonal weight (1 cell)
        const int D = 4; // diagonal weight (~sqrt(2) cells)
        int limit = Mathf.Max(1, Mathf.RoundToInt(radiusWorld / cellSize * O));

        int len = maskW * maskH;
        for (int i = 0; i < len; i++)
            _dist[i] = _mask[i] ? 0 : INF;

        // Forward pass
        for (int y = 0; y < maskH; y++)
        {
            for (int x = 0; x < maskW; x++)
            {
                int idx = x + y * maskW;
                int d = _dist[idx];
                if (d == 0) continue;

                if (x > 0) d = Mathf.Min(d, _dist[idx - 1] + O);
                if (y > 0)
                {
                    d = Mathf.Min(d, _dist[idx - maskW] + O);
                    if (x > 0) d = Mathf.Min(d, _dist[idx - maskW - 1] + D);
                    if (x < maskW - 1) d = Mathf.Min(d, _dist[idx - maskW + 1] + D);
                }
                _dist[idx] = d;
            }
        }

        // Backward pass
        for (int y = maskH - 1; y >= 0; y--)
        {
            for (int x = maskW - 1; x >= 0; x--)
            {
                int idx = x + y * maskW;
                int d = _dist[idx];
                if (d == 0) continue;

                if (x < maskW - 1) d = Mathf.Min(d, _dist[idx + 1] + O);
                if (y < maskH - 1)
                {
                    d = Mathf.Min(d, _dist[idx + maskW] + O);
                    if (x < maskW - 1) d = Mathf.Min(d, _dist[idx + maskW + 1] + D);
                    if (x > 0) d = Mathf.Min(d, _dist[idx + maskW - 1] + D);
                }
                _dist[idx] = d;
            }
        }

        for (int i = 0; i < len; i++)
            _mask[i] = _dist[i] <= limit;
    }

    // ── Contour trace & cleanup ─────────────────────────────────────────────

    private void TraceOuterContour(int maskW, int maskH, List<Vector2> result)
    {
        result.Clear();
        int startX = -1, startY = -1;

        for (int y = maskH - 1; y >= 0 && startX < 0; y--)
        {
            for (int x = 0; x < maskW; x++)
            {
                if (_mask[x + y * maskW]) { startX = x; startY = y; break; }
            }
        }
        if (startX < 0) return;

        int cx = startX, cy = startY;
        int backX = (startX > 0 && _mask[(startX - 1) + startY * maskW]) ? startX : startX - 1;
        int backY = (startX > 0 && _mask[(startX - 1) + startY * maskW]) ? startY + 1 : startY;

        int firstDir = -1;
        int maxSteps = maskW * maskH * 4;
        int step = 0;

        while (step++ < maxSteps)
        {
            result.Add(new Vector2(cx, cy));

            int dirIndex = FindNeighborIndex(backX - cx, backY - cy);
            if (dirIndex < 0) dirIndex = 0;

            bool found = false;
            int nextX = cx, nextY = cy, newBackX = backX, newBackY = backY;

            for (int offset = 1; offset <= 8; offset++)
            {
                int k = (dirIndex + offset) & 7;
                int nx = cx + NX[k];
                int ny = cy + NY[k];
                if (nx < 0 || nx >= maskW || ny < 0 || ny >= maskH) continue;

                if (_mask[nx + ny * maskW])
                {
                    int prevK = (k - 1 + 8) & 7;
                    newBackX = cx + NX[prevK];
                    newBackY = cy + NY[prevK];
                    nextX = nx; nextY = ny;
                    found = true;
                    break;
                }
            }
            if (!found) break;

            int moveDir = FindNeighborIndex(nextX - cx, nextY - cy);
            cx = nextX; cy = nextY;
            backX = newBackX; backY = newBackY;

            if (firstDir < 0) firstDir = moveDir;
            if (cx == startX && cy == startY && moveDir == firstDir && result.Count > 2)
                break;
        }
    }

    private static int FindNeighborIndex(int dx, int dy)
    {
        for (int i = 0; i < 8; i++)
            if (NX[i] == dx && NY[i] == dy) return i;
        return -1;
    }

    private void RemoveHairpins(List<Vector2> pts)
    {
        if (pts.Count < 4) return;
        _temp.Clear();

        for (int i = 0; i < pts.Count; i++)
        {
            Vector2 prev = pts[(i - 1 + pts.Count) % pts.Count];
            Vector2 curr = pts[i];
            Vector2 next = pts[(i + 1) % pts.Count];

            // Remove immediate 180-degree backtrack
            if (Vector2.Dot(curr - prev, next - curr) < -0.5f)
                continue;

            _temp.Add(curr);
        }

        if (_temp.Count >= 3)
        {
            pts.Clear();
            pts.AddRange(_temp);
        }
    }

    private void SmoothContour(List<Vector2> contour, int iterations)
    {
        if (contour.Count < 4 || iterations <= 0) return;

        for (int it = 0; it < iterations; it++)
        {
            // Laplacian smoothing pass
            _temp.Clear();
            int n = contour.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = contour[(i - 1 + n) % n];
                Vector2 curr = contour[i];
                Vector2 next = contour[(i + 1) % n];
                _temp.Add(curr * 0.5f + prev * 0.25f + next * 0.25f);
            }
            contour.Clear();
            contour.AddRange(_temp);
        }

        // Final Chaikin pass
        _temp.Clear();
        int count = contour.Count;
        for (int i = 0; i < count; i++)
        {
            Vector2 p0 = contour[i];
            Vector2 p1 = contour[(i + 1) % count];
            _temp.Add(p0 * 0.75f + p1 * 0.25f);
            _temp.Add(p0 * 0.25f + p1 * 0.75f);
        }
        contour.Clear();
        contour.AddRange(_temp);
    }

    // ── LineRenderer output ─────────────────────────────────────────────────

    private void ApplyToLineRenderer(List<Vector2> contour, Vector2 worldMin, float cellSize)
    {
        int count = contour.Count;
        lineRenderer.loop = true;
        lineRenderer.positionCount = count;
        lineRenderer.useWorldSpace = true; // true world units, independent of parent scale

        for (int i = 0; i < count; i++)
        {
            Vector2 gridPos = contour[i];
            float wx = worldMin.x + (gridPos.x - 1f) * cellSize;
            float wy = worldMin.y + (gridPos.y - 1f) * cellSize;
            lineRenderer.SetPosition(i, new Vector3(wx, wy, 0f));
        }
    }

    private void EnsureLineRenderer()
    {
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null)
                lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        lineRenderer.alignment = LineAlignment.TransformZ; // stays flat in XY, no view-miter spikes
        lineRenderer.textureMode = LineTextureMode.Stretch;
        lineRenderer.numCornerVertices = 1;
        lineRenderer.numCapVertices = 0;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.startColor = lineColor;
        lineRenderer.endColor = lineColor;
        lineRenderer.useWorldSpace = true;
        lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        if (lineRenderer.sharedMaterial == null)
        {
            if (_runtimeMaterial == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Unlit/Color");
                if (sh != null)
                {
                    _runtimeMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    _runtimeMaterial.color = lineColor;
                }
            }
            if (_runtimeMaterial != null)
                lineRenderer.sharedMaterial = _runtimeMaterial;
        }
        else if (lineRenderer.sharedMaterial.HasProperty("_Color"))
        {
            lineRenderer.sharedMaterial.color = lineColor;
        }

        if (targetRoot != null)
        {
            SpriteRenderer firstSr = targetRoot.GetComponentInChildren<SpriteRenderer>(false);
            if (firstSr != null)
            {
                lineRenderer.sortingLayerID = firstSr.sortingLayerID;
                lineRenderer.sortingOrder = firstSr.sortingOrder +
                    (drawBehindTarget ? -Mathf.Abs(sortingOrderOffset) : Mathf.Abs(sortingOrderOffset));
            }
        }
    }
}

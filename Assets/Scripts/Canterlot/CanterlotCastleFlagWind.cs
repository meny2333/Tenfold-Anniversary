using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

// Animates the two pink castle flags embedded in foreground_doubletower_0.
// The authored FBX mesh and scene remain unchanged. At runtime we use an index-only
// copy of the source mesh, remove the two flag islands, and draw them with separate
// readable meshes. All temporary objects are DontSave and restored on disable.
[DisallowMultipleComponent]
[ExecuteAlways]
public sealed class CanterlotCastleFlagWind : MonoBehaviour
{
    const string SourceRendererPath =
        "CanterlotRightReplacementRoot/CanterlotRightSource/foreground_doubletower_0";

    // Bounds measured directly from the live Unity mesh (audit_live4).
    // Live space = (-GLBx, -GLBz, GLBy) with the UV V flipped; the flags are the
    // only two 2-triangle / 4-vertex islands in foreground_doubletower_0.
    // Bounds are widened by a small margin so exact vertex hits still satisfy Inside().
    static readonly Vector3 FlagAMin = new Vector3(-0.885f, -3.629f, -2.243f);
    static readonly Vector3 FlagAMax = new Vector3(-0.507f, -3.519f, -2.240f);
    static readonly Vector2 FlagAUvMin = new Vector2(0.275f, 0.814f);
    static readonly Vector2 FlagAUvMax = new Vector2(0.376f, 0.848f);
    static readonly Vector3 FlagBMin = new Vector3(-1.102f, -3.439f, -1.958f);
    static readonly Vector3 FlagBMax = new Vector3(-0.724f, -3.257f, -1.954f);
    static readonly Vector2 FlagBUvMin = new Vector2(0.575f, 0.864f);
    static readonly Vector2 FlagBUvMax = new Vector2(0.713f, 0.933f);

    const int AcrossSegments = 12;
    const int DownSegments = 3;
    const float WaveAmplitude = 0.045f;
    const float WaveAngularSpeed = 2.35f;
    const float BaseCycles = 0.32f;
    const float PhaseOffset = 0.63f;

    public PlayableDirector director;

    sealed class FlagState
    {
        public string name;
        public Mesh source;
        public int[] sourceTriangles;
        public int[] sourceVertices;
        public Vector2[] sourceUvs;
        public Vector3[] restVertices;
        public Vector3[] restNormals;
        public int pinAxis;
        public float pinCoordinate;
        public float freeCoordinate;
        public Mesh mesh;
        public GameObject gameObject;
        public MeshRenderer renderer;
        public Vector3[] vertices;
        public Vector3[] normals;
        public Vector2[] uvs;
        public int[] triangles;
        public float phase;
        public int rootEdgeVertexCount;
        public int staticOtherVertexCount;
    }

    readonly List<FlagState> flags = new List<FlagState>();
    GameObject sourceRendererObject;
    GameObject generatedRoot;
    MeshRenderer sourceRenderer;
    Mesh originalMesh;
    Mesh sourceWithoutFlags;
    bool prepared;
    bool subscribed;
    bool restoring;

    public bool IsPrepared { get { return prepared; } }
    public int FlagCount { get { return flags.Count; } }
    public int FlagTriangleCount
    {
        get
        {
            int total = 0;
            foreach (var flag in flags) total += flag.triangles.Length / 3;
            return total;
        }
    }

    public MeshRenderer[] GetFlagRenderers()
    {
        var result = new MeshRenderer[flags.Count];
        for (int i = 0; i < flags.Count; i++) result[i] = flags[i].renderer;
        return result;
    }

    public Bounds GetFlagWorldBounds()
    {
        if (flags.Count == 0) return new Bounds();
        var bounds = flags[0].renderer.bounds;
        for (int i = 1; i < flags.Count; i++) bounds.Encapsulate(flags[i].renderer.bounds);
        return bounds;
    }

    // Minimal entry point for a single install + deterministic pose at the
    // director's current time. Used by the read/render review to validate the
    // live flag meshes without driving the full builder.
    public void InstallAndRender()
    {
        EnsureSetup();
        SyncNow();
    }

    void OnEnable()
    {
        Camera.onPreCull += BeforeCameraRender;
        subscribed = true;
        EnsureSetup();
    }

    void OnDisable()
    {
        if (subscribed)
        {
            Camera.onPreCull -= BeforeCameraRender;
            subscribed = false;
        }
        RestoreBeforeSave();
    }

    void OnDestroy()
    {
        if (subscribed)
        {
            Camera.onPreCull -= BeforeCameraRender;
            subscribed = false;
        }
        RestoreBeforeSave();
    }

    void LateUpdate()
    {
        SyncNow();
    }

    void BeforeCameraRender(Camera camera)
    {
        if (camera && camera.cameraType == CameraType.Game &&
            camera.gameObject.scene == gameObject.scene)
            SyncNow();
    }

    bool ResolveDirector()
    {
        if (director) return true;
        var playback = GameObject.Find("Canterlot_Playback");
        if (playback) director = playback.GetComponent<PlayableDirector>();
        return director != null;
    }

    public void EnsureSetup()
    {
        if (prepared) return;
        var target = ResolveSourceObject();
        if (!target)
            throw new InvalidOperationException("flag source renderer missing: " + SourceRendererPath);
        sourceRendererObject = target;
        sourceRenderer = target.GetComponent<MeshRenderer>();
        var filter = target.GetComponent<MeshFilter>();
        if (!sourceRenderer || !filter || !filter.sharedMesh)
            throw new InvalidOperationException("flag source renderer/filter/mesh missing: " +
                                                SourceRendererPath);
        if (!filter.sharedMesh.isReadable)
            throw new InvalidOperationException("source mesh is not readable: " + filter.sharedMesh.name);
        if (filter.sharedMesh.subMeshCount != 1)
            throw new InvalidOperationException("expected one source submesh, found " +
                                                filter.sharedMesh.subMeshCount);

        originalMesh = filter.sharedMesh;
        IdentifyFlags(originalMesh);
        BuildStaticMeshWithoutFlags();
        BuildFlagMeshes();
        filter.sharedMesh = sourceWithoutFlags;
        prepared = true;
        SyncNow();
    }

    GameObject ResolveSourceObject()
    {
        var renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var renderer in renderers)
        {
            if (!renderer || renderer.name != "foreground_doubletower_0") continue;
            if (renderer.gameObject.scene != gameObject.scene) continue;
            if (TransformPath(renderer.transform) == SourceRendererPath) return renderer.gameObject;
        }
        // The authored object may be nested under an additional wrapper. Match the
        // unambiguous renderer name and require the source parent segment.
        foreach (var renderer in renderers)
        {
            if (!renderer || renderer.name != "foreground_doubletower_0") continue;
            if (renderer.gameObject.scene != gameObject.scene) continue;
            if (TransformPath(renderer.transform).EndsWith(SourceRendererPath,
                    StringComparison.Ordinal)) return renderer.gameObject;
        }
        return null;
    }

    static string TransformPath(Transform transform)
    {
        var path = transform.name;
        while (transform.parent)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return path;
    }

    static bool Inside(Vector3 value, Vector3 min, Vector3 max)
    {
        return value.x >= min.x && value.x <= max.x &&
               value.y >= min.y && value.y <= max.y &&
               value.z >= min.z && value.z <= max.z;
    }

    static bool Inside(Vector2 value, Vector2 min, Vector2 max)
    {
        return value.x >= min.x && value.x <= max.x &&
               value.y >= min.y && value.y <= max.y;
    }

    void IdentifyFlags(Mesh mesh)
    {
        var vertices = mesh.vertices;
        var uvs = mesh.uv;
        var sourceTriangles = mesh.triangles;
        if (uvs.Length != vertices.Length)
            throw new InvalidOperationException("live mesh UV/vertex count mismatch");
        if (sourceTriangles.Length % 3 != 0)
            throw new InvalidOperationException("live mesh triangle stream is not divisible by three");

        var candidates = new List<int>[vertices.Length];
        for (int i = 0; i < candidates.Length; i++) candidates[i] = new List<int>();
        for (int i = 0; i < sourceTriangles.Length; i += 3)
        {
            int a = sourceTriangles[i];
            int b = sourceTriangles[i + 1];
            int c = sourceTriangles[i + 2];
            candidates[a].Add(i / 3);
            candidates[b].Add(i / 3);
            candidates[c].Add(i / 3);
        }

        var visited = new bool[vertices.Length];
        var stack = new Stack<int>();
        var queue = new Queue<int>();
        var componentVertices = new List<int>();
        var componentTriangles = new List<int>();
        var componentTriSet = new HashSet<int>();
        var allFlags = new List<FlagState>();
        for (int start = 0; start < vertices.Length; start++)
        {
            if (visited[start]) continue;
            componentVertices.Clear();
            componentTriangles.Clear();
            componentTriSet.Clear();
            stack.Push(start);
            visited[start] = true;
            while (stack.Count != 0)
            {
                int v = stack.Pop();
                componentVertices.Add(v);
                foreach (int triangle in candidates[v])
                {
                    if (!componentTriSet.Add(triangle)) continue;
                    componentTriangles.Add(triangle);
                    int a = sourceTriangles[triangle * 3];
                    int b = sourceTriangles[triangle * 3 + 1];
                    int c = sourceTriangles[triangle * 3 + 2];
                    if (!visited[a]) { visited[a] = true; stack.Push(a); }
                    if (!visited[b]) { visited[b] = true; stack.Push(b); }
                    if (!visited[c]) { visited[c] = true; stack.Push(c); }
                }
            }

            // Flag islands are exactly two triangles/four source vertices. The UV
            // and world-space bounds are checked after source-space conversion.
            if (componentTriangles.Count != 2 || componentVertices.Count != 4) continue;
            Vector2 uvMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 uvMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            Vector3 positionMin = new Vector3(float.PositiveInfinity, float.PositiveInfinity,
                float.PositiveInfinity);
            Vector3 positionMax = new Vector3(float.NegativeInfinity, float.NegativeInfinity,
                float.NegativeInfinity);
            foreach (int v in componentVertices)
            {
                uvMin = Vector2.Min(uvMin, uvs[v]);
                uvMax = Vector2.Max(uvMax, uvs[v]);
                positionMin = Vector3.Min(positionMin, vertices[v]);
                positionMax = Vector3.Max(positionMax, vertices[v]);
            }
            bool isA = Inside(uvMin, FlagAUvMin, FlagAUvMax) &&
                       Inside(uvMax, FlagAUvMin, FlagAUvMax) &&
                       Inside(positionMin, FlagAMin, FlagAMax) &&
                       Inside(positionMax, FlagAMin, FlagAMax);
            bool isB = Inside(uvMin, FlagBUvMin, FlagBUvMax) &&
                       Inside(uvMax, FlagBUvMin, FlagBUvMax) &&
                       Inside(positionMin, FlagBMin, FlagBMax) &&
                       Inside(positionMax, FlagBMin, FlagBMax);
            if (!isA && !isB) continue;
            allFlags.Add(new FlagState
            {
                name = isA ? "FlagA" : "FlagB",
                source = mesh,
                sourceTriangles = componentTriangles.ToArray(),
                sourceVertices = componentVertices.ToArray(),
                sourceUvs = new Vector2[4],
                phase = isA ? 0f : PhaseOffset
            });
            if (isA) allFlags[allFlags.Count - 1].sourceUvs = new[]
            {
                uvs[componentVertices[0]], uvs[componentVertices[1]],
                uvs[componentVertices[2]], uvs[componentVertices[3]]
            };
            else allFlags[allFlags.Count - 1].sourceUvs = new[]
            {
                uvs[componentVertices[0]], uvs[componentVertices[1]],
                uvs[componentVertices[2]], uvs[componentVertices[3]]
            };
        }
        if (allFlags.Count != 2)
            throw new InvalidOperationException("expected exactly two live flag islands, found " +
                                                allFlags.Count);
        flags.Clear();
        flags.AddRange(allFlags);
    }

    void BuildStaticMeshWithoutFlags()
    {
        var sourceTriangles = originalMesh.triangles;
        var excluded = new HashSet<int>();
        foreach (var flag in flags)
            foreach (int triangle in flag.sourceTriangles) excluded.Add(triangle);
        var retained = new List<int>(sourceTriangles.Length - excluded.Count * 3);
        for (int triangle = 0; triangle < sourceTriangles.Length / 3; triangle++)
        {
            if (excluded.Contains(triangle)) continue;
            int i = triangle * 3;
            retained.Add(sourceTriangles[i]);
            retained.Add(sourceTriangles[i + 1]);
            retained.Add(sourceTriangles[i + 2]);
        }
        if (retained.Count != sourceTriangles.Length - 12)
            throw new InvalidOperationException("flag exclusion count mismatch: expected 12 indices");

        sourceWithoutFlags = UnityEngine.Object.Instantiate(originalMesh);
        sourceWithoutFlags.name = originalMesh.name + "_flag_wind_static_DONTSAVE";
        sourceWithoutFlags.hideFlags = HideFlags.DontSave;
        sourceWithoutFlags.SetTriangles(retained.ToArray(), 0, true);
        sourceWithoutFlags.RecalculateBounds();
    }

    void BuildFlagMeshes()
    {
        var sourceVertices = originalMesh.vertices;
        var sourceNormals = originalMesh.normals;
        var sourceUvs = originalMesh.uv;
        var sourceTriangles = originalMesh.triangles;
        generatedRoot = new GameObject("CanterlotCastleFlagWindRuntime");
        generatedRoot.hideFlags = HideFlags.DontSave;
        generatedRoot.transform.SetParent(sourceRendererObject.transform, false);

        foreach (var flag in flags)
        {
            // The source island is a planar rectangle. In live space the pole (root)
            // edge is at xMax and the free edge at xMin, verified against the live
            // mesh bounds and the GLB <-> live axis mapping.
            var islandVertices = new Vector3[flag.sourceVertices.Length];
            var islandUvs = new Vector2[flag.sourceVertices.Length];
            for (int i = 0; i < flag.sourceVertices.Length; i++)
            {
                islandVertices[i] = sourceVertices[flag.sourceVertices[i]];
                islandUvs[i] = sourceUvs[flag.sourceVertices[i]];
            }
            float xMin = float.PositiveInfinity;
            float xMax = float.NegativeInfinity;
            foreach (var vertex in islandVertices)
            {
                xMin = Mathf.Min(xMin, vertex.x);
                xMax = Mathf.Max(xMax, vertex.x);
            }
            // The local mesh axis is X. We convert to renderer-local space using the
            // source transform's lossyScale because all animated vertices are placed
            // in world space through the same matrix.
            // The mesh vertices are in the renderer object's local space. The
            // flag's xMax edge is the pole edge in that same space; xMin is free.
            flag.pinAxis = 0;
            flag.pinCoordinate = xMax;
            flag.freeCoordinate = xMin;

            int width = AcrossSegments + 1;
            int height = DownSegments + 1;
            int count = width * height;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uvs = new Vector2[count];
            var rest = new Vector3[count];
            var restNormals = new Vector3[count];
            for (int y = 0; y <= DownSegments; y++)
            {
                float v = (float)y / DownSegments;
                for (int x = 0; x <= AcrossSegments; x++)
                {
                    float u = (float)x / AcrossSegments;
                    int index = y * width + x;
                    rest[index] = Bilinear(islandVertices, islandUvs, u, v);
                    normals[index] = BilinearNormals(sourceNormals, flag.sourceVertices,
                        islandVertices, islandUvs, u, v);
                    restNormals[index] = normals[index];
                    uvs[index] = Bilinear(islandUvs, islandUvs, u, v);
                    vertices[index] = rest[index];
                }
            }
            var triangles = new int[AcrossSegments * DownSegments * 6];
            int cursor = 0;
            for (int y = 0; y < DownSegments; y++)
            {
                for (int x = 0; x < AcrossSegments; x++)
                {
                    int a = y * width + x;
                    int b = a + 1;
                    int c = a + width;
                    int d = c + 1;
                    triangles[cursor++] = a;
                    triangles[cursor++] = c;
                    triangles[cursor++] = b;
                    triangles[cursor++] = b;
                    triangles[cursor++] = c;
                    triangles[cursor++] = d;
                }
            }
            var mesh = new Mesh();
            mesh.name = "CanterlotCastleFlagWind_" + flag.name + "_DONTSAVE";
            mesh.hideFlags = HideFlags.DontSave;
            mesh.indexFormat = originalMesh.indexFormat;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.subMeshCount = 1;
            mesh.SetTriangles(triangles, 0, true);
            mesh.RecalculateBounds();

            var go = new GameObject("CanterlotCastleFlagWind_" + flag.name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(generatedRoot.transform, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.hideFlags = HideFlags.DontSave;
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.hideFlags = HideFlags.DontSave;
            renderer.sharedMaterials = sourceRenderer.sharedMaterials;
            flag.mesh = mesh;
            flag.gameObject = go;
            flag.renderer = renderer;
            flag.vertices = vertices;
            flag.normals = normals;
            flag.uvs = uvs;
            flag.restVertices = rest;
            flag.restNormals = restNormals;
            flag.triangles = triangles;
            flag.rootEdgeVertexCount = 0;
            foreach (var vertex in rest)
                if (Mathf.Abs(vertex.x - xMax) < 0.0001f) flag.rootEdgeVertexCount++;
            flag.staticOtherVertexCount = sourceVertices.Length - flag.sourceVertices.Length;
        }
    }

    static bool FindCorners(Vector2[] uvs, out int lowerLeft, out int lowerRight,
        out int upperLeft, out int upperRight)
    {
        Vector2 uvMin = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 uvMax = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < uvs.Length; i++)
        {
            uvMin = Vector2.Min(uvMin, uvs[i]);
            uvMax = Vector2.Max(uvMax, uvs[i]);
        }
        lowerLeft = lowerRight = upperLeft = upperRight = -1;
        for (int i = 0; i < uvs.Length; i++)
        {
            if (uvs[i].y <= uvMin.y + 0.0001f && uvs[i].x <= uvMin.x + 0.0001f) lowerLeft = i;
            if (uvs[i].y <= uvMin.y + 0.0001f && uvs[i].x >= uvMax.x - 0.0001f) lowerRight = i;
            if (uvs[i].y >= uvMax.y - 0.0001f && uvs[i].x <= uvMin.x + 0.0001f) upperLeft = i;
            if (uvs[i].y >= uvMax.y - 0.0001f && uvs[i].x >= uvMax.x - 0.0001f) upperRight = i;
        }
        return lowerLeft >= 0 && lowerRight >= 0 && upperLeft >= 0 && upperRight >= 0;
    }

    static Vector3 Bilinear(Vector3[] vertices, Vector2[] uvs, float s, float t)
    {
        int ll, lr, ul, ur;
        if (!FindCorners(uvs, out ll, out lr, out ul, out ur))
            throw new InvalidOperationException("flag UV island does not contain four corners");
        s = Mathf.Clamp01(s);
        t = Mathf.Clamp01(t);
        return Vector3.Lerp(Vector3.Lerp(vertices[ll], vertices[lr], s),
            Vector3.Lerp(vertices[ul], vertices[ur], s), t);
    }

    static Vector2 Bilinear(Vector2[] values, Vector2[] uvs, float s, float t)
    {
        int ll, lr, ul, ur;
        if (!FindCorners(uvs, out ll, out lr, out ul, out ur))
            throw new InvalidOperationException("flag UV island does not contain four corners");
        s = Mathf.Clamp01(s);
        t = Mathf.Clamp01(t);
        return Vector2.Lerp(Vector2.Lerp(values[ll], values[lr], s),
            Vector2.Lerp(values[ul], values[ur], s), t);
    }

    static Vector3 BilinearNormals(Vector3[] normals, int[] sourceIndices,
        Vector3[] vertices, Vector2[] uvs, float s, float t)
    {
        var sourceNormals = new Vector3[vertices.Length];
        for (int i = 0; i < vertices.Length; i++) sourceNormals[i] = normals[sourceIndices[i]];
        return Bilinear(sourceNormals, uvs, s, t).normalized;
    }

    public void SyncNow()
    {
        if (!prepared || !ResolveDirector()) return;
        double time = director ? director.time : 0d;
        foreach (var flag in flags)
        {
            // Absolute time from the director means forward/reverse scrubs and
            // repeated renders at the same time are deterministic.
            double local = time + flag.phase;
            for (int i = 0; i < flag.restVertices.Length; i++)
            {
                Vector3 rest = flag.restVertices[i];
                // Signed span: pin=xMax, free=xMin so the span is negative; keep the
                // sign so (rest.x - pin) / span maps root->0 and free->1.
                float span = flag.freeCoordinate - flag.pinCoordinate;
                if (Mathf.Abs(span) < 0.0001f) span = 0.0001f;
                float normalized = Mathf.Clamp01((rest.x - flag.pinCoordinate) / span);
                float weight = normalized * normalized * (3f - 2f * normalized);
                float ripple = Mathf.Sin((float)local * WaveAngularSpeed +
                                         normalized * 6.1f + flag.phase) *
                               Mathf.Sin((float)local * BaseCycles + normalized * 2.7f);
                float secondary = Mathf.Sin((float)local * 1.13f - normalized * 9.2f +
                                            flag.phase * 1.7f) * 0.35f;
                float displacement = weight * WaveAmplitude * (ripple + secondary);
                Vector3 normal = flag.restNormals[i].sqrMagnitude > 0.0001f
                    ? flag.restNormals[i].normalized
                    : Vector3.up;
                flag.vertices[i] = rest + normal * displacement +
                                   Vector3.forward * (weight * WaveAmplitude * 0.18f * secondary);
                if (normalized <= 0.00001f) flag.vertices[i] = rest;
            }
            // Normals are recalculated only for the temporary flag mesh.
            flag.mesh.vertices = flag.vertices;
            flag.mesh.RecalculateNormals();
            flag.mesh.RecalculateBounds();
            flag.renderer.sharedMaterials = sourceRenderer.sharedMaterials;
        }
    }

    public void RestoreBeforeSave()
    {
        if (restoring) return;
        restoring = true;
        try
        {
            if (sourceRenderer)
            {
                var filter = sourceRenderer.GetComponent<MeshFilter>();
                if (filter && originalMesh) filter.sharedMesh = originalMesh;
            }
            if (generatedRoot) DestroyImmediate(generatedRoot);
            generatedRoot = null;
            foreach (var flag in flags)
            {
                if (flag.gameObject) DestroyImmediate(flag.gameObject);
                if (flag.mesh) DestroyImmediate(flag.mesh);
            }
            if (sourceWithoutFlags) DestroyImmediate(sourceWithoutFlags);
            flags.Clear();
            sourceWithoutFlags = null;
            originalMesh = null;
            prepared = false;
        }
        finally
        {
            restoring = false;
        }
    }
}

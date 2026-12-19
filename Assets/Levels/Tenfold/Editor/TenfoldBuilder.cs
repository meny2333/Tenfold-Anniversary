using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using System.Linq;
using System.Collections.Generic;
using DancingLineFanmade.Level;
using DancingLineFanmade.Trigger;
using static Tenfold.TenfoldStage;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using static UnityEngine.Mathf;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    public const string Root = "Assets/Levels/Tenfold/", Scene = Root + "Tenfold.unity";
    const string Cream = "FFF1CE", Ink = "273053", Coral = "FC504A", Gold = "FFC451", Jade = "198887", Snow = "FFFCF0";
    static readonly V X = V.right, Y = V.up, Z = V.forward;
    static readonly Q Facing = Q.Euler(0, 45, 0);
    readonly List<Mesh> meshes = new();
    Material paper;
    TenfoldStage stage;
    Transform art;
    readonly System.Random seed = new(20161212);
    float R(float a, float b) => Lerp(a, b, (float)seed.NextDouble());
    static Color C(string s)
    {
        if (!ColorUtility.TryParseHtmlString("#" + s, out var color))
            throw new System.Exception(s);
        return color;
    }
    static Transform Node(string name, Transform parent, V pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }
    static T Save<T>(T item, string file)
        where T : UnityEngine.Object
    {
        item.name = System.IO.Path.GetFileNameWithoutExtension(file);
        var old = AssetDatabase.LoadAssetAtPath<T>(Root + file);
        if (!old)
        {
            AssetDatabase.CreateAsset(item, Root + file);
            return item;
        }
        if (old is Material mat && item is Material srcMat)
        {
            mat.shader = srcMat.shader;
            mat.CopyPropertiesFromMaterial(srcMat);
            mat.name = item.name;
        }
        else
        {
            EditorUtility.CopySerialized(item, old);
            old.name = item.name;
        }
        Object.DestroyImmediate(item);
        EditorUtility.SetDirty(old);
        return old;
    }
    static void SyncMesh(Mesh src, Mesh dst)
    {
        dst.Clear();
        dst.indexFormat = src.indexFormat;
        dst.SetVertices(src.vertices);
        if (src.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))
            dst.SetNormals(src.normals);
        if (src.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
            dst.SetColors(src.colors);
        if (src.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
        {
            var uv0 = new List<Vector2>();
            src.GetUVs(0, uv0);
            dst.SetUVs(0, uv0);
        }
        if (src.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1))
        {
            var uv1 = new List<Vector4>();
            src.GetUVs(1, uv1);
            dst.SetUVs(1, uv1);
        }
        dst.SetTriangles(src.triangles, 0, false);
        dst.bounds = src.bounds;
        dst.UploadMeshData(false);
        EditorUtility.SetDirty(dst);
    }
    // The mesh bank keeps authoring and collision separate. Each moving prop has a local pivot.
    sealed class Cut
    {
        readonly List<V> v = new();
        readonly List<Color> c = new();
        readonly List<int> ix = new();
        public void Face(string s, V a, V b, V d, float light = 1, float finish = 0)
        {
            Color color = C(s).linear * light;
            color.a = finish;
            foreach (var p in new[] { a, b, d })
            {
                ix.Add(v.Count);
                v.Add(p);
                c.Add(color);
            }
        }
        public void Quad(string s, V a, V b, V d, V e, float l = 1)
        {
            Face(s, a, b, d, l);
            Face(s, a, d, e, l);
        }
        public void Box(V p, V size, string s, float yaw = 0, float roll = 0)
        {
            var rot = Q.Euler(0, yaw, roll);
            var x = rot * X * size.x * .5f;
            var y = rot * Y * size.y * .5f;
            var z = rot * Z * size.z * .5f;
            Quad(s, p + y - x - z, p + y + x - z, p + y + x + z, p + y - x + z);
            Quad(s, p - y - x - z, p - y + x - z, p - y + x + z, p - y - x + z, .31f);
            foreach (int sign in new[] { -1, 1 })
            {
                V a = p + x * sign, b = p + z * sign;
                Quad(s, a - y - z, a + y - z, a + y + z, a - y + z, sign == 1 ? .47f : .69f);
                Quad(s, b - y - x, b + y - x, b + y + x, b - y + x, .77f);
            }
        }
        public void Taper(V p, float low, float high, float height, string s, int n = 8)
        {
            for (int i = 0; i < n; i++)
            {
                V a = Q.Euler(0, i * 360f / n, 0) * Z, b = Q.Euler(0, (i + 1) * 360f / n, 0) * Z, h = p + Y * height;
                Quad(s, p + a * low, h + high * a, h + high * b, p + b * low, .72f + .25f * a.x);
                if (high > 0)
                    Face(s, h, h + a * high, h + b * high);
            }
        }
        public void Ring(V center, float radius, float width, string s, int n = 48)
        {
            for (int i = 0; i < n; i++)
            {
                V a = Q.Euler(0, 0, i * 360f / n) * Y, b = Q.Euler(0, 0, (i + 1) * 360f / n) * Y;
                Quad(s, center + a * radius, center + b * radius, center + b * (radius - width),
                     center + a * (radius - width));
            }
        }
        public void Digits(V p, string text, float size, string s)
        {
            string[] segments = { "012345", "12",     "01643", "01623",   "5612",
                                  "05623",  "056423", "012",   "0123456", "012356" };
            var offsets =
                new[] { Y,     X * .56f + Y * .5f, X * .56f - Y * .5f, -Y, -X * .56f - Y * .5f, -X * .56f + Y * .5f,
                        V.zero };
            for (int i = 0; i < text.Length; i++)
                foreach (char ch in segments[text[i] - '0'])
                {
                    int k = ch - '0';
                    Box(p + size * (offsets[k] + X * 1.65f * (i - (text.Length - 1) * .5f)),
                        size * ((k == 0 || k == 3 || k == 6) ? new V(1.25f, .24f, .17f) : new V(.24f, 1, .17f)), s);
                }
        }
        public Mesh Finish(string name)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetColors(c);
            m.SetTriangles(ix, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
    Transform Mount(Cut g, string name, Transform parent, V pos)
    {
        var t = Node(name, parent, pos);
        var mesh = g.Finish(name);
        meshes.Add(mesh);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paper;
        return t;
    }
    static void Property(Component c, string key, float val)
    {
        var so = new SerializedObject(c);
        so.FindProperty(key).floatValue = val;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static BoxCollider ColliderAt(string name, Transform parent, V pos, V size, bool sensor = false)
    {
        var box = Node(name, parent, pos).gameObject.AddComponent<BoxCollider>();
        box.size = size;
        box.isTrigger = sensor;
        return box;
    }
    readonly List<Transform> shelves = new();
    readonly List<V> cues = new();
    readonly List<Transform> keys = new();
    readonly List<V> strokes = new();
    static float Number(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static V Point(string s)
    {
        var pair = s.Split(',');
        return new V(Number(pair[0]) * 3, 0, Number(pair[1]) * 3);
    }
    // Read complete polygon faces from the landscape drawing. The rehearsal chart never enters the mesh.
    void Decks()
    {
        stage.path = System.IO.File.ReadAllText(Root + "Pearls.txt")
                        .Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries)
                        .Select(Point)
                        .ToArray();
        foreach (var row in System.IO.File.ReadLines(Root + "Landscape.txt"))
        {
            if (row.StartsWith("#"))
                continue;
            var f = row.Split('|').Select(v => v.Trim()).ToArray();
            var g = new Cut();
            var v = f[3].Split(' ').Select(s => Point(s) - new V(1.5f, .5f, 1.5f)).ToArray();
            var tris = f[4].Split(' ').Select(int.Parse).ToArray();
            var paint = f[1].Split(',');
            float depth = Number(paint[2]);
            bool key = f[0].Length == 3 && (f[0][0] == 'R' || f[0][0] == 'L') && char.IsDigit(f[0][1]);
            // Vertex alpha selects a surface treatment in Paper. Only the upper faces are painted.
            int surface = Enamel(f[0]);
            float finish = surface/20f;
            for (int i = 0; i < tris.Length; i += 3)
            {
                V a = v[tris[i]], b = v[tris[i + 2]], c = v[tris[i + 1]];
                g.Face(paint[0], a, b, c, 1, finish);
            }
            for (int i = 0; i < v.Length; i++)
            {
                V a = v[i], b = v[(i + 1) % v.Length];
                float light = .53f + .21f * (b - a).normalized.z;
                g.Quad(paint[1], a, b, b - Y * depth, a - Y * depth, light);
            }
            var panel = Mount(g, f[0], art, V.zero);
            panel.gameObject.AddComponent<MeshCollider>().sharedMesh = panel.GetComponent<MeshFilter>().sharedMesh;
            if (key)
                KeyBody(panel, v, f[0]);
            else
            {
                DressContour(panel, f[0], v);
                HaruRoad(panel, f[0], v);
                if (surface is 3 or 7 or 8 or 9 or 10 or 13 or 16 or 17 or 18)
                    inlays.Add(panel.GetComponent<MeshRenderer>());
                if (surface == 7) Silicon(panel, f[0], v);
                else if (surface == 18) AlleyFinale(panel, f[0], v);
                else Relief(panel, f[0], v);
            }
            Pocket(panel, f[0]);
            if (f[2] != "-")
            {
                var beats = f[2].Split(',').Select(Number).ToArray();
                (key ? keys : shelves).Add(panel);
                (key ? strokes : cues).Add(new V(beats[0], beats[1], beats[2]));
            }
        }
        stage.shelves = shelves.ToArray();
        stage.cues = cues.ToArray();
        stage.keys = keys.ToArray();
        stage.strokes = strokes.ToArray();
    }
    void Collectibles()
    {
        ColliderAt("Below stage", art, new V(430, -4, 430), new V(990, 2, 990), true)
            .gameObject.AddComponent<KillPlayer>();
        int i = 0;
        V[] gems = { new(10, 0, 7),     new(26, 0, 24),      new(53, 0, 50),      new(87, 0, 85),
                     new(100, 0, 98),   new(156, 0, 152),    new(168, 0, 165),    new(202, 0, 200),
                     new(243, 0, 241.5f), new(281, 0, 278) };
        foreach (var gem in Object.FindObjectsByType<Gem>(FindObjectsSortMode.None).OrderBy(g => g.name))
        {
            gem.transform.position = gems[i] * 3 + Y * .34f;
            stage.gems[i] = gem.GetComponent<MeshRenderer>();
            gem.name = "Memory " + (2017 + i++);
        }
        i = 0;
        foreach (var crown in Object.FindObjectsByType<Crown>(FindObjectsSortMode.None)
                     .OrderBy(g => g.transform.parent.name))
        {
            stage.crowns[i] = crown.crownObject.GetComponent<MeshRenderer>();
            var pos = new V[] { new(34, 0, 32), new(113.5f, 0, 112), new(225, 0, 224) }[i++] * 3;
            crown.transform.parent.position = pos;
            crown.revivePosition.position = pos;
            // The aura crosses the line just before the next bend in all three passages.
            crown.auraColor.a = .095f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(crown);
            Property(crown, "GameTime", (pos.x + pos.z) / TenfoldStage.Speed);
        }
        var door = Object.FindFirstObjectByType<Pyramid>();
        door.transform.position = new V(870, -.5f, 858);
        foreach (Transform part in door.transform)
        {
            if (part.GetComponent<PyramidTrigger>())
            {
                float offset = part.name switch { "OpenPyramid" => -21, "FinalTurn" => -8, "WaitingForWin" => -5,
                                                  "StopPlayer" => 1,
                                                  _ => throw new System.Exception(part.name) };
                part.localPosition = X * offset;
                part.localScale = new V(1.6f, 4, 5);
            }
            else
                foreach (var r in part.GetComponentsInChildren<Renderer>())
                    r.enabled = false;
        }
        Property(door, "waitingTime", 2.6f);
    }
    public static void Build()
    {
        new TenfoldBuilder().Generate();
    }
    static PostProcessProfile BuildPostProfile()
    {
        string path = Root + "TenfoldPost.asset";
        var profile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(path);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<PostProcessProfile>();
            profile.name = "TenfoldPost";
            AssetDatabase.CreateAsset(profile, path);
        }
        void Effect<T>(System.Action<T> setup)
            where T : PostProcessEffectSettings
        {
            if (!profile.TryGetSettings<T>(out var s))
            {
                s = profile.AddSettings<T>();
                s.name = typeof(T).Name;
                s.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(s, profile);
            }
            s.active = true;
            s.enabled.Override(true);
            setup(s);
            EditorUtility.SetDirty(s);
        }
        Effect<AmbientOcclusion>(ao =>
        {
            ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
            ao.intensity.Override(1.05f);
            ao.thicknessModifier.Override(1.18f);
            ao.color.Override(new Color(.08f, .07f, .16f, 1f));
            ao.ambientOnly.Override(false);
        });
        Effect<Bloom>(b =>
        {
            b.intensity.Override(2.15f);
            b.threshold.Override(1.02f);
            b.softKnee.Override(.28f);
            b.diffusion.Override(6.6f);
            b.color.Override(new Color(1f, .97f, .92f, 1f));
            b.fastMode.Override(false);
        });
        Effect<ColorGrading>(cg =>
        {
            cg.gradingMode.Override(GradingMode.HighDefinitionRange);
            cg.tonemapper.Override(Tonemapper.ACES);
            cg.postExposure.Override(.03f);
            cg.colorFilter.Override(new Color(1.02f, .99f, .96f, 1f));
            cg.temperature.Override(4.5f);
            cg.tint.Override(2.0f);
            cg.contrast.Override(15f);
            cg.saturation.Override(14f);
            cg.lift.Override(new Vector4(.99f, .99f, 1.02f, -.01f));
            cg.gamma.Override(new Vector4(1.00f, 1.00f, 1.00f, .00f));
            cg.gain.Override(new Vector4(1.02f, 1.00f, .97f, .02f));
        });
        Effect<Vignette>(v =>
        {
            v.mode.Override(VignetteMode.Classic);
            v.color.Override(new Color(.04f, .04f, .10f, 1f));
            v.intensity.Override(.24f);
            v.smoothness.Override(.44f);
            v.roundness.Override(.90f);
        });
        Effect<ChromaticAberration>(ca =>
        {
            ca.intensity.Override(.035f);
            ca.fastMode.Override(true);
        });
        EditorUtility.SetDirty(profile);
        return profile;
    }
    void Generate()
    {
        ShaderUtil.allowAsyncCompilation = false;
        var scene = EditorSceneManager.OpenScene("Assets/#Template/[Scenes]/DefaultScene/Testing.unity");
        var p = Object.FindFirstObjectByType<Player>();
        var data = ScriptableObject.CreateInstance<LevelData>();
        data.name = "Tenfold";
        data.levelTitleKey = "Tenfold";
        data.levelTitle = "十年一线 · Decade";
        data.authors.Add(new LevelData.AuthorInfo { name = "Tenfold • 2016–2026" });
        data.speed = TenfoldStage.Speed;
        data.levelAudioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Decade.ogg");
        data.useCustomLevelTime = true;
        data.levelTotalTime = 180;
        data = Save(data, "Tenfold.asset");
        p.levelData = data;
        p.poolSize = 320;
        paper = Save(new Material(Shader.Find("Tenfold/Paper")) { name = "Paper" }, "Paper.mat");
        p.characterMaterial =
            Save(new Material(Shader.Find("Tenfold/Vermilion")) { name = "Vermilion", color = C("EA2742") },
                 "Vermilion.mat");
        var playerMr = p.GetComponent<MeshRenderer>();
        playerMr.sharedMaterial = p.characterMaterial;
        playerMr.shadowCastingMode = ShadowCastingMode.On;
        playerMr.receiveShadows = true;
        foreach (string name in new[] { "Ground", "KillPlayer_Group", "PostHolder_Group" })
            Object.DestroyImmediate(GameObject.Find(name));
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
        QualitySettings.shadowProjection = ShadowProjection.StableFit;
        QualitySettings.shadowDistance = 78f;
        QualitySettings.shadowCascades = 2;
        if (p.sceneLight)
        {
            p.sceneLight.transform.rotation = Q.Euler(46, -28, 0);
            p.sceneLight.color = C("FFFBF2");
            p.sceneLight.intensity = 1f;
            p.sceneLight.shadows = LightShadows.Soft;
            p.sceneLight.shadowStrength = .75f;
            p.sceneLight.shadowResolution = LightShadowResolution.VeryHigh;
            p.sceneLight.shadowBias = .032f;
            p.sceneLight.shadowNormalBias = .30f;
            p.sceneLight.shadowNearPlane = .15f;
        }
        var camera = p.sceneCamera;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.fieldOfView = 39;
        camera.farClipPlane = 118;
        camera.allowMSAA = true;
        camera.allowHDR = true;
        camera.depthTextureMode |= DepthTextureMode.Depth;
        camera.orthographic = false;
        var ppLayer = camera.GetComponent<PostProcessLayer>() ?? camera.gameObject.AddComponent<PostProcessLayer>();
        ppLayer.volumeTrigger = camera.transform;
        ppLayer.volumeLayer = 1 << 7;
        ppLayer.antialiasingMode = PostProcessLayer.Antialiasing.FastApproximateAntialiasing;
        ppLayer.fastApproximateAntialiasing ??= new FastApproximateAntialiasing();
        ppLayer.fastApproximateAntialiasing.keepAlpha = true;
        ppLayer.fog ??= new Fog();
        ppLayer.fog.enabled = false;
        ppLayer.stopNaNPropagation = true;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 28;
        RenderSettings.fogEndDistance = 74;
        art = Node("Tenfold • 十年一线", null, V.zero);
        var postNode = Node("PostVolume", art, V.zero);
        postNode.gameObject.layer = 7;
        var postVol = postNode.gameObject.AddComponent<PostProcessVolume>();
        postVol.isGlobal = true;
        postVol.weight = 1f;
        postVol.priority = 1f;
        postVol.sharedProfile = BuildPostProfile();
        stage = art.gameObject.AddComponent<TenfoldStage>();
        stage.lens = camera;
        stage.subject = p.transform;
        stage.pivot = camera.transform.parent.parent;
        stage.skies =
            "CBE6F6 FFD984 2A4A78 B8E8DF 98CAFA FFF3D6 070E22 4B244B 183059 9EE8FC B6EBFA FFB66E 4E2252 D8F4FF FFEBB8 F4F1E8 281E4F 84B6FA".Split(' ').Select(C).ToArray();
        Decks();
        Collectibles();
        Scenery();
        // Keep airborne weather/particle/UI-veil layers from dropping speck shadows onto the road.
        foreach (var t in new[] { stage.snow, stage.leaves, stage.rain, stage.bolt, stage.embers, stage.petals,
                                  stage.ribbons }
                              .Concat(stage.bursts)
                              .Concat(stage.mistLeft)
                              .Concat(stage.mistRight)
                              .Concat(stage.ripples))
            if (t && t.TryGetComponent<MeshRenderer>(out var r))
                r.shadowCastingMode = ShadowCastingMode.Off;
        stage.veil.shadowCastingMode = ShadowCastingMode.Off;
        stage.caption.shadowCastingMode = ShadowCastingMode.Off;
        stage.Stage(0);
        string bank = Root + "Decade.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(bank))
        {
            var old = AssetDatabase.LoadAllAssetsAtPath(bank).OfType<Mesh>().ToDictionary(m => m.name);
            foreach (var f in art.GetComponentsInChildren<MeshFilter>()
                         .Append(stage.caption.GetComponent<MeshFilter>())
                         .Append(stage.veil.GetComponent<MeshFilter>()))
            {
                var mesh = f.sharedMesh;
                if (AssetDatabase.Contains(mesh)) continue; // Haru meshes are separate shared assets.
                if (old.Remove(mesh.name, out var prior))
                {
                    SyncMesh(mesh, prior);
                    Object.DestroyImmediate(mesh);
                    f.sharedMesh = prior;
                    if (f.TryGetComponent<MeshCollider>(out var ground))
                    {
                        ground.sharedMesh = null;
                        ground.sharedMesh = prior;
                    }
                }
                else
                    AssetDatabase.AddObjectToAsset(mesh, bank);
            }
            // This bank contains only the meshes baked by this builder. Retire removed scene parts.
            foreach (var prior in old.Values)
                if (AssetDatabase.IsSubAsset(prior))
                    Object.DestroyImmediate(prior, true);
        }
        else
        {
            AssetDatabase.CreateAsset(meshes[0], bank);
            foreach (var mesh in meshes.Skip(1))
                AssetDatabase.AddObjectToAsset(mesh, bank);
        }
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, Scene, true))
            throw new System.Exception("save failed");
        if (!EditorBuildSettings.scenes.Any(s => s.path == Scene))
            EditorBuildSettings.scenes =
                EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Scene, true)).ToArray();
        Debug.Log("Tenfold saved " + Scene + " score=" + data.levelAudioClip.length);
    }
}
}

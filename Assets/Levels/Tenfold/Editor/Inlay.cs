using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    static Mesh HaruMesh(string asset)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru" + asset + ".asset");
        if (!mesh)
            throw new System.IO.FileNotFoundException(asset);
        return mesh;
    }
    // Each reference mesh stays a shared asset. All mounts here are decorative children of the
    // drawn landscape. The parent drawing is the only ground and supplies its animation pivot.
    static Transform HaruPart(Transform parent, string asset, V at, V scale, Q rotation, params Material[] mats)
    {
        var mesh = HaruMesh(asset);
        var model = Node(mesh.name, parent, at);
        model.localScale = scale;
        model.localRotation = rotation;
        model.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = model.gameObject.AddComponent<MeshRenderer>();
        if (mats.Length == 1)
            mr.sharedMaterial = mats[0];
        else
            mr.sharedMaterials = mats;
        return model;
    }
    // Centers Haru meshes that were exported in Haru scene world coordinates.
    static Transform HaruCentered(Transform parent, string asset, V at, V scale, Q rotation, params Material[] mats)
    {
        var mesh = HaruMesh(asset);
        var pivot = Node(mesh.name + "_Pivot", parent, at);
        pivot.localRotation = rotation;
        pivot.localScale = scale;
        var model = Node(mesh.name, pivot, -mesh.bounds.center);
        model.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = model.gameObject.AddComponent<MeshRenderer>();
        if (mats.Length == 1)
            mr.sharedMaterial = mats[0];
        else
            mr.sharedMaterials = mats;
        return pivot;
    }
    Material Palette(string matName, string texAsset, string tint = "FFFFFF", float glow = 0)
    {
        var texPath = Root + "Haru" + texAsset + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        if (imp && imp.textureCompression != TextureImporterCompression.Uncompressed)
        {
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        var mat = new Material(Shader.Find("Tenfold/Lacquer"))
        {
            color = C(tint),
            mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath)
        };
        mat.SetFloat("_Glow", glow);
        return Save(mat, matName + ".mat");
    }
    Material GlowLacquer(string matName, string tint, float glow = 0)
    {
        var mat = new Material(Shader.Find("Tenfold/Lacquer")) { color = C(tint) };
        mat.SetFloat("_Glow", glow);
        return Save(mat, matName + ".mat");
    }
    readonly List<MeshRenderer> inlays = new();
    Material amberWire, coldWire, pureWireGold, pureWireCyan, endAtlas, clockAtlas, boatAtlas, slavicAtlas,
        chinaBridgeMat, chinaFenceMat, snowSideMat, autumnRockMat;
    // Numbers are the folio indices plus one. Zero leaves the illustration unpainted.
    static int Enamel(string name) => name switch
    {
        "Frost" or "Snowfield" => 1,
        "Thaw" or "Ochre" => 2,
        "Fault" or "Rain" or "Gloaming" => 3,
        "Moon bridge" or "Tea house" => 4,
        "Cloud stair" or "Jetstream" or "Cloud landing" => 5,
        "Circuit" or "Relay" or "Skywire" => 7,
        "Pendulum" or "Escapement" => 8,
        "Rime" or "Halcyon" => 9,
        "Floe" or "Breakwater" or "Shelf" => 10,
        "Keel" or "Pier" => 11,
        "Sandbar" or "Arch" => 12,
        "Pumice" or "Caldera" => 13,
        "Daisy" or "Trestle" => 14,
        "Poppy square" or "Windmill" => 15,
        "Ridge" or "Scroll" => 16,
        "Root" or "Bloom" => 17,
        "Wharf" or "Home" => 18,
        _ => 0
    };
    static void Rim(Cut g, V[] v, float top, float bottom, string color, float lip)
    {
        for (int j = 0; j < v.Length; j++)
        {
            V a = v[j], b = v[(j + 1) % v.Length];
            V extrude = V.Cross(Y, (b - a).normalized) * lip;
            g.Quad(color, a + top * Y + extrude, b + top * Y + extrude, b + bottom * Y + extrude,
                   a + bottom * Y + extrude, .79f + .21f * (b - a).normalized.z);
        }
    }
    // 100% Pure Metal Wire Roads across ALL THREE plates of Faded 8Bit (Circuit, Relay, AND Skywire, 60–70s)!
    // Solid slab MeshRenderers are completely disabled (MeshColliders retained) so ONLY pure glowing metal wires & Torus_1 solder rings render!
    void Silicon(Transform panel, string name, V[] v)
    {
        panel.GetComponent<MeshRenderer>().enabled = false;
        pureWireGold ??= GlowLacquer("FadedPureWire", "FFFA00", .95f);
        pureWireCyan ??= GlowLacquer("FadedPureWireCyan", "4EFAFF", .90f);

        bool hot = name == "Circuit";
        var wireMat = hot ? pureWireGold : pureWireCyan;
        string topCol = hot ? "FFFA00" : "66FCFF";
        string sideCol = hot ? "D9B200" : "1B9ECC";

        V[] spine = name switch
        {
            "Circuit" => new V[] {
                new(288f, -.485f, 288f),
                new(294f, -.485f, 288f),
                new(294f, -.485f, 294f),
                new(300f, -.485f, 294f),
                new(300f, -.485f, 297f),
                new(312f, -.485f, 297f),
                new(312f, -.485f, 301.5f)
            },
            "Relay" => new V[] {
                new(312f, -.485f, 306.0f),
                new(312f, -.485f, 310.5f)
            },
            "Skywire" => new V[] {
                new(312f, -.485f, 310.5f),
                new(312f, -.485f, 312f),
                new(318f, -.485f, 312f),
                new(318f, -.485f, 318f),
                new(324f, -.485f, 318f),
                new(324f, -.485f, 324f),
                new(330f, -.485f, 324f),
                new(330f, -.485f, 330f),
                new(336f, -.485f, 330f),
                new(336f, -.485f, 336f)
            },
            _ => System.Array.Empty<V>()
        };
        if (spine.Length < 2)
            return;

        var w = new Cut();
        float[] lanes = { -1.08f, -.72f, -.36f, .00f, .36f, .72f, 1.08f };
        int n = spine.Length;
        var normals = new V[n];
        for (int i = 0; i < n; i++)
        {
            if (i == 0)
                normals[i] = V.Cross((spine[1] - spine[0]).normalized, Y);
            else if (i == n - 1)
                normals[i] = V.Cross((spine[n - 1] - spine[n - 2]).normalized, Y);
            else
            {
                V n0 = V.Cross((spine[i] - spine[i - 1]).normalized, Y);
                V n1 = V.Cross((spine[i + 1] - spine[i]).normalized, Y);
                normals[i] = (n0 + n1) / Max(.35f, 1f + V.Dot(n0, n1));
            }
        }
        for (int k = 0; k < lanes.Length; k++)
        {
            float off = lanes[k];
            float thick = (k == 3 ? .086f : .068f) * .5f;
            for (int i = 0; i < n - 1; i++)
            {
                V a0 = spine[i] + normals[i] * (off - thick), a1 = spine[i] + normals[i] * (off + thick);
                V b0 = spine[i + 1] + normals[i + 1] * (off - thick), b1 = spine[i + 1] + normals[i + 1] * (off + thick);
                w.Quad(topCol, a0, a1, b1, b0);
                w.Quad(sideCol, a0, b0, b0 - Y * .055f, a0 - Y * .055f);
                w.Quad(sideCol, b1, a1, a1 - Y * .055f, b1 - Y * .055f);
            }
            for (int idx = 0; idx < n; idx++)
            {
                bool terminal = idx == 0 || idx == n - 1;
                if (!terminal && (idx % 2 != 0 || k % 2 != 0))
                    continue;
                V padPos = spine[idx] + normals[idx] * off + Y * .018f;
                HaruPart(panel, "16/Torus_1", padPos, V.one * .095f, Q.Euler(-90, 0, 0), wireMat);
            }
        }

        // Authentic Haru16 sub-road metal wire-bundle meshes suspended in the dark cyber void underneath
        if (name == "Circuit")
        {
            HaruCentered(panel, "16/default_26_4", new(296, -2.1f, 290), new(.52f, .55f, .52f), Q.Euler(0, 45, 0),
                         pureWireGold);
            HaruCentered(panel, "16/default_33_1", new(308, -2.2f, 297), new(.50f, .55f, .50f), Q.Euler(0, 45, 0),
                         pureWireGold);
            HaruCentered(panel, "16/default_14_2", new(303, -2.5f, 303), new(.50f, .55f, .50f), Q.Euler(0, 45, 0),
                         pureWireGold);
        }
        else if (name == "Skywire")
        {
            HaruCentered(panel, "16/default_26_4", new(320, -2.1f, 316), new(.48f, .52f, .48f), Q.Euler(0, 45, 0),
                         pureWireCyan);
            HaruCentered(panel, "16/default_33_1", new(330, -2.2f, 326), new(.48f, .52f, .48f), Q.Euler(0, 45, 0),
                         pureWireCyan);
        }

        var wireMesh = Mount(w, "Haru16 • Pure metal wires • " + name, panel, V.zero).GetComponent<MeshRenderer>();
        wireMesh.sharedMaterial = wireMat;
        wireMesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void AlleyFinale(Transform panel, string name, V[] v)
    {
        if (name == "Wharf")
        {
            // Pure Haru Part6FairyForest growing tree-branch path: hide the rectangular road slab completely
            // (MeshCollider remains active for 100% grounded player physics) so ONLY the living 3D tree branches render!
            panel.GetComponent<MeshRenderer>().enabled = false;
            return;
        }
        var g = new Cut();
        // LevelAlley Part1/2/7 bluestone curb & grassland turf shoulder
        Rim(g, v, .035f, -.15f, "7A7A7A", .028f);
        Rim(g, v, -.15f, -.48f, "567A44", .034f);
        Mount(g, "Alley curb • " + name, panel, V.zero);
    }
    // Mounts real Haru road/bridge/support meshes tucked naturally beneath the road contours (zero road-blocking clutter!).
    void HaruRoad(Transform panel, string name, V[] v)
    {
        switch (name)
        {
        case "Frost":
        case "Snowfield":
            snowSideMat ??= GlowLacquer("SnowSide", "DCEFFA", .04f);
            if (name == "Frost")
            {
                HaruCentered(panel, "45/default_17_4", new(6, -1.65f, 16), new(.42f, .45f, .42f), Q.Euler(0, 45, 0),
                             snowSideMat);
                HaruCentered(panel, "45/default_17_4", new(23, -1.65f, 4), new(.42f, .45f, .42f), Q.Euler(0, 45, 0),
                             snowSideMat);
            }
            else
            {
                HaruCentered(panel, "45/default_17_4", new(29, -1.65f, 36), new(.42f, .45f, .42f), Q.Euler(0, 45, 0),
                             snowSideMat);
                HaruCentered(panel, "45/default_17_4", new(44, -1.65f, 26), new(.42f, .45f, .42f), Q.Euler(0, 45, 0),
                             snowSideMat);
            }
            break;
        case "Thaw":
        case "Ochre":
            autumnRockMat ??= GlowLacquer("AutumnRock", "9E6846");
            if (name == "Thaw")
                HaruCentered(panel, "07/default_56_0", new(55.5f, -.62f, 62.5f), V.one * .48f, Q.Euler(0, 35, 0),
                             autumnRockMat);
            else
                HaruCentered(panel, "07/default_56_0", new(82.5f, -.62f, 71.5f), V.one * .52f, Q.Euler(0, 125, 0),
                             autumnRockMat);
            break;
        case "Moon bridge":
        case "Tea house":
            chinaBridgeMat ??= GlowLacquer("ChinaBridge", "C42B2B", .05f);
            chinaFenceMat ??= GlowLacquer("ChinaFence", "CF2E2E", .06f);
            int[] spans = name == "Moon bridge" ? new[] { 1, 3, 9, 11 } : new[] { 2, 4, 6, 8, 13, 15, 17 };
            foreach (int e in spans)
            {
                V a = v[e], b = v[(e + 1) % v.Length], d = b - a;
                float len = d.magnitude;
                if (len < 2.8f)
                    continue;
                float yaw = Atan2(d.x, d.z) * Rad2Deg;
                int count = Max(1, RoundToInt(len / 5.5f));
                for (int k = 0; k < count; k++)
                {
                    V mid = V.Lerp(a, b, (k + .5f) / count);
                    HaruCentered(panel, "58/Brighe_span_2", mid - Y * .78f, new(1.02f, 1.15f, len / (3f * count)),
                                 Q.Euler(0, yaw, 0), chinaBridgeMat);
                }
            }
            break;
        case "Cloud stair":
        case "Jetstream":
        case "Cloud landing":
            // Dream of Sky (天空之梦): clean, minimalist floating sky road — zero clutter!
            break;
        case "Pendulum":
        case "Escapement":
            endAtlas ??= Palette("TheEndAtlas", "39/TheEnd_color_0", "FFFFFF", .06f);
            V[] hubs = name == "Pendulum"
                           ? new V[] { new(343, -1.35f, 337.5f), new(355, -1.35f, 343.5f), new(360, -1.35f, 349.5f) }
                           : new V[] { new(366, -1.35f, 360), new(374, -1.35f, 369), new(382, -1.35f, 376.5f) };
            foreach (var h in hubs)
            {
                HaruCentered(panel, "39/body01_0", h, new(1.05f, .92f, 1.12f), Q.Euler(0, 45, 0), endAtlas);
                HaruCentered(panel, "39/wood02_0", h + Y * .68f, new(1.02f, .95f, 2.1f), Q.Euler(0, 45, 0), endAtlas);
            }
            if (name == "Pendulum")
                HaruCentered(panel, "39/Gear01", new(349, -1.75f, 337), new(.72f, .5f, .72f), Q.identity, endAtlas);
            else
                HaruCentered(panel, "39/Gear02", new(377, -5.2f, 362), V.one * .62f, Q.Euler(0, 25, 0), endAtlas);
            break;
        case "Rime":
        case "Halcyon":
            clockAtlas ??= Palette("ClockAtlas", "12/Clock_D_0", "DDF6FF", .12f);
            if (name == "Rime")
            {
                HaruCentered(panel, "12/Clock_0", new(398, -1.05f, 389), V.one * .52f, Q.Euler(0, 30, 0), clockAtlas);
                HaruCentered(panel, "12/pGear2", new(406, -1.45f, 404), V.one * .46f, Q.identity, clockAtlas);
            }
            else
            {
                HaruCentered(panel, "12/Clock_0", new(425, -1.05f, 412), V.one * .58f, Q.Euler(0, -25, 0), clockAtlas);
                HaruCentered(panel, "12/pGear2", new(431, -1.55f, 427), V.one * .52f, Q.identity, clockAtlas);
            }
            break;
        case "Floe":
        case "Breakwater":
        case "Shelf":
            var glacierMat = GlowLacquer("JourneyIce", "DFF5FC", .06f);
            if (name == "Breakwater")
                HaruCentered(panel, "33/floor_2", new(459, -1.6f, 439), V.one * .78f, Q.Euler(0, 35, 0), glacierMat);
            else if (name == "Shelf")
                HaruCentered(panel, "33/floor_2", new(474, -1.6f, 466), V.one * .82f, Q.Euler(0, -40, 0), glacierMat);
            break;
        case "Trestle":
        case "Daisy":
            boatAtlas ??= Palette("JourneyViaduct", "33/boat", "FFFFFF", .06f);
            if (name == "Trestle")
                HaruCentered(panel, "33/3", new(633, -1.55f, 631.5f), new(.65f, .9f, .65f), Q.Euler(0, 45, 0),
                             boatAtlas);
            else
            {
                HaruCentered(panel, "33/4", new(651, -1.6f, 648), new(.68f, .95f, .68f), Q.Euler(0, 45, 0), boatAtlas);
                HaruCentered(panel, "33/3", new(666, -1.6f, 663), new(.68f, .95f, .68f), Q.Euler(0, 45, 0), boatAtlas);
            }
            break;
        case "Poppy square":
        case "Windmill":
            // Wildflowers tucked softly alongside the yellow-brick lawn (no road-blocking fences!)
            slavicAtlas ??= Palette("AlleyAtlas", "24/Slavic_D_15", "FFFFFF", .05f);
            int[] flowerEdges = name == "Poppy square" ? new[] { 3, 10 } : new[] { 2, 6, 15 };
            foreach (int e in flowerEdges)
            {
                V a = v[e], b = v[(e + 1) % v.Length], d = b - a;
                if (d.magnitude < 3.5f)
                    continue;
                float yaw = Atan2(d.x, d.z) * Rad2Deg;
                V outward = V.Cross(Y, d.normalized);
                V mid = (a + b) * .5f + outward * .72f;
                HaruCentered(panel, "24/BlueFlower", mid - Y * .12f, V.one * 2.1f, Q.Euler(0, yaw, 0), slavicAtlas);
            }
            break;
        case "Ridge":
        case "Scroll":
            // Soft ink-wash edge stroke only — zero chunky GreatWallStone blocks sticking out under the scroll!
            var inkRim = new Cut();
            Rim(inkRim, v, .025f, -.14f, "2C3138", .022f);
            Rim(inkRim, v, -.14f, -.45f, "8A9098", .026f);
            Mount(inkRim, "Ink border • " + name, panel, V.zero).GetComponent<MeshRenderer>().shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            break;
        case "Root":
        case "Bloom":
            // 《秘境 / The Mystery》: NO Japanese torii arches straddling the road!
            // Keep the dark mysterious stone pathway completely unobstructed and seamlessly fused with the glowing purple forest!
            break;
        }
    }
}
}

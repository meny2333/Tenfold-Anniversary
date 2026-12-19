using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    void Effects(Transform world)
    {
        var live = new List<MeshRenderer>();
        Material ink = Save(new Material(Shader.Find("Tenfold/Sparks")), "Sparks.mat");
        Material water = Save(new Material(Shader.Find("Tenfold/Undertow")), "Undertow.mat");
        void Pool(V centre, float halfLength, bool lava)
        {
            var g = new Cut();
            V x = X * 65, z = Z * halfLength;
            g.Quad(lava ? "FF0000" : "0000FF", -x - z, x - z, x + z, -x + z);
            var sheet = Mount(g, lava ? "Magma" : "Caustics", world, centre).GetComponent<MeshRenderer>();
            sheet.sharedMaterial = water;
            live.Add(sheet);
        }
        Pool(new(0, -3, Span * 10), 69, false);
        Pool(new(0, -7, Span * 12.5f), 35, true);
        // Batched view-facing quads. Local uv1 stores start, life and size, normals the launch velocity.
        void Spray(string name, V centre, float start, int count, string[] palette, int style)
        {
            var coords = new List<V>();
            var offsets = new List<Vector2>();
            var velocity = new List<V>();
            var phase = new List<Vector4>();
            var colors = new List<Color>();
            var tris = new List<int>();
            var corners = new Vector2[] { new(-1, -1), new(1, -1), new(1, 1), new(-1, 1) };
            for (int j = 0; j < count; j++)
            {
                var color = C(palette[j % palette.Length]).linear;
                var dir = Q.Euler(0, 0, R(0, 360)) * Y;
                float life = R(1.25f, 2.55f), birth = start + R(0, .23f), size = R(.16f, .61f);
                V p = V.zero, v = dir * R(5, 15) + Y * 3 + Z * R(-4, 4);
                if (style == 1)
                {
                    p = new((j % 2 == 0 ? 1 : -1) * R(6, 19), R(-5, 0), R(-36, 36));
                    v = new(R(-2, 2), R(2, 8), R(-3, 1));
                    birth += R(-2, 11);
                    life = R(1.95f, 4.9f);
                }
                if (style == 2)
                {
                    p = new(R(-11, 13), R(-3, 4), R(-5, 6));
                    v = new(Mathf.Sign(p.x) * R(3, 15), R(1, 12), R(-5, 5));
                    size = R(.3f, 1.17f);
                }
                if (style == 3)
                {
                    p = new((j % 2 == 0 ? 1 : -1) * R(8, 22), R(-3, 7), R(-34, 34));
                    v = new(R(-8, -3), R(0, 2), 0);
                    birth += R(-3, 10);
                    life = R(1.9f, 4);
                    size = R(.3f, .91f);
                }
                if (style == 4)
                {
                    p = new((j%2==0?1:-1)*R(4.5f,18),R(-4.6f,-2.1f),R(-18,18));
                    v = new(0,.42f,0);
                    birth = start - 1.25f + (j%18)*.3125f;
                    size = R(.65f,1.68f);
                    life = 2.3f;
                }
                if (style == 5)
                {
                    // Rising Kongming sky lanterns & warm aura orbs
                    p = new((j % 2 == 0 ? 1 : -1) * R(7, 30), R(-5, 3), R(-36, 38));
                    v = new(R(-.8f, .8f), R(1.6f, 3.8f), R(-.6f, .8f));
                    birth += R(-2.5f, 12.5f);
                    life = R(3.8f, 7.2f);
                    size = R(.55f, 1.35f);
                }
                int n = coords.Count;
                foreach (var corner in corners)
                {
                    coords.Add(p);
                    velocity.Add(v);
                    offsets.Add(corner);
                    colors.Add(color);
                    phase.Add(new(birth, life, size, style));
                }
                tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            var m = new Mesh { name = name };
            m.SetVertices(coords);
            m.SetNormals(velocity);
            m.SetColors(colors);
            m.SetUVs(0, offsets);
            m.SetUVs(1, phase);
            m.SetTriangles(tris, 0);
            m.bounds = new Bounds(V.zero, new(110, 88, 110));
            var t = Node(name, world, centre);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            meshes.Add(m);
            var mr = t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ink;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            live.Add(mr);
        }
        var amber = new[] { "FF5A26", "FFE66F", "FFF6AD" };
        var blue = new[] { "7CEAFF", "8EBEFF", "F3FFFF" };
        Spray("Pendulum dust", new(0, 0, Span * 7.5f), 70, 660, amber, 1);
        Spray("Breakup", new(2, 0, Span * 9 + 3), 89.69f, 520, blue, 2);
        Spray("Glacier mist", new(0, 0, Span * 9.5f), 89, 640, blue, 1);
        Spray("Sirocco", new(3, 0, Span * 11.5f), 110, 940, amber, 3);
        Spray("Cinders", new(0, 0, Span * 12.5f), 119, 1200, amber, 1);
        Spray("Pollen", new(1, 0, Span * 13.5f), 129, 640, new[] { "FFF98B", "FFFFFF" }, 3);
        Spray("Spirit lights", new(1, 0, Span * 16.5f), 159, 820, new[] { "54D6FF", "FF7791", "FFDC95" }, 1);
        // Spring-Festival firework Starlight sprays removed per user request (replaced by Haru Alley Tyndall GodRays & forest pollen).
        Spray("Signal • gold contacts", new(3, 0, Span * 6 + 18), 60, 140, new[] { "FFFF06", "FFE033" }, 4);
        Spray("Signal • roof pulse", new(4, 0, Span * 6 + 53), 65, 110, new[] { "52EBFF", "6087FF" }, 4);
        // Eye-catching particle layers (Heaven kept serene & uncluttered for minimalist beauty!)
        Spray("Lotus fireflies", new(2, 0, Span * 3.5f), 30, 320, new[] { "FFE899", "9CF7E8" }, 1);
        Spray("Portalburst", new(7, 2, Span * 9.11f), 90.85f, 460, new[] { "FFFFFF", "FFE066", "8CF8FF" }, 2);
        Spray("Alley dandelions", new(-2, 0, Span * 17.5f), 168.5f, 560, new[] { "FFFDF0", "FFE89C", "9CF6FF" }, 3);
        live.AddRange(inlays);
        stage.sparks = live.ToArray();
        var veilMat = Save(new Material(Shader.Find("Tenfold/Whiteout")), "Whiteout.mat");
        var curtain = new Cut();
        curtain.Quad(Snow, V.zero, X, X + Y, Y);
        stage.veil = Mount(curtain, "WhiteoutVeil", stage.lens.transform, Z * 2.5f).GetComponent<MeshRenderer>();
        stage.veil.sharedMaterial = veilMat;
        var imp = (TextureImporter)UnityEditor.AssetImporter.GetAtPath(Root + "Postmarks.png");
        if (imp.npotScale != TextureImporterNPOTScale.None ||
            imp.textureCompression != TextureImporterCompression.Uncompressed)
        {
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
        var type = Save(
            new Material(Shader.Find("Tenfold/Postmark")) {
                mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Postmarks.png")
            },
            "Postmark.mat");
        var label = new Cut();
        label.Quad(Snow, V.zero, X, X + Y, Y);
        stage.caption = Mount(label, "Letterpress", stage.lens.transform, Z * 3).GetComponent<MeshRenderer>();
        stage.caption.sharedMaterial = type;
    }
}
}

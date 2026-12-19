using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    // A dark pause under the wine-red canopy before the bridge.
    void Twilight(Transform world)
    {
        var g = new Cut();
        var sparks = new Cut();
        g.Box(new(0, -6, 194), new(68, 2, 27), "19214E");
        g.Box(new(3, -5, 195), new(10, .34f, 26), "293E7A", -12);
        foreach (V p in new V[] { new(-9, -5, 180), new(19, -5, 182), new(-17, -5, 192), new(16, -5, 200),
                                  new(-7, -5, 205), new(26, -5, 211) })
        {
            V drift = p.x < 0 ? X : -X;
            V fork = p + 12 * Y - drift * 2, peak = fork + Y * 5 + drift * 4;
            Twig(g, p, fork, 2.5f, "48213D");
            Twig(g, fork, peak, 1.38f, "552342");
            Twig(g, p + Y * 6, fork + 6 * drift + Z * 3, .8f, "722040");
            Facet(g, peak, new(6, 3, 5), "7E214B");
            Facet(g, fork + 5 * drift + Z * 3, new(3.4f, 2.4f, 3.6f), "B53246");
            for (int i = 0; i < 6; i++)
                Twig(g, p + Y * 4, p + Q.Euler(0, i * 60, 0) * Z * 7, .88f, "51213E");
        }
        foreach (V p in new V[] { new(-4, -4, 183), new(9, -4, 191), new(-4, -4, 198), new(12, -4, 205) })
        {
            Facet(g, p, new(4, 3.6f, 4), "322951");
            for (int j = 0; j < 7; j++)
            {
                V basePt = p + new V(R(-3, 3), 2, R(-3, 3));
                V top = basePt + new V(R(-.6f, .6f), R(1, 3), R(-.5f, .5f));
                Twig(g, basePt, top, .14f, "317EAB");
                Facet(g, top, new(.21f, .49f, .21f), "76EAFF", 5);
            }
        }
        for (int j = 0; j < 144; j++)
        {
            V p = new(R(-17, 20), R(-4, 9), R(180, 207));
            if (j % 3 == 0)
                Star(sparks, p, R(.08f, .25f), "79EEFF");
            else
                sparks.Face("EB3853", p, p + new V(.58f, .15f, .27f), p + new V(.12f, .36f, -.2f));
        }
        stage.embers = Mount(sparks, "03 • Scarlet leaves", world, V.zero);
        Mount(g, "03 • Twilight pool", world, V.zero);
    }
    // The fireflies gather into a second postmark, just before the lantern festival.
    void NightOrchard(Transform world)
    {
        // Ch 16: 《秘境 / The Mystery》 (ChronosAeon): misty purple leafless forest, glowing cyan/violet spirit particles & dark stone ruins
        // where the pathway blends directly into the mysterious twilight woodland!
        var grove=Node("Return address",world,Z*(16*Span));
        var g=new Cut();
        g.Box(new(0,-1.85f,30.6f),new(98,1.2f,73.2f),"221945");
        g.Box(new(0,-1.18f,32.1f),new(42,.35f,70.2f),"2D2256");
        foreach(var p in new V[]{new(-13,-2.2f,3),new(16,-2.2f,11),new(-17,-2.2f,18),new(19,-2.2f,25),
                                 new(-10,-2.2f,35),new(14,-2.2f,43),new(-14,-2.2f,51),new(16,-2.2f,60)})
        {
            int side=p.x>0?1:-1;
            g.Taper(p-Y*2.5f,6.2f,3.6f,5f,"311F4E",6);
            V a=p+Y*7.5f, b=p+Y*14.5f-X*3*side, c=b-X*side*5+Y*3.5f;
            Twig(g,p,a,1.9f,"3B2659");Twig(g,a,b,1.25f,"4D3173");Twig(g,b,c,.72f,"664294");
            Twig(g,a,b+X*5*side+Z*2,1.2f,"442B68");
            // Leafless eerie branches & glowing purple/cyan spirit orbs (matching The Mystery's purple realm with leafless trees!)
            for(int i=0;i<5;i++)
            {
                V end=a+new V(-side*R(2,5.5f),R(1,5.5f),R(-4.5f,5.5f));
                Twig(g,a-Y*2.5f,end,.44f,"52357C");
                V bead=end-Y*R(.8f,2.6f);
                Facet(g,bead,new(.28f,.54f,.28f),i%2==0?"B97BFF":"63F5FF");
            }
            for(int i=0;i<24;i++)
            {
                V o=p+new V(R(-6,6),.4f,R(-6,6));
                V tip=o+new V(R(-.65f,.65f),R(.8f,4.2f),R(-.9f,.9f));
                Twig(g,o,tip,.11f,"2E4E82");
                Facet(g,tip,new(.24f,.58f,.24f),i%2==0?"7CFAFF":"9E6BFF",5);
            }
        }
        Mount(g,"The glow orchard",grove,V.zero);
        var moon=new Cut();
        moon.Ring(V.zero,5.6f,5.6f,"6D52B8",40);
        moon.Ring(-Z*.08f,5.1f,5.1f,"D8C8FF",40);
        moon.Ring(V.zero,6.2f,.08f,"8CF6FF");
        Star(moon,-Z*.21f,3.4f,"A682FF");
        Mount(moon,"The wax seal",grove,new(-12,4.5f,62)).localRotation=Q.Euler(28,0,0);
    }
    void Emerald(Transform world)
    {
        var g = new Cut();
        var petals = new Cut();
        var sails = new List<Transform>();
        g.Box(new(0, -3.5f, 373), new(104, 4.4f, 78), "D69B56");
        g.Box(new(0, -1.25f, 373), new(62, .45f, 74), "88B850");
        void House(V p, float r, bool mill)
        {
            g.Taper(p - Y * 2, r * 1.78f, r * 1.77f, 2, "FFE2A8", 9);
            g.Taper(p, r * .95f, r, r * 1.48f, "FFEAC7", 10);
            g.Taper(p, r, r, .39f, "BF7752", 10);
            V eave = p + Y * 1.48f * r;
            g.Taper(eave - Y * .18f, r * 1.33f, r * 1.28f, .34f, "124675", 12);
            g.Taper(eave, r * 1.34f, .5f * r, r * .52f, "168ABD", 12);
            V peak = eave + Y * r * 1.45f + X * r * .23f;
            for (int i = 0; i < 12; i++)
            {
                V D(float k) => Q.Euler(0, k * 30, 0) * Z * r;
                V a = D(i), b = D(i + 1);
                g.Face(i % 2 == 0 ? "209ED1" : "51C9DC", eave + Y * r * .51f + a * .52f, eave + Y * r * .51f + b * .52f,
                       peak);
                g.Face("135985", eave + a * 1.29f, eave + b * 1.29f, eave + (a + b) * .54f - Y * r * .33f);
            }
            Facet(g, peak, V.one * r * .118f, Gold);
            g.Face("F14437", peak, peak - Y * r * .32f, peak + X * r * .67f - Y * r * .14f);
            V door = p - Z * r * .98f + Y * r * .42f;
            g.Box(door, new V(.57f, .84f, .09f) * r, "7E362C");
            g.Box(door - Z * .07f, new V(.45f, .74f, .09f) * r, "E86737");
            g.Ring(door + Y * r * .35f - Z * r * .06f, r * .29f, r * .29f, "9C3D29", 12);
            g.Ring(door + Y * r * .35f - Z * r * .07f, r * .21f, r * .21f, "FFBF4D", 12);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                V window = p + X * sign * r * .96f + Y * r * .73f;
                g.Box(window, new V(.07f, .63f, .58f) * r, "5B3935");
                g.Box(window + X * sign * r * .05f, new V(.05f, .46f, .41f) * r, "34BCCC");
                g.Box(window + X * sign * r * .09f, new V(.043f, .53f, .05f) * r, Cream);
                g.Box(window + X * sign * r * .09f, new V(.043f, .06f, .51f) * r, Cream);
            }
            if (!mill)
                return;
            var vane = new Cut();
            for (int i = 0; i < 4; i++)
            {
                var q = Q.Euler(0, 0, i * 90);
                vane.Box(q * Y * .63f * r, new V(.064f, 1.32f, .08f) * r, Bark, 0, i * 90);
                vane.Quad(i % 2 == 0 ? "FFF6CA" : "FF6040", q * Y * r * .33f, q * Y * r * 1.27f,
                          q * new V(.34f, 1.25f, 0) * r, q * new V(.13f, .44f, 0) * r);
            }
            Facet(vane, -Z * .22f, new(.59f, .59f, .5f), Gold);
            sails.Add(Mount(vane, "06 • Sails " + sails.Count, world, eave - Z * r * 1.41f));
        }
        House(new(12, -.85f, 357), 3.8f, true);
        House(new(-11, -.85f, 376), 4.2f, false);
        House(new(11, -.85f, 387), 3.5f, true);
        House(new(-22, -.7f, 358), 3.1f, false);
        // Haru 24 LevelAlley authentic Windmill tower & blades in the village meadow
        slavicAtlas ??= Palette("AlleyAtlas", "24/Slavic_D_15", "FFFFFF", .05f);
        var alleyMill = HaruCentered(world, "24/Windmill_01", new(-15, 2.2f, 391), V.one * 1.15f, Q.Euler(0, 28, 0),
                                     slavicAtlas);
        sails.Add(HaruCentered(alleyMill, "24/Windmill_Blades_01", new(0, 2.6f, -.82f), V.one * .042f, Q.identity,
                               slavicAtlas, slavicAtlas));
        stage.mills = sails.ToArray();
        void Orchard(V p, float height)
        {
            g.Taper(p - Y * 3, 5.9f, 6.23f, 3, "B78037", 7);
            g.Taper(p, 6.26f, 6.26f, .25f, "B9C72A", 7);
            V top = p + Y * height;
            Twig(g, p, top, .24f, "9B4827");
            for (int k = 0; k < 3; k++)
            {
                V tip = top + new V((k - 1) * 2.5f, k == 1 ? 0 : -2, k - 1);
                Twig(g, top - Y * height * .58f, tip, .14f, "943D28");
                Facet(g, tip, new V(2.4f, 1.8f, 2.1f) * height * .103f,
                      k == 0   ? "E94E1C"
                      : k == 1 ? "FF8B14"
                               : "FFBB19",
                      6);
            }
        }
        foreach (var p in new V[] { new(-12, -1, 346), new(18, -1, 348), new(-11, -1, 358), new(17, -1, 368),
                                    new(8, -1, 375), new(-12, -1, 386), new(-23, -1, 375), new(26, -1, 370) })
            Orchard(p, R(7, 12));
        foreach (var p in new V[] { new(13, -1.32f, 348), new(-9, -1.32f, 367), new(10, -1.32f, 381),
                                    new(-9, -1.32f, 383), new(-9.5f, -1.32f, 392), new(11, -1.32f, 395) })
        {
            g.Taper(p, 2.66f, 2.98f, .44f, "FDE8A7");
            g.Taper(p + Y * .44f, 2.71f, 2.61f, .12f, "93B72E");
            for (int j = 0; j < 9; j++)
            {
                V root = p + Y * .44f + Q.Euler(0, 40 * j, 0) * X * 1.94f;
                V tip = root + Y * R(1.1f, 2.65f);
                Twig(g, root, tip, .053f, "497633");
                g.Face("5F993A", root, tip * .5f + root * .5f + X * .64f, root + Y * .6f);
                for (int k = 0; k < 5; k++)
                {
                    V d = Q.Euler(0, 72 * k, 0) * Z;
                    g.Face(k % 2 == 0 ? "EE2769" : "FF7F9B", tip, tip + d * .56f + Y * .52f,
                           tip + Q.Euler(0, 56, 0) * d * .39f);
                }
                Facet(g, tip + Y * .14f, V.one * .19f, "FFF16C", 5);
            }
        }
        for (int j = 0; j < 178; j++)
        {
            V p = new(R(-21, 22), R(-3, 8), R(343, 403));
            petals.Face(j % 2 == 0 ? "F94461" : "FFF398", p, p + new V(.39f, .07f, .1f), p + new V(.26f, .22f, .36f));
        }
        stage.petals = Mount(petals, "06 • Petal gust", world, V.zero);
        Mount(g, "06 • Yellow brick village", world, V.zero);
        var felt = new Cut();
        felt.Box(new(3, -6, 435), new(59, 3, 65), "38283A");
        Mount(felt, "07 • Resonance", world.parent, -Z * 67.88225f);
    }
    void InkWash(Transform world)
    {
        var g = new Cut();
        // Dancing Line 《龙 / The Loong》 (v3.1.0): Monochrome Shuimohua Xuan rice-paper scroll & misty karst peaks
        g.Box(new(0, -2.35f, 576), new(132, 1.8f, 88), "EAE6DC");
        void InkMountain(float x, float z, float h, float r, string inkDark, string inkWash, bool near)
        {
            V p = new(x, -5.4f, z);
            V start = p + X * r;
            V crest = p + Y * h - X * .16f * r;
            for (int i = 1; i <= 12; i++)
            {
                V next = p + Q.Euler(0, i * 30f, 0) * X * (r * R(.84f, 1.18f));
                V mid = (start + next + crest) * .3333f + Y * h * R(.10f, .34f);
                g.Face(inkWash, start, next, mid, 1.02f);
                g.Face(inkDark, start, mid, crest, .95f);
                g.Face(inkWash, next, mid, crest, .89f);
                g.Face("E6E2D8", mid, crest, V.Lerp(mid, next, .22f));
                start = next;
            }
            g.Box(p + Y * (h * .28f), new(r * 2.25f, h * .10f, r * 1.65f), "EFECE2", x * 3f);
            g.Box(p + Y * (h * .22f) + X * (r * .35f), new(r * 1.85f, h * .07f, r * 1.35f), "D6D8D5", -x * 2f);
            if (near)
            {
                V trunk = crest - Y * (h * .22f) + X * (x > 0 ? -r * .25f : r * .25f);
                V crown = trunk + new V(x > 0 ? -1.8f : 1.8f, 1.2f, .4f);
                Twig(g, trunk - Y * 1.1f, crown, .16f, "1E2228");
                g.Box(crown + Y * .22f, new(2.4f, .24f, 1.5f), "2B3038", 15);
                g.Box(crown - X * .6f + Y * .48f, new(1.7f, .20f, 1.2f), "454B54", -12);
            }
        }
        InkMountain(-38, 606, 23, 15, "9FA5AD", "C8CCD1", false);
        InkMountain(37, 598, 21, 14, "A7ADB5", "CDD1D5", false);
        InkMountain(-30, 580, 17, 10.5f, "666D77", "969CA4", false);
        InkMountain(30, 586, 16, 9.8f, "6F7680", "9EA4AC", false);
        InkMountain(27, 556, 14, 8.2f, "545A64", "888E97", true);
        InkMountain(-19, 553, 12, 7.5f, "2E333B", "666C76", true);
        InkMountain(-22, 575, 12.5f, 7.2f, "262B32", "5D636D", true);
        InkMountain(-26, 600, 15, 8.5f, "343A43", "6E7580", true);
        // Jiangnan ink-wash sampan boats (水墨江南乌篷扁舟) & ink lotus pads (水墨残荷) from 《The Loong》
        void InkBoat(V at, float yaw, float scale)
        {
            var q = Q.Euler(0, yaw, 0);
            for (int k = -3; k < 3; k++)
            {
                float u0 = k / 3.5f, u1 = (k + 1) / 3.5f;
                float w0 = (1 - u0 * u0) * .62f * scale, w1 = (1 - u1 * u1) * .62f * scale;
                float y0 = u0 * u0 * .32f * scale, y1 = u1 * u1 * .32f * scale;
                V a0 = at + q * new V(-w0, y0, u0 * 2.6f * scale), b0 = at + q * new V(w0, y0, u0 * 2.6f * scale);
                V a1 = at + q * new V(-w1, y1, u1 * 2.6f * scale), b1 = at + q * new V(w1, y1, u1 * 2.6f * scale);
                g.Quad("21252B", a0, b0, b1, a1);
                g.Quad("3A4048", a0, a1, a1 - Y * .22f * scale, a0 - Y * .22f * scale);
                g.Quad("3A4048", b1, b0, b0 - Y * .22f * scale, b1 - Y * .22f * scale);
            }
            g.Box(at + q * new V(0, .42f * scale, -.15f * scale), new(.92f * scale, .48f * scale, 1.55f * scale),
                  "464C55", yaw);
            Twig(g, at + q * new V(.2f, .22f, .8f) * scale, at + q * new V(1.3f, -.12f, -1.6f) * scale, .045f,
                 "2B3038");
        }
        InkBoat(new(-10.5f, -1.42f, 562.5f), 28f, 1.25f);
        InkBoat(new(9.2f, -1.42f, 576.5f), -34f, 1.15f);
        foreach (V pad in new V[] { new(-8.2f, -1.44f, 559f), new(-12.4f, -1.44f, 565.5f), new(7.4f, -1.44f, 573.5f),
                                    new(11.6f, -1.44f, 579f), new(-13.5f, -1.44f, 588f) })
        {
            for (int k = 0; k < 7; k++)
            {
                V e0 = pad + Q.Euler(0, k * 46f, 0) * Z * 1.15f;
                V e1 = pad + Q.Euler(0, (k + 1) * 46f, 0) * Z * 1.15f;
                g.Face(k % 2 == 0 ? "383D45" : "5E646E", pad + Y * .04f, e0, e1);
            }
        }
        for (int j = 0; j < 24; j++)
        {
            V p = new(j % 2 == 0 ? R(-36, -13) : R(13, 37), R(-.8f, 3.8f), R(548, 608));
            float r = R(2.0f, 4.0f);
            g.Box(p, new V(2.2f, .24f, 1.2f) * r, j % 3 == 0 ? "D0D3D8" : "E6E3DA");
            g.Box(p + new V(.25f, .26f, -.1f) * r, new V(1.1f, .34f, .85f) * r, "F0EDE4");
        }
        var ripples = new List<Transform>();
        float[] rings = { 2.1f, 2.8f, 4.4f, 5.9f, 6.5f };
        foreach (V pool in new V[] { new(10, -1.45f, 551), new(-11, -1.45f, 563), new(9, -1.45f, 575),
                                     new(-15, -1.45f, 589), new(7, -1.45f, 601) })
        {
            var water = new Cut();
            for (int i = 0; i < rings.Length; i++)
            {
                float r = rings[i];
                V D(int k) => Q.Euler(0, k * 18 + i * 51, 0) * Z;
                for (int j = 0; j < 18; j++)
                {
                    float w = (.025f + .16f * Sin(PI * j / 18)) * (i % 2 == 0 ? 1 : .65f);
                    water.Quad(i % 2 == 0 ? "3B4048" : "8A9099", D(j) * r, D(j + 1) * r, D(j + 1) * (r + w),
                               D(j) * (r + w));
                }
            }
            ripples.Add(Mount(water, "09 • Pool " + ripples.Count, world, pool));
        }
        stage.ripples = ripples.ToArray();
        Mount(g, "09 • Rice paper", world, V.zero);

        // Authentic 2D Shuimohua Chinese Dragon Painted Directly Into the Landscape Scroll (中国龙直接入画，不做3D模型!)
        string texPath = Root + "LoongScroll.png";
        var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
        if (imp && (imp.npotScale != UnityEditor.TextureImporterNPOTScale.None ||
                    imp.textureCompression != UnityEditor.TextureImporterCompression.Uncompressed ||
                    !imp.alphaIsTransparency))
        {
            imp.npotScale = UnityEditor.TextureImporterNPOTScale.None;
            imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
        var scrollMat = Save(new Material(Shader.Find("Tenfold/InkScroll"))
        {
            mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(texPath)
        }, "LoongScroll.mat");

        // Gently curved horizontal handscroll canvas (长卷展开于天际山峦之间): 36 columns × 2 rows
        const int cols = 36;
        const float width = 34f, height = 16.5f;
        var verts = new List<V>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int c = 0; c <= cols; c++)
        {
            float u = c / (float)cols;
            float x = (u - .5f) * width;
            // Gentle traditional handscroll arc wrapping the horizon slightly
            float zArc = 2.6f * (u - .5f) * (u - .5f) * 4f;
            verts.Add(new V(x, -height * .5f, zArc));
            verts.Add(new V(x, height * .5f, zArc));
            uvs.Add(new Vector2(u, 0f));
            uvs.Add(new Vector2(u, 1f));
            if (c < cols)
            {
                int b0 = c * 2;
                tris.AddRange(new[] { b0, b0 + 1, b0 + 3, b0, b0 + 3, b0 + 2 });
            }
        }
        var scrollMesh = new Mesh { name = "09 • Ink dragon scroll" };
        scrollMesh.SetVertices(verts);
        scrollMesh.SetUVs(0, uvs);
        scrollMesh.SetTriangles(tris, 0);
        scrollMesh.RecalculateNormals();
        scrollMesh.RecalculateBounds();
        meshes.Add(scrollMesh);
        var scrollNode = Node("09 • Ink dragon", world, V.zero);
        scrollNode.gameObject.AddComponent<MeshFilter>().sharedMesh = scrollMesh;
        var scrollMr = scrollNode.gameObject.AddComponent<MeshRenderer>();
        scrollMr.sharedMaterial = scrollMat;
        scrollMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        scrollMr.receiveShadows = false;
        stage.dragon = scrollNode;
        stage.dragonInk = scrollMr;
    }
}
}

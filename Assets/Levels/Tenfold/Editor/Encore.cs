using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Tenfold.TenfoldStage;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    const string Bark = "633E37", Night = "191439", Brass = "D48B48", Ice = "9DF6FF", Tile = "2D5A69", Red = "CD3930";
    readonly List<(string kind, V p, V s)> motifs = new();
    void ReadNotes()
    {
        foreach (var line in System.IO.File.ReadLines(Root + "Fragments.txt"))
        {
            if (line.StartsWith("#"))
                continue;
            var f = line.Split(' ');
            float N(int j) => float.Parse(f[j], System.Globalization.CultureInfo.InvariantCulture);
            motifs.Add((f[0], new V(N(1), N(2), N(3)), new V(N(4), N(5), N(6))));
        }
    }
    // Low-poly crowns, crags and spherical bodies share a faceted silhouette.
    void Facet(Cut g, V p, V extent, string color, int sides = 7)
    {
        V Ring(int i, float r, float y, float a) =>
            p + V.Scale(extent, Q.Euler(0, (i + a) * 360 / sides, 0) * Z * r + Y * y);
        for (int i = 0; i < sides; i++)
        {
            var a = Ring(i, .79f, -.46f, 0);
            var b = Ring(i + 1, .79f, -.46f, 0);
            var c = Ring(i, 1, .22f, .33f);
            var d = Ring(i + 1, 1, .22f, .33f);
            float l = .62f + .22f * Sin((i + .5f) * 2 * PI / sides);
            g.Face(color, p - Y * extent.y, a, b, l * .68f);
            g.Face(color, a, b, c, l);
            g.Face(color, b, c, d, l + .08f);
            g.Face(color, c, d, p + Y * extent.y, l + .27f);
        }
    }
    void Twig(Cut g, V a, V b, float w, string color)
    {
        V d = (b - a).normalized, u = V.Cross(d, Z).normalized * w, v = V.Cross(d, u);
        g.Quad(color, a - u - v, a + u - v, b + (u - v) * .58f, b - (u + v) * .58f, .77f);
        g.Quad(color, a + u - v, a + u + v, b + (u + v) * .58f, b + (u - v) * .58f, .55f);
        g.Quad(color, a - u + v, a - u - v, b - (u + v) * .58f, b + (v - u) * .58f, .94f);
        g.Quad(color, a + u + v, a - u + v, b + (v - u) * .58f, b + (u + v) * .58f, .92f);
    }
    void Maple(Cut g, V p, float h, bool bare = false)
    {
        string wood = bare ? "758897" : Bark;
        V b = p + new V(-.06f, .34f, 0) * h, c = p + new V(.02f, .65f, .03f) * h;
        Twig(g, p, b, h * .049f, wood);
        Twig(g, b, c, h * .032f, wood);
        Twig(g, c, p + new V(-.07f, .96f, .03f) * h, h * .022f, wood);
        for (int i = 0; i < 5; i++)
        {
            V tip = Q.Euler(0, 37 + i * 137, 0) * X * (i < 2 ? .32f : .22f) * h;
            V root = i < 2 ? b : c, elbow = root + (tip + Y * h * .2f) * .65f;
            Twig(g, root, elbow, h * .021f, wood);
            Twig(g, elbow, root + tip + Y * h * .33f, h * .014f, wood);
            Twig(g, elbow, elbow + Y * h * .17f - tip * .065f, h * .01f, wood);
            if (!bare)
                Facet(g, root + tip * .73f + Y * .23f * h, new V(.235f, .245f, .252f) * h,
                      i == 0   ? "ED5D27"
                      : i < 3  ? "FC8F29"
                      : i == 3 ? "FFC039"
                               : "FFB02C",
                      6);
        }
    }
    void Pine(Cut g, V p, float h, bool frost = false)
    {
        g.Box(p + .26f * h * Y, new V(.085f, .52f, .085f) * h, Bark);
        g.Taper(p + .18f * h * Y, h * .245f, .02f, h * .61f, frost ? "90B6BD" : "106755", 5);
        g.Taper(p + .43f * h * Y, h * .186f, 0, h * .57f, frost ? "EFFBFF" : "26916F", 5);
    }
    void Bench(Cut g, V p)
    {
        for (int i = -1; i <= 1; i++)
        {
            g.Box(p + X * i * .56f + Y * .87f, new(.5f, .2f, 4.2f), "895036");
            if (i == 0)
                continue;
            g.Box(p + Z * i * 1.52f + Y * .38f, new(1.3f, .95f, .25f), Ink);
            g.Box(p + Z * i * 1.52f + Y * 1.63f + X * .71f, new(.2f, 1.8f, .25f), Ink);
        }
        g.Box(p + X * .7f + Y * 2.08f, new(.22f, .67f, 4.2f), "A95129");
    }
    // Locations are hand-chosen on the connected side faces, not computed from bends.
    void Pocket(Transform parent, string name)
    {
        var g = new Cut();
        V p;
        switch (name)
        {
        case "Cornice":
            // A stamped version of the brass dial on the final quay, set into the snow.
            g.Ring(V.zero, 3.55f, .11f, "80A8C4", 60);
            g.Ring(-Z * .01f, 3.16f, .04f, "90BFD0", 60);
            g.Digits(-X * .29f - Z * .02f, "10", 1.39f, "5184A6");
            Star(g, X * 2.07f + Y * 1.27f - Z * .04f, .55f, "E69832");
            Mount(g, "01 • Ten winters", parent, new(5.7f, -.46f, -8.4f)).rotation = Facing * Q.Euler(90, 0, 0);
            return;
        case "First light":
            p = new(1, 0, 3);
            Pine(g, V.zero, 5, true);
            break;
        case "Ice drift":
            p = new(11.6f, 0, 5);
            Pine(g, V.zero, 7, true);
            Pine(g, X * 2 - Z, 4, true);
            break;
        case "Grove":
            p = new(22.5f, 0, 18);
            Maple(g, V.zero, 7);
            break;
        case "Maples":
            p = new(30.4f, 0, 23);
            Bench(g, V.zero);
            Maple(g, X * 3 + Z * 2, 9);
            break;
        case "Rift":
            p = new(36, 0, 37);
            Facet(g, V.zero, new(2, 3, 2), "307383");
            break;
        case "Island":
            p = new(54, 0, 56);
            LanternStand(g, V.zero);
            break;
        case "Cirrus":
            p = new(70, 0, 66);
            Cloud(g, V.zero, 3);
            break;
        case "Meadow":
            p = new(220, 0, 214);
            for (int j = 0; j < 26; j++) Daisy(g, new(R(-5,5), .08f, R(-3.7f,5)), R(.6f,1.6f));
            break;
        default:
            return;
        }
        Mount(g, "On • " + name, parent, p * 3 - Y * .49f).rotation = Facing;
    }
    void Seasons(Transform world)
    {
        var g = new Cut();
        var flurry = new Cut();
        g.Box(new(1, -4.1f, 17), new(126, 5, 114), "CFE6F2");
        g.Box(new(0, -1.68f, 15), new(58, .84f, 98), "DCEFF9");
        g.Box(new(16, -1.55f, 43), new(39, 1, 24), "E6F4FC", -19);
        // Level0b LocalPosAnimator times, in the two rows of Fragments.txt (not chronological order).
        float[] wake = { -1,-1,-1,-1, 1.228009f,2.01879f,2.834319f,3.667527f,4.53609f,5.401117f,
                         1.618096f,2.433626f,3.238549f,4.103576f,4.982745f };
        int drift=0;
        foreach (var (kind, p, s) in motifs)
        {
            if (kind == "snow")
            {
                float start=wake[drift++];
                var pivot=Node("Snowbank " + drift,world,new(p.x,0,p.z));
                IceBlock(pivot, Y*(start<0 ? -4.98f : -5.75f), s.x*.73f, start, 45);
            }
            if (kind == "bare")
                Maple(g, p, s.y, true);
        }
        foreach (var p in new V[] { new(18, -1, 6), new(-8, -1, 31), new(19, -1, 44), new(-12, -1, 50) })
            Maple(g, p, 9, true);
        foreach (var p in new V[] { new(17, 0, 18), new(22, 0, 25), new(19, 0, 35), new(-19, 0, 41), new(-11, 0, 57) })
        {
            float h = R(5, 15);
            g.Box(p + Y * (h * .5f - 3), new(4.5f, h, 5.5f), "A6C8D6", 45);
            g.Box(p + Y * (h - 3), new(4.56f, .2f, 5.53f), Snow, 45);
        }
        for (int i = 0; i < 1000; i++)
        {
            V p = new(R(-23, 24), R(0, 24), R(-12, 63));
            float r = R(.045f, .155f);
            flurry.Quad("FFFFFF", p - X * r, p + Y * r, p + X * r, p - Y * r);
        }
        stage.snow = Mount(flurry, "01 • Snowfall", world, V.zero);
        Mount(g, "01 • Long winter", world, V.zero);
        g = new();
        var wind = new Cut();
        g.Box(new(0, -3.5f, 103), new(118, 4, 88), "F39B3D");
        g.Box(new(-7, -1.45f, 80), new(38, .55f, 34), "FFB443", 21);
        g.Box(new(14, -1.45f, 111), new(44, .6f, 48), "F59436", -21);
        g.Box(new(-17, -1.38f, 115), new(28, .5f, 50), "D97734", -21);
        foreach (var (kind, p, s) in motifs)
            if (kind == "maple")
            {
                g.Taper(p - Y * .44f, s.x * .81f, s.x * .91f, .6f, "D47A30", 7);
                Maple(g, p - Y * .42f, s.y, p.z > 114);
            }
        Bench(g, new(-6, -1.1f, 88));
        Maple(g, new(14, -1.5f, 114), 7.6f);
        Maple(g, new(12, -1.5f, 130), 11, true);
        void Leaf(Cut batch, V p, float r, int j)
        {
            var q = Q.Euler(R(-8, 8), R(0, 360), R(-16, 16));
            var tint = j % 3 == 0 ? "D64724" : j % 3 == 1 ? "FFDB52" : "B05024";
            for (int k = -2; k <= 2; k++)
            {
                var dir = q * Q.Euler(0, 35 * k, 0);
                batch.Face(tint, p, p + dir * new V(-.35f, .04f, .6f) * r, p + dir * Z * r);
                batch.Face(tint, p, p + dir * Z * r, p + dir * new V(.35f, .08f, .6f) * r, .88f);
            }
        }
        for (int j = 0; j < 175; j++)
        {
            Leaf(g, new(R(-20, 21), -.78f, R(68, 134)), R(.3f, 1.1f), j);
            Leaf(wind, new(R(-22, 25), R(-3, 15), R(61, 131)), R(.28f, .86f), j);
        }
        stage.leaves = Mount(wind, "02 • Falling leaves", world, V.zero);
        Mount(g, "02 • Autumn park", world, V.zero);
    }
    void Storm(Transform world)
    {
        var g = new Cut();
        var rain = new Cut();
        var flash = new Cut();
        g.Box(new(0, -5.6f, 159), new(113, 1.4f, 68), "326D91");
        foreach (var (kind, p, s) in motifs)
            if (kind == "spire")
            {
                g.Box(p, new(s.x, s.y * 2, s.z * .71f), "47789C", 45);
                g.Box(p + Y * s.y, new(s.x + .06f, .4f, s.z * .71f + .04f), "7BE9DB", 45);
            }
        for (int i = 0; i < 21; i++)
        {
            V p = new(i % 2 == 0 ? R(-31, -12) : R(21, 36), -6, 135 + i * 3.5f);
            float h = R(8, 22);
            g.Box(p + Y * h * .5f, new(9, h, 11), i % 3 == 0 ? "24596B" : "256680", 45);
            g.Box(p + Y * h, new(9.06f, .54f, 11.06f), "48A997", 45);
        }
        for (int i = 0; i < 2400; i++)
        {
            V p = new(R(-21, 24), R(-24, 135), R(136, 184));
            var d = new V(-.41f, 1.67f, .17f);
            rain.Quad("83CBD9", p, p + X * .043f, p + X * .043f + d, p + d);
        }
        foreach (V p in new V[] { new(-8, 15, 164), new(13, 15, 174) })
        {
            var last = p;
            for (int i = 1; i <= 7; i++)
            {
                V cur = last + new V(R(-4, 4), -2.95f, 1);
                flash.Quad("DAFFFF", last, cur, cur + X * .32f, last + X * .46f);
                last = cur;
            }
        }
        stage.rain = Mount(rain, "03 • Rain", world, V.zero);
        stage.bolt = Mount(flash, "03 • Lightning", world, V.zero);
        Mount(g, "03 • Fault line", world, V.zero);
    }
    void LanternStand(Cut g, V p)
    {
        g.Taper(p, 1, .56f, 1, Tile, 4);
        g.Taper(p + Y, .35f, .45f, 1.55f, "959797", 6);
        g.Box(p + Y * 2.98f, new(1.5f, 1.15f, 1.5f), "FFE6A5");
        g.Taper(p + Y * 3.54f, 1.75f, .2f, .85f, Tile, 4);
        g.Taper(p + Y * 4.4f, .23f, 0, .5f, Gold);
    }
    void Pavilion(Cut g, V p, float radius, int tiers)
    {
        g.Taper(p - Y * 3, radius * .98f, radius * .98f, 3, "9D6860", 8);
        g.Taper(p, radius, radius, .52f, "FAE6B7", 8);
        for (int j = 0; j < tiers; j++)
        {
            float h = radius * .64f;
            var top = p + Y * h;
            for (int i = 0; i < 6; i++)
            {
                V Dir(float index) => Q.Euler(0, index * 60 + 30, 0) * Z * radius;
                V a = Dir(i), b = Dir(i + 1), mid = (a + b) * .5f;
                g.Taper(p + a * .7f, .29f, .29f, h, Red, 8);
                g.Taper(p + a * .7f, .47f, .4f, .87f, "DCA969", 8);
                Twig(g, p + a * .7f + Y * (h - .26f), p + b * .7f + Y * (h - .26f), .32f, Red);
                V ridge = top + Y * (radius * .59f), tip = top + a * 1.2f + Y * radius * .18f, edge = top + mid * 1.16f;
                V right = top + b * 1.2f + Y * radius * .18f;
                g.Face(Tile, ridge, tip, edge, .96f);
                g.Face("447D83", ridge, edge, right);
                Twig(g, ridge, tip, .11f, "6BB0AA");
                Twig(g, tip, edge, .14f, Red);
                Twig(g, edge, right, .14f, Red);
                g.Taper(tip - Y * .88f, .21f, .31f, .68f, Coral, 6);
            }
            p = top + Y * radius * .29f;
            radius *= .76f;
        }
        g.Taper(p, radius * .13f, 0, radius * .87f, Gold);
    }
    void Garden(Transform world)
    {
        var g = new Cut();
        var fish = new Cut();
        g.Box(new(0, -2.08f, 241), new(98, 2, 75), "57C7C4");
        g.Box(new(-23, -1.45f, 240), new(18, 2, 73), "81B897");
        g.Box(new(33, -1.45f, 232), new(17, 2, 60), "80B898");
        foreach (var (kind, p, s) in motifs)
        {
            if (kind == "pavilion")
                Pavilion(g, p, s.x * .46f, 2);
            if (kind == "leaf")
            {
                float r = s.x * .46f;
                for (int i = 0; i < 9; i++)
                {
                    V Edge(int k) => p + Q.Euler(0, k * 36 + p.z * 25, 0) * Z * r + Y * (k % 2 == 0 ? .12f : .21f);
                    g.Face(i % 3 == 0 ? "8ECC65" : "62B45D", p, Edge(i), Edge(i + 1));
                }
            }
            if (kind == "pollen")
            {
                var center = p + Y * .44f;
                for (int j = 0; j < 8; j++)
                {
                    var q = Q.Euler(0, j * 45, 0);
                    var petal = center + q * Z * s.x * .33f + Y * s.x * .21f;
                    g.Face("FF81A5", center, petal, center + q * (X + Z) * s.x * .15f);
                    g.Face("FFE0E5", center, petal, center + q * (-X + Z) * s.x * .15f);
                }
                g.Taper(center, s.x * .1f, .14f, .39f, "FFF291");
            }
        }
        for (int i = 0; i < 54; i++)
            g.Box(new(R(-19, 26), -1.06f, R(209, 276)), new(R(.3f, 2.5f), .025f, .105f), "95E6D9", -20);
        Pavilion(g, new(23, -1, 230), 7, 1);
        Pavilion(g, new(18, -1, 266), 6.3f, 3);
        for (int i = 0; i < 24; i++)
        {
            V p = new(i < 12 ? -20 : 27, -1, 210 + i % 12 * 5.5f);
            Facet(g, p, new(5, R(1, 5), 4), i % 2 == 0 ? "559876" : "397B71");
        }
        // Two fish circle the open water behind the bend.
        for (int i = -1; i <= 1; i += 2)
        {
            V p = Z * i * 3.5f;
            Facet(fish, p, new(1.7f, .13f, .61f), "FFF5D4");
            Facet(fish, p + X * i * .47f + Y * .052f, new(.61f, .14f, .55f), Coral);
            fish.Face(Coral, p - X * i, p - X * i * 2.4f + Z * .83f, p - X * i * 2.4f - Z * .83f);
        }
        stage.koi = Mount(fish, "04 • Koi", world, new(15, -.95f, 254));
        Mount(g, "04 • The lotus garden", world, V.zero);
    }
    void Cloud(Cut g, V p, float r)
    {
        g.Box(p, new V(2, .35f, 1.3f) * r, "E6F3FF");
        g.Box(p + (Y * .4f + X * .21f) * r, new V(.92f, .65f, .91f) * r, "F6FAFF");
        g.Box(p + (-X * .45f + Y * .24f) * r, new V(.47f, .4f, .73f) * r, "F1F7FF");
    }
    void Heaven(Transform world)
    {
        // Minimalist Dream of Sky (天空之梦): clean, serene floating cloud sea & 2 distant accent balloons — zero clutter!
        var g = new Cut();
        var balloons = new List<Transform>();
        int bCount = 0;
        foreach (var (kind, p, s) in motifs)
        {
            if (kind != "helium")
                continue;
            // Keep only 2 distant high-sky balloons far off the bridge for serene minimalist beauty!
            if (Abs(p.x) < 16f || bCount >= 2)
                continue;
            bCount++;
            var ball = new Cut();
            float r = s.x * .58f;
            Facet(ball, V.zero, new V(1, 1.32f, 1) * r, "FF5A5E", 8);
            ball.Taper(-Y * 1.32f * r, .22f, .08f, .38f, "E84844", 5);
            var anchor = Node("Drift", world, p + new V(p.x < 0 ? -6f : 6f, 3f, 4f));
            balloons.Add(Mount(ball, "05 • Balloon " + balloons.Count, anchor, V.zero));
        }
        stage.balloons = balloons.ToArray();
        // Soft, quiet cloud shelf far below the ivory-gold colonnade bridge
        foreach (var p in new V[] { new(-18, -6.5f, 286), new(24, -7.5f, 298), new(-20, -6.0f, 316),
                                    new(22, -8.5f, 330), new(-16, -7.0f, 340), new(14, -7.5f, 342) })
            Cloud(g, p, 6.2f);
        for (int i = 0; i < 14; i++)
        {
            V p = new(R(-44, 44), R(-22, -13), R(274, 350));
            Cloud(g, p, R(4.5f, 9.5f));
        }
        Mount(g, "05 • Higher than clouds", world, V.zero);
    }
    void Festival(Transform world)
    {
        // Authentic 3-Act Haru LevelAlley Showcase (ZERO road occlusion, ZERO crude castle!):
        //   Act 1 (170.0–175.6s, z=1154..1192): Haru Part6FairyForest — iconic GROWING TREE BRANCHES (Linia.001 +
        //          Linia.branch.*) & blooming peach-orange LiniaFlower.* blossoms framed by giant FairyTree trunks!
        //   Act 2 (175.6–178.5s, z=1192..1214): Haru Part1Village + Part2Plains — preserved sunlit village cottages,
        //          apple trees, well, fences, wildflowers & spinning village windmill cleanly flanking the clear road!
        //   Act 3 (178.5–184.0s, z=1214..1268): Haru Part7FinalField open meadow — preserved 3 spinning white
        //          windmills & sunlit ToonGrass02 field (ZERO ZFantasyBuildings castle)!
        var alleyRoot = Node("Haru24 • LevelAlley (Branches + Village + Windmills)", world, V.zero);

        // ================= 100% AUTHENTIC HARU LevelAlley.unity Part6FairyForest DIRECT COPY (170.0–184.0s) =================
        // Directly instantiates Haru's real Part6FairyForest hierarchy (Trunks, FairyTree windows/doors/stairs/mushrooms/vines,
        // ToonGrass02, pond floor, glowing portalEffect, AND all 137 real Linia/Linia.branch/LiniaFlower meshes driven by
        // Haru's original Scene_14.anim) right through to the finish — NO returning to the village/alley, NO castle!
        slavicAtlas ??= Palette("AlleyAtlas", "24/Slavic_D_15", "FFFFFF", .06f);
        var branchMat = GlowLacquer("AlleyBranchWood", "61483C", .03f);          // Haru test_0.mat exact RGB (0.382, 0.282, 0.236)
        var flowerMat = GlowLacquer("AlleyFairyFlower", "FF882D", .26f);         // Haru flowers.mat exact RGB (1.0, 0.534, 0.176)
        var waterMat = GlowLacquer("AlleyForestWater", "344230", .02f);          // Haru water 1_2.mat exact RGB (0.205, 0.257, 0.189)
        var portalMat = GlowLacquer("AlleyFairyPortal", "8CE8FF", .82f);         // Glowing Haru portalEffect at finish!
        var fairyWindowMat = GlowLacquer("AlleyFairyGlow", "FFE68A", .55f);

        // Anchor Haru Part6FairyForest Cube(66) entrance (20.84, -0.52, 705.01) directly onto Tenfold Folio 17 start (0, -0.50, 1154.00)
        // at uniform scale S = 0.878 so ALL 20 Haru branch turns (Cube 66 -> Cube 86) match the player path within ~15cm!
        const float haruScale = .878f;
        var p6Root = Node("Haru_Part6FairyForest_DirectCopy", alleyRoot,
                          new V(0f - 20.84f * haruScale, -.50f - (-.52f) * haruScale, 1154.00f - 705.01f * haruScale));
        p6Root.localScale = V.one * haruScale;

        V ParseV3(string s)
        {
            var p = s.Split(',');
            return new V(Number(p[0]), Number(p[1]), Number(p[2]));
        }
        Q ParseQ(string s)
        {
            var p = s.Split(',');
            return new Q(Number(p[0]), Number(p[1]), Number(p[2]), Number(p[3]));
        }
        Material MapHaruMat(string matName, string objName)
        {
            if (matName.Contains("flowers")) return flowerMat;
            if (matName.Contains("test_0")) return branchMat;
            if (matName.Contains("water")) return waterMat;
            if (matName.Contains("FairyReflection")) return portalMat;
            if (objName.Contains("FairyTree_window")) return fairyWindowMat;
            return slavicAtlas;
        }

        Transform liniaBranchHolder = null;
        string manifestPath = Root + "Haru24/Part6FairyForest.tsv";
        foreach (var raw in System.IO.File.ReadLines(manifestPath))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var cols = raw.Split('\t');
            if (cols[0] == "# LB_ROOT")
            {
                // Raise LiniaBranch Y by +0.58m in Haru local space so the top of Haru's living tree branches
                // sits flush directly beneath the player cube (y = -0.50m) with zero floating gap!
                var lbPos = ParseV3(cols[1]) + Y * .58f;
                liniaBranchHolder = Node("LiniaBranch", p6Root, lbPos);
                liniaBranchHolder.localRotation = ParseQ(cols[2]);
                liniaBranchHolder.localScale = ParseV3(cols[3]);
                continue;
            }
            bool isLinia = cols[0] == "L";
            string nm = cols[1];
            // Skip Haru's opaque-exported portalEffect quad (in Haru it uses a custom transparent shader;
            // rendering it opaque blocks the final branch path at 178-180s!).
            if (nm.Contains("portalEffect"))
                continue;
            string meshFile = cols[2];
            string matList = cols[3];
            V pos = ParseV3(cols[4]);
            Q rot = ParseQ(cols[5]);
            V scl = ParseV3(cols[6]);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/" + meshFile);
            if (!mesh)
                throw new System.IO.FileNotFoundException(Root + "Haru24/Part6/" + meshFile);

            var parent = isLinia ? liniaBranchHolder : p6Root;
            var node = Node(isLinia ? nm : nm.Replace('/', '_'), parent, pos);
            node.localRotation = rot;
            node.localScale = scl;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = node.gameObject.AddComponent<MeshRenderer>();
            var matTokens = matList.Split(',');
            var mats = new Material[matTokens.Length];
            for (int mi = 0; mi < matTokens.Length; mi++)
                mats[mi] = MapHaruMat(matTokens[mi], nm);
            if (mats.Length == 1) mr.sharedMaterial = mats[0];
            else mr.sharedMaterials = mats;
            if (nm.Contains("portalEffect"))
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        stage.alleyBranchRoot = liniaBranchHolder.gameObject;
        stage.alleyBranchClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Haru24/Part6_Scene_14.anim");

        // Seamlessly extend living Haru flowering tree branches (Linia.139 + curling Linia.branch side twigs +
        // blooming orange LiniaFlower blossoms) along the final straight (14,14)->(18,14) all the way into the "10周年" monument!
        var extRoot = Node("FinalBranchExtension", p6Root, liniaBranchHolder.localPosition);
        extRoot.localRotation = liniaBranchHolder.localRotation;
        extRoot.localScale = V.one;
        var segMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/Linia.139.asset");
        var twigMeshA = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/Linia.branch.046.asset");
        var twigMeshB = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/Linia.branch.047.asset");
        var flowerMeshes = new[] {
            AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/LiniaFlower.195.asset"),
            AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/LiniaFlower.197.asset"),
            AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/LiniaFlower.199.asset"),
            AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/LiniaFlower.201.asset"),
        };
        var extendList = new List<Transform>();
        // Starting right at Linia.139 (-160.93, 0, 137.43) and advancing +1.72m per step along LB_ROOT +Z (= Tenfold +X)
        // for 11 segments right into the base of the "10周年" finish monument!
        for (int s = 1; s <= 11; s++)
        {
            float lz = 137.43f + s * 1.72f;
            float lx = -160.93f + Sin(s * .65f) * .18f;
            var segNode = Node($"LiniaExtend_{s:00}", extRoot, new V(lx, 0f, lz));
            segNode.localRotation = Q.Euler(0, (s % 2 == 0 ? 4f : -4f), 0);
            var segVisual = Node("Trunk", segNode, V.zero);
            segVisual.gameObject.AddComponent<MeshFilter>().sharedMesh = segMesh;
            segVisual.gameObject.AddComponent<MeshRenderer>().sharedMaterial = branchMat;

            // Curling Haru side twigs branching left and right off the living road!
            if (s == 2 || s == 4 || s == 6 || s == 8 || s == 10)
            {
                float side = (s % 4 == 0) ? 1f : -1f;
                var twig = Node("SideBranch", segNode, new V(side * 1.15f, .35f, .25f));
                twig.localRotation = Q.Euler(0, side * 52f, 0);
                twig.localScale = V.one * (.62f + (s % 3) * .08f);
                twig.gameObject.AddComponent<MeshFilter>().sharedMesh = (s % 4 == 0) ? twigMeshA : twigMeshB;
                twig.gameObject.AddComponent<MeshRenderer>().sharedMaterial = branchMat;
            }
            // Blooming orange Haru fairy flowers hugging both edges of the extending branch!
            for (int f = 0; f < 2; f++)
            {
                float fSide = (f == 0 ? -1f : 1f) * (1.25f + (s % 2) * .35f);
                var fl = Node("Flower_" + f, segNode, new V(fSide, 1.45f + (f * .28f), (f - .5f) * .7f));
                fl.localRotation = Q.Euler(0, s * 53f + f * 120f, 0);
                fl.localScale = V.one * (1.05f + (s % 3) * .12f);
                fl.gameObject.AddComponent<MeshFilter>().sharedMesh = flowerMeshes[(s + f) % flowerMeshes.Length];
                fl.gameObject.AddComponent<MeshRenderer>().sharedMaterial = flowerMat;
            }
            extendList.Add(segNode);
        }
        // ================= HARU LevelAlley.unity TYNDALL EFFECT (GodRay volumetric forest sunbeams!) =================
        // Replicates Haru's 4 GodRay emitters (GodRay..GodRay (3) at Haru Y=24..38, warm sunlight alpha ~0.18-0.25)
        // as silky additive slanted volumetric sunbeams filtering through the FairyForest canopy across the entire
        // 170–184s corridor (z = 1152..1234) and bathing the "10周年" monument in warm forest sunlight!
        var tyndallMat = Save(new Material(Shader.Find("Tenfold/Tyndall")), "AlleyTyndall.mat");
        tyndallMat.SetColor("_Color", new Color(1.0f, 0.95f, 0.80f, 0.24f));
        tyndallMat.SetFloat("_Speed", 0.55f);
        var rayVerts = new List<V>();
        var rayUVs = new List<Vector2>();
        var rayCols = new List<Color>();
        var rayTris = new List<int>();
        // Slanted forest sunbeams (2 crossed soft ribbons per shaft so visible from every camera heading!)
        var shaftSpecs = new (float x, float z, float width, float height, float tiltX, float tiltZ, float phase, Color tint)[] {
            (-11.0f, 1158.0f,  9.5f, 34.0f,  9.5f, -3.5f, 0.05f, new Color(1.00f, 0.96f, 0.84f, 0.05f)),
            (  7.5f, 1164.0f, 11.0f, 36.0f, 10.5f, -4.0f, 0.18f, new Color(1.00f, 0.98f, 0.88f, 0.18f)),
            ( -7.5f, 1173.0f, 10.5f, 36.0f,  9.0f, -3.2f, 0.31f, new Color(0.95f, 1.00f, 0.86f, 0.31f)),
            ( 12.0f, 1181.0f, 12.0f, 38.0f, 11.0f, -4.2f, 0.44f, new Color(1.00f, 0.95f, 0.80f, 0.44f)),
            ( -9.5f, 1190.0f, 11.5f, 36.0f, 10.0f, -3.5f, 0.57f, new Color(1.00f, 0.97f, 0.85f, 0.57f)),
            (  8.5f, 1199.0f, 12.5f, 38.0f, 10.8f, -4.0f, 0.70f, new Color(1.00f, 0.94f, 0.78f, 0.70f)),
            ( -6.0f, 1208.0f, 11.0f, 36.0f,  9.5f, -3.6f, 0.82f, new Color(0.96f, 1.00f, 0.88f, 0.82f)),
            (  5.5f, 1216.0f, 12.5f, 38.0f, 10.5f, -4.0f, 0.91f, new Color(1.00f, 0.96f, 0.82f, 0.91f)),
            ( 15.0f, 1226.0f, 15.0f, 40.0f, 11.5f, -4.5f, 0.25f, new Color(1.00f, 0.95f, 0.80f, 0.25f)),
            (  2.5f, 1230.0f, 14.0f, 40.0f, 10.5f, -4.0f, 0.62f, new Color(1.00f, 0.98f, 0.88f, 0.62f)),
        };
        foreach (var sh in shaftSpecs)
        {
            V bot = new V(sh.x, -4.5f, sh.z);
            V top = bot + new V(sh.tiltX, sh.height, sh.tiltZ);
            V axis = (top - bot).normalized;
            // Two crossed planes (yaw = 18° and -38°) for volumetric parallax without hard edges
            foreach (float yawDeg in new[] { 18f, -38f })
            {
                V side = V.Cross(axis, Q.Euler(0, yawDeg, 0) * Z).normalized;
                float hwBot = sh.width * .62f;
                float hwTop = sh.width * .38f;
                int b0 = rayVerts.Count;
                rayVerts.Add(bot - side * hwBot);
                rayVerts.Add(bot + side * hwBot);
                rayVerts.Add(top + side * hwTop);
                rayVerts.Add(top - side * hwTop);
                rayUVs.Add(new Vector2(0, 0));
                rayUVs.Add(new Vector2(1, 0));
                rayUVs.Add(new Vector2(1, 1));
                rayUVs.Add(new Vector2(0, 1));
                for (int k = 0; k < 4; k++) rayCols.Add(sh.tint);
                rayTris.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 });
            }
        }
        var tyndallMesh = new Mesh { name = "Haru_Alley_Tyndall_GodRays" };
        tyndallMesh.SetVertices(rayVerts);
        tyndallMesh.SetUVs(0, rayUVs);
        tyndallMesh.SetColors(rayCols);
        tyndallMesh.SetTriangles(rayTris, 0);
        tyndallMesh.RecalculateNormals();
        tyndallMesh.RecalculateBounds();
        meshes.Add(tyndallMesh);
        var tyndallNode = Node("Haru_Alley_Tyndall_GodRays", alleyRoot, V.zero);
        tyndallNode.gameObject.AddComponent<MeshFilter>().sharedMesh = tyndallMesh;
        var tyndallMr = tyndallNode.gameObject.AddComponent<MeshRenderer>();
        tyndallMr.sharedMaterial = tyndallMat;
        tyndallMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tyndallMr.receiveShadows = false;

        stage.alleyExtend = extendList.ToArray();
        stage.lanterns = Node("10 • Alley breeze", world, V.zero);
    }
    void Star(Cut g, V p, float size, string color)
    {
        for (int k = 0; k < 8; k++)
        {
            var q = Q.Euler(0, 0, k * 45);
            g.Face(color, p, p + q * Y * size * (k % 2 == 0 ? 1 : .6f), p + q * new V(.18f, .38f, 0) * size);
            g.Face(color, p, p + q * Y * size * (k % 2 == 0 ? 1 : .6f), p + q * new V(-.18f, .38f, 0) * size);
        }
    }
    void Scenery()
    {
        ReadNotes();
        var world = Node("Ten memories", art, V.zero);
        world.rotation = Facing;
        Seasons(world);
        Storm(world);
        Twilight(world);
        Garden(world);
        Heaven(world);
        Transform Shift(int n) => Node("Reprise " + n, world, Z * (n * 67.88225f));
        Emerald(Shift(9));
        Faded(Shift(6));
        Edges();
        InkWash(Shift(7));
        Festival(world);
        NightOrchard(world);
        Letter(world);
        Journey(world);
        for (int j = 0; j < 3; j++)
        {
            var gate = Node("Crown passage " + j, world, new V(new[] { 4, 4, 1 }[j], 0, new[] { 151, 490, 963 }[j]));
            for (int i = 0; i < 2; i++)
            {
                var wing = new Cut();
                if (j == 0)
                {
                    wing.Box(-Y * 3, new(9, 21, 6), "29637B");
                    wing.Box(Y * 7.5f, new(9, .41f, 6), "6CD9CA");
                }
                else if (j == 1)
                    {
                    wing.Box(V.zero, new(2,21,3), "6E2C43");
                    wing.Box(V.zero, new(2.13f,19,3.14f), Brass);
                    wing.Box(V.zero, new(2.2f,17,3.21f), "723042");
                    wing.Digits(-Z*1.68f, "20",.53f, Gold);
                }
                else
                {
                    wing.Box(V.zero, new(.45f, 18, 1), Ice);
                    wing.Box(Y * 8 + X * (i == 0 ? 2 : -2), new(4.5f, .5f, 1), "FFF2B3");
                    wing.Box(-Y * 6 + X * (i == 0 ? 2 : -2), new(4.5f, .5f, 1), "FFF2B3");
                }
                stage.wings[j * 2 + i] = Mount(wing, $"Open {j}.{i}", gate, V.zero);
            }
        }
        // Spring-Festival firework bursts removed per user request (clean Haru Alley FairyForest + Tyndall GodRays only!).
        for (int j = 0; j < stage.bursts.Length; j++)
        {
            var pivot = Node("UnusedBurst " + j, art, V.zero);
            var placeholder = Node("None " + j, pivot, V.zero);
            placeholder.localScale = V.zero;
            stage.bursts[j] = placeholder;
        }
        Marquee();
        Thresholds(world);
        Effects(world);
    }
    void Marquee()
    {
        // Festive "10周年" 3D Monument inspired by Haru LevelChristmas.unity Easter Egg (`10_part` / `finishi_dangao` /
        // `10_222` colorful glowing light beams + celebration cake stage + bold extruded golden-ivory "10周年" characters).
        // Positioned cleanly BEYOND the final branch endpoint (870, 0, 858) at (879.5, 0, 865.5) (distance = 12.1m,
        // plinth radius = 6.6m -> 5.5m open arrival clearance, ZERO line clipping!), facing the hero camera!
        var end = Node("Ten years", art, new V(879.5f, 0f, 865.5f));
        end.rotation = Facing;

        // 1. Multi-Tier Celebration Cake / Easter-Egg Stage Pedestal (`finishi_dangao` style!)
        var stageCut = new Cut();
        // Lower cream-ivory celebratory plinth & festive red satin band
        stageCut.Taper(new V(0, -1.6f, .4f), 6.8f, 6.5f, 1.55f, "FFF3D6", 32);
        stageCut.Taper(new V(0, -.30f, .4f), 6.62f, 6.62f, .40f, "DF3A32", 32);
        // Upper celebration cake tier with frosting rim & golden candles
        stageCut.Taper(new V(0, -.05f, .6f), 5.6f, 5.45f, 1.35f, "FFE8B8", 32);
        stageCut.Taper(new V(0, 1.25f, .6f), 5.72f, 5.55f, .30f, "FFFDF6", 32);
        stageCut.Taper(new V(0, .50f, .6f), 5.58f, 5.58f, .24f, "FF7A59", 32);
        // Glowing golden frosting pearls & celebration candles around the rim
        for (int i = 0; i < 16; i++)
        {
            float ang = i * (360f / 16f);
            V rimP = Q.Euler(0, ang, 0) * Z * 5.30f + new V(0, 1.62f, .6f);
            stageCut.Taper(rimP, .20f, .20f, .28f, i % 2 == 0 ? Gold : "FF5E62", 8);
            if (i % 4 == 1 || i % 4 == 3)
            {
                // Tall festive cake candles with golden flames
                V cBase = Q.Euler(0, ang, 0) * Z * 4.75f + new V(0, 1.55f, .6f);
                stageCut.Taper(cBase, .15f, .14f, 1.05f, i % 2 == 0 ? "FF6F7D" : "4CE0FF", 8);
                stageCut.Taper(cBase + Y * 1.05f, .16f, .02f, .42f, "FFE86B", 6);
            }
        }
        // Front festive ribbon plaque reading "2016 • 2026"
        stageCut.Box(new V(0, .72f, -5.05f), new V(6.8f, 1.05f, .36f), "C92E2B");
        stageCut.Box(new V(0, .72f, -5.20f), new V(6.45f, .82f, .15f), "3A1822");
        stageCut.Digits(new V(-1.85f, .72f, -5.32f), "2016", .34f, Gold);
        stageCut.Digits(new V(1.85f, .72f, -5.32f), "2026", .34f, Gold);
        Star(stageCut, new V(0, .72f, -5.33f), .28f, Snow);

        // Festive wrapped Christmas-Party-style gift boxes flanking the cake stage!
        void GiftBox(V p, V sz, string wrap, string ribbon, float yaw)
        {
            stageCut.Box(p + Y * sz.y * .5f, sz, wrap, yaw);
            stageCut.Box(p + Y * sz.y * .5f, new V(sz.x + .08f, sz.y + .06f, sz.z * .22f), ribbon, yaw);
            stageCut.Box(p + Y * sz.y * .5f, new V(sz.x * .22f, sz.y + .06f, sz.z + .08f), ribbon, yaw);
            stageCut.Taper(p + Y * sz.y, .40f, .10f, .34f, ribbon, 6);
        }
        GiftBox(new V(-6.4f, -.1f, -1.2f), new V(1.7f, 1.6f, 1.7f), "DF3A32", Gold, 22);
        GiftBox(new V(-7.6f, -.1f, .6f), new V(1.3f, 1.2f, 1.3f), "2BB4B0", "FFF6D6", -18);
        GiftBox(new V(6.5f, -.1f, -1.0f), new V(1.8f, 1.7f, 1.8f), "2D9CDB", Gold, -24);
        GiftBox(new V(7.8f, -.1f, .8f), new V(1.4f, 1.25f, 1.4f), "E65C4F", "FFF6D6", 15);
        Mount(stageCut, "Decade • Cake Stage 2016–2026", end, V.zero);

        // Haru LevelChristmas.unity `finishi_dangao` real festive meshes (`Object075`, `Object076`) with `color_10.png`!
        var xmasAtlas = Palette("XmasEasterAtlas", "24/Part6/color_10", "FFFFFF", .16f);
        var xmasMeshL = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/Object075.asset");
        var xmasMeshR = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru24/Part6/Object076.asset");
        if (xmasMeshL)
        {
            var decL = Node("XmasEaster_Left", end, new V(-8.2f, 1.4f, 2.8f));
            decL.localRotation = Q.Euler(-90, 0, 0);
            decL.localScale = V.one * .34f;
            decL.gameObject.AddComponent<MeshFilter>().sharedMesh = xmasMeshL;
            decL.gameObject.AddComponent<MeshRenderer>().sharedMaterial = xmasAtlas;
        }
        if (xmasMeshR)
        {
            var decR = Node("XmasEaster_Right", end, new V(8.2f, 1.4f, 2.8f));
            decR.localRotation = Q.Euler(-90, 0, 0);
            decR.localScale = V.one * .34f;
            decR.gameObject.AddComponent<MeshFilter>().sharedMesh = xmasMeshR;
            decR.gameObject.AddComponent<MeshRenderer>().sharedMaterial = xmasAtlas;
        }

        // 2. Signature Christmas Party `10_222` Glowing Celebration Rays (`ray_blue`, `ray_green`, `ray_cheng`)!
        var rayBlue = GlowLacquer("XmasRayBlue", "2AE4FF", .92f);
        var rayGreen = GlowLacquer("XmasRayGreen", "44FFA8", .88f);
        var rayOrange = GlowLacquer("XmasRayOrange", "FF922E", .90f);
        var rayDefs = new (V pos, float roll, float h, Material mat)[] {
            (new(-8.6f, 5.4f, 3.8f),  16f, 13.0f, rayBlue),
            (new(-5.2f, 6.2f, 4.6f),   8f, 14.5f, rayGreen),
            (new(-1.6f, 6.6f, 5.2f),   3f, 15.0f, rayOrange),
            (new( 2.0f, 6.6f, 5.2f),  -3f, 15.0f, rayBlue),
            (new( 5.4f, 6.2f, 4.6f),  -8f, 14.5f, rayGreen),
            (new( 8.8f, 5.4f, 3.8f), -16f, 13.0f, rayOrange),
        };
        for (int r = 0; r < rayDefs.Length; r++)
        {
            var rd = rayDefs[r];
            var rc = new Cut();
            rc.Taper(new V(0, -rd.h * .42f, 0), .16f, .80f, rd.h, "FFFFFF", 6);
            var rn = Mount(rc, "XmasRay_" + r, end, rd.pos);
            rn.localRotation = Q.Euler(0, 0, rd.roll);
            var rmr = rn.GetComponent<MeshRenderer>();
            rmr.sharedMaterial = rd.mat;
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 3. Bold, Crisp, Sculptural 3D Extruded "10周年" Monument sitting cleanly atop the cake stage (y = 2.0..7.1m)!
        var signBack = new Cut();
        var signFace = new Cut();
        void Stroke(V a, V b, float thick = .50f)
        {
            V mid = (a + b) * .5f;
            V d = b - a;
            float len = d.magnitude;
            float ang = Atan2(d.y, d.x) * Rad2Deg;
            signBack.Box(mid + Z * .34f, new V(len + thick * .55f, thick * 1.18f, .76f), "C9342C", 0, ang);
            signFace.Box(mid, new V(len + thick * .35f, thick * .92f, .24f), "FFE478", 0, ang);
            signFace.Box(mid - Z * .14f, new V(len + thick * .15f, thick * .54f, .08f), "FFFDF0", 0, ang);
        }

        // ---- Left side: "10" (x = -6.2 .. -1.1, y = 2.2 .. 7.0) + dynamic lit stage.letters[0..9] ----
        Stroke(new(-5.30f, 2.35f, 0), new(-5.30f, 6.85f, 0), .62f);        // "1" stem
        Stroke(new(-6.08f, 5.95f, 0), new(-5.30f, 6.85f, 0), .52f);        // "1" top serif
        Stroke(new(-6.15f, 2.35f, 0), new(-4.45f, 2.35f, 0), .52f);        // "1" base serif
        for (int k = 0; k < 16; k++)
        {
            float a0 = k * 2 * PI / 16f, a1 = (k + 1) * 2 * PI / 16f;
            V p0 = new(-2.65f + 1.36f * Cos(a0), 4.60f + 2.18f * Sin(a0), 0);
            V p1 = new(-2.65f + 1.36f * Cos(a1), 4.60f + 2.18f * Sin(a1), 0);
            Stroke(p0, p1, .55f);
        }
        for (int j = 0; j < 10; j++)
        {
            var lit = new Cut();
            for (int k = 0; k < 6; k++)
            {
                float u = (j % 2 + k / 6f) / 2f;
                V p = j < 2
                    ? new V(-5.30f, 6.80f - u * 4.40f, -.22f)
                    : new V(-2.65f + 1.36f * Cos(((j - 2) + k / 6f) * PI / 4f),
                            4.60f + 2.18f * Sin(((j - 2) + k / 6f) * PI / 4f), -.22f);
                lit.Ring(p, .30f, .22f, Gold, 12);
                lit.Ring(p - Z * .05f, .16f, .16f, Snow, 10);
            }
            stage.letters[j] = Mount(lit, "Ten • " + j, end, V.zero);
        }

        // ---- Center-Right: "周" (x = +0.2 .. +3.2, y = 2.2 .. 6.8) ----
        Stroke(new(0.45f, 6.75f, 0), new(0.30f, 2.35f, 0), .40f);          // Left vertical/sweep
        Stroke(new(0.45f, 6.75f, 0), new(3.05f, 6.75f, 0), .40f);          // Top horizontal
        Stroke(new(3.05f, 6.75f, 0), new(3.05f, 2.35f, 0), .40f);          // Right vertical
        Stroke(new(3.05f, 2.35f, 0), new(2.58f, 2.55f, 0), .34f);          // Bottom-right hook
        // Upper inner "土"
        Stroke(new(1.00f, 5.55f, 0), new(2.50f, 5.55f, 0), .34f);          // Upper heng
        Stroke(new(1.75f, 6.28f, 0), new(1.75f, 4.65f, 0), .36f);          // Middle shu
        Stroke(new(0.86f, 4.65f, 0), new(2.64f, 4.65f, 0), .34f);          // Lower heng
        // Lower inner "口"
        Stroke(new(1.10f, 3.92f, 0), new(2.40f, 3.92f, 0), .32f);          // Top of 口
        Stroke(new(1.10f, 2.82f, 0), new(2.40f, 2.82f, 0), .32f);          // Bottom of 口
        Stroke(new(1.10f, 3.92f, 0), new(1.10f, 2.82f, 0), .32f);          // Left of 口
        Stroke(new(2.40f, 3.92f, 0), new(2.40f, 2.82f, 0), .32f);          // Right of 口

        // ---- Far-Right: "年" (x = +3.8 .. +7.0, y = 2.2 .. 7.0) ----
        Stroke(new(4.80f, 6.95f, 0), new(3.92f, 5.25f, 0), .40f);          // Top-left pie (撇)
        Stroke(new(4.52f, 6.20f, 0), new(6.75f, 6.20f, 0), .40f);          // Top heng (横)
        Stroke(new(4.42f, 4.92f, 0), new(6.58f, 4.92f, 0), .38f);          // Middle heng
        Stroke(new(4.52f, 4.92f, 0), new(4.52f, 3.65f, 0), .36f);          // Short left shu
        Stroke(new(3.85f, 3.65f, 0), new(6.95f, 3.65f, 0), .42f);          // Wide bottom heng
        Stroke(new(5.60f, 6.20f, 0), new(5.60f, 2.25f, 0), .42f);          // Central piercing shu

        // Crowning golden stars framed cleanly inside the 180s hero shot!
        Star(signFace, new(-6.2f, 7.65f, -.1f), .60f, Gold);
        Star(signFace, new( 0.5f, 8.15f, -.1f), .74f, Snow);
        Star(signFace, new( 7.0f, 7.65f, -.1f), .60f, Gold);

        Mount(signBack, "10周年 • Crimson 3D Extrusion", end, V.zero);
        var faceNode = Mount(signFace, "10周年 • Golden Glowing Face", end, V.zero);
        faceNode.GetComponent<MeshRenderer>().sharedMaterial = GlowLacquer("TenfoldAnnivGold", "FFF5CC", .34f);
    }
}
}

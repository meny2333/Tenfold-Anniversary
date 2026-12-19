using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    const float Span = 67.88225f;
    void Letter(Transform world)
    {
        var post = new Cut();
        post.Taper(-Y * 2, 1.75f, 1.55f, .47f, Brass);
        post.Taper(-Y * 1.53f, 1.45f, 1.45f, 4.45f, Red, 16);
        post.Taper(Y * 2.92f, 1.79f, 1.65f, .34f, Brass, 16);
        post.Taper(Y * 3.26f, 1.6f, .44f, .84f, Coral, 16);
        post.Box(new(0, 1.92f, -1.45f), new(2.24f, .45f, .24f), Ink);
        post.Box(new(0, 1.51f, -1.51f), new(2.4f, .18f, .44f), Gold);
        post.Digits(new(0, .3f, -1.5f), "2016", .34f, Cream);
        Mount(post, "First collection • 2016", world, new(-4.5f, .75f, 7)).localRotation = Q.Euler(0, -12, 0);
        var g = new Cut();
        g.Box(V.zero, new(4.15f, 2.64f, .11f), "E75643");
        g.Box(-Z * .07f, new(3.94f, 2.42f, .05f), Cream);
        g.Face("E8BA87", new(-2, -1.22f, -.12f), new(0, .32f, -.12f), new(2, -1.22f, -.12f));
        g.Face(Brass, new(-2, 1.22f, -.14f), new(0, -.38f, -.14f), new(2, 1.22f, -.14f));
        g.Face(Snow, new(-2, 1.25f, -.16f), new(0, -.24f, -.16f), new(2, 1.25f, -.16f));
        g.Ring(-Z * .19f, .48f, .48f, Red, 12);
        Star(g, -Z * .24f, .32f, Gold);
        stage.mail = Mount(g, "To the player • special delivery", world, V.zero);
        var line = Node("Undelivered", world, Z * 7 * Span);
        var tower = new Cut();
        tower.Box(new(0, -12, 66), new(105, 1, 147), "2F1737");
        foreach (int side in new[] { -1, 1 })
        {
            for (int j = 0; j < 13; j++)
            {
                V p = new(side * R(15, 30), -13, j * 10 + 4);
                float h = R(14, 29);
                tower.Taper(p, 3, 2, h, j < 6 ? "642F48" : "283C6B");
                tower.Taper(p + Y * h, 3.4f, 3.4f, .37f, j < 6 ? Brass : Ice);
                tower.Taper(p + Y * (h + 1), 1.8f, .06f, 6, j < 6 ? "BF5A42" : "608BCE", 4);
            }
            for (int j = 0; j < 3; j++)
            {
                V basePt = new(side * (12 + j * 1.65f), -9, 13 + 30 * j);
                tower.Box(basePt + Y * 9, new(.22f, 31, .22f), Brass);
                for (int i = 0; i < 12; i++)
                    tower.Box(basePt + Y * i * 2.35f, new(.6f, .28f, .5f), Gold);
            }
        }
        Mount(tower, "Clock towers", line, V.zero);
        var wheels = new List<Transform>();
        void Gear(V p, float r, bool frozen, float tilt)
        {
            var a = new Cut();
            string rim = frozen ? "ACEDFE" : "FFC968", baseTone = frozen ? "337EA9" : "B75836";
            a.Ring(Z * .38f, r, r * .19f, baseTone, 60);
            a.Ring(V.zero, r, r * .14f, rim, 60);
            a.Ring(-Z * .05f, r * .96f, .085f, baseTone, 60);
            a.Ring(V.zero, r * .25f, r * .18f, rim, 24);
            for (int i = 0; i < 24; i++)
            {
                Q rot = Q.Euler(0, 0, i * 15);
                a.Box(rot * Y * r * 1.033f, new(r * .13f, r * .125f, .72f), rim, 0, i * 15);
                if (i % 4 == 0)
                    a.Box(rot * Y * r * .55f + Z * .2f, new(r * .085f, r * .73f, .36f), rim, 0, i * 15);
            }
            var hinge = Node("Axle", line, p);
            hinge.localRotation = Q.Euler(tilt, 0, 0);
            wheels.Add(Mount(a, "Wheel " + wheels.Count, hinge, V.zero));
        }
        Gear(new(-9, 1.5f, 20), 7, false, 36);
        Gear(new(-10, 2, 34), 5.65f, false, 36);
        Gear(new(17, 1, 42), 7.9f, false, 62);
        Gear(new(-2, -4, 55), 12, false, 90);
        Gear(new(-12, 2, 71), 8, true, 53);
        Gear(new(8, -5, 84), 11, true, 90);
        Gear(new(15.6f, 2, 99), 7, true, 35);
        Gear(new(-9, 2, 111), 6, true, 27);
        Gear(new(-12.5f, 3, 134), 8, true, 22);
        Gear(new(14, 2, 139), 6, true, 28);
        stage.gears = wheels.ToArray();
        var dial = new Cut();
        dial.Ring(Z * .3f, 6.4f, 6.4f, "182348", 60);
        dial.Ring(V.zero, 6.3f, .19f, Gold, 60);
        dial.Ring(-Z * .05f, 4.6f, .045f, Ice, 60);
        for (int j = 0; j < 60; j++)
        {
            var rot = Q.Euler(0, 0, 6 * j);
            dial.Box(rot * Y * 5.51f, new(.12f, j % 5 == 0 ? .95f : .33f, .09f), j % 5 == 0 ? Gold : Ice, 0, 6 * j);
        }
        dial.Digits(-Y * 2 - Z * .1f, "2020", .68f, Cream);
        dial.Ring(-Z * .22f, .46f, .46f, Coral);
        dial.Box(new(-1.04f, 1.04f, -.08f), new(.25f, 3, .1f), Brass, 0, 45);
        var clock = Mount(dial, "The last tick", line, new(-9, 1.65f, 110.6f));
        clock.localRotation = Q.Euler(27, 0, 0);
        var hand = new Cut();
        hand.Box(Y * 2.48f, new(.18f, 5.22f, .11f), Snow);
        stage.clockHand = Mount(hand, "Hold until November", clock, -Z * .19f);
        var splinters = new List<Transform>();
        foreach (int side in new[] { -1, 1 })
            for (int j = 0; j < 11; j++)
            {
                var shard = new Cut();
                V tip = new(R(-2, 2), R(5, 14), R(-1, 1));
                for (int k = 0; k < 5; k++)
                    shard.Face(new[] { "ACF8FF", "5BA6E4", "D6F9FF", "7ED9ED", "65B5F2" }[k],
                               Q.Euler(0, k * 72, 0) * Z * 2, Q.Euler(0, k * 72 + 72, 0) * Z * 2, tip);
                var socket = Node("Ice seal", line, new((side < 0 ? -7 : 9) + side * R(0, 9), -3, 125 + j * 1.42f));
                splinters.Add(Mount(shard, "Fracture " + splinters.Count, socket, V.zero));
            }
        stage.ice = splinters.ToArray();
    }
    void Bear(Cut g, V p, float r)
    {
        void Puff(float x, float y, float z, float w, float h, float d, string shade = Snow) =>
            Facet(g, p + new V(x, y, z) * r, new V(w, h, d) * r, shade, 10);
        Puff(0, 1.21f, 0, .92f, 1.37f, .9f);
        Puff(0, 2.5f, -.11f, 1.04f, .93f, .95f);
        Puff(0, 2.32f, -.91f, .52f, .42f, .32f, "FFF0D4");
        Puff(0, 2.46f, -1.22f, .18f, .125f, .14f, Ink);
        foreach (int s in new[] { -1, 1 })
        {
            Puff(s * .36f, 2.66f, -.97f, .09f, .11f, .09f, Night);
            Puff(s * .71f, 3.07f, -.1f, .34f, .35f, .32f);
            Puff(s * .73f, 3.11f, -.31f, .19f, .19f, .13f, "FFCEAD");
            Puff(s * .51f, .41f, -.56f, .41f, .51f, .51f);
            Puff(s * .81f, 1.37f, -.35f, .31f, .66f, .31f);
        }
        g.Taper(p + Y * 1.76f * r, .92f * r, .94f * r, .23f * r, Coral, 12);
        g.Box(p + new V(.47f, 1.55f, -.79f) * r, new V(.29f, .74f, .13f) * r, Red, 0, 12);
    }
    void Daisy(Cut g, V p, float r)
    {
        for (int k = 0; k < 9; k++)
        {
            V d = Q.Euler(0, 40 * k, 0) * Z * r, w = V.Cross(Y, d) * .2f;
            g.Quad(Snow, p, p + d * .69f - w + Y * .12f, p + d + Y * .21f, p + d * .72f + w + Y * .12f);
        }
        g.Taper(p + Y * .05f, .3f * r, .22f * r, .22f, "FFB923");
    }
    void Journey(Transform world)
    {
        var shore = Node("The Journey • 2023.11.16", world, Z * Span * 9);
        var g = new Cut();
        for (int i = 0; i < 44; i++)
        {
            V p = new(i % 2 == 0 ? R(-34, -10) : R(23, 43), -5.5f, R(1, 117));
            float r = R(2, 7);
            float h = R(2, 6);
            g.Taper(p, r, r * .92f, h, "4EACDA", 6);
            g.Taper(p + Y * h, r * .92f, r * .85f, 1, Snow, 6);
        }
        g.Taper(new(3, -5, 34), 5.3f, 5, 4.25f, Ice);
        g.Taper(new(3, -.75f, 34), 5, 5.3f, .41f, Snow);
        Bear(g, new(2, -.38f, 34), 1.9f);
        Bear(g, new(5.4f, -.36f, 32), 1);
        g.Box(new(0, -2.1f, 68), new(112, 1.2f, 142), "8CD9F2");
        for (int i = 0; i < 65; i++)
        {
            V p = new(R(-22, 29), -1.35f, R(0, 130));
            g.Box(p, new(R(.61f, 4), .2f, R(.42f, 1.52f)), i % 2 == 0 ? Ice : "F5FFFF", R(-60, 60));
        }
        Mount(g, "Mother and cub", shore, V.zero);
        var ship = new Cut();
        foreach (int side in new[] { -1, 1 })
        {
            V a = new(-8, 1, 0), b = new(-3, 1, side * 2.36f), c = new(4, 1, side * 2.31f), d = new(9, 2, 0);
            V center = new(0, -1.8f, 0);
            foreach (var pair in new[] { (a, b), (b, c), (c, d) })
            {
                var (u, v) = pair;
                V low = V.Lerp(u, center, .78f), end = V.Lerp(v, center, .78f);
                ship.Quad(side == 1 ? "854033" : "AA4D34", u, v, end, low);
                ship.Quad("F6C46E", u, v, v - Y * .24f, u - Y * .24f);
                ship.Face("F0C78A", Y, u, v);
                Twig(ship, u, Y * 11, .051f, Ink);
            }
        }
        ship.Taper(Y, .19f, .1f, 11.6f, Bark);
        ship.Face(Red, new(0, 12.6f, 0), new(3, 12, 0), new(0, 11.4f, 0));
        ship.Face("FFF9EB", new(.46f, 11, 0), new(7.4f, 2.45f, 0), new(.46f, 2.45f, 0));
        ship.Face("FFF1CF", new(-.4f, 11.9f, 0), new(-6.4f, 2.8f, 0), new(-.4f, 2.8f, 0));
        ship.Face("FFFFFF", new(.43f, 10.5f, -.05f), new(4, 6.23f, -.84f), new(.43f, 2.42f, -.05f));
        ship.Quad(Coral, new(-6.4f, 2.81f, -.1f), new(-6.04f, 3.4f, -.1f), new(-.4f, 3.4f, -.1f),
                  new(-.4f, 2.81f, -.1f));
        ship.Ring(new(-2.13f, 5.6f, -.15f), 1, .17f, Gold);
        Star(ship, new(-2.13f, 5.6f, -.22f), .72f, Red);
        for (int i = 0; i < 14; i++)
            ship.Box(new((i % 2 == 0 ? 1 : -1) * R(5, 11), -.33f, R(-2, 2)), new(R(.5f, 4), .06f, .23f), Snow, 12);
        stage.ship = Mount(ship, "The white sail", shore, V.zero);
        var sands = new Cut();
        sands.Box(new(0, -2.4f, 168), new(105, 1.4f, 75), "E98446");
        for (int j = 0; j < 31; j++)
        {
            V p = new(j % 2 == 0 ? R(-42, -13) : R(20, 37), -7, R(133, 204));
            float r = R(4, 8), h = R(8, 26);
            sands.Taper(p, r, r * .75f, h, "C95539", 6);
            sands.Taper(p + Y * (h * .78f), r * .81f, r * .81f, h * .06f, "FD9C49", 6);
            sands.Taper(p + Y * h, r * .78f, r * .6f, 1.6f, "FFB663", 6);
        }
        foreach (var p in new V[] { new(-8, -6.6f, 141), new(15, -6.6f, 158), new(-7, -6.6f, 167), new(16, -6.6f, 182),
                                    new(-10, -6.6f, 191) })
        {
            sands.Taper(p, 5, 4.6f, 6, "EF9949", 6);
            sands.Taper(p + Y * 6, 4.6f, 4.2f, .44f, "FFCA6B", 6);
            var q = p + Y * 6.3f;
            sands.Taper(q, .72f, .62f, 5.1f, "4C934D");
            Facet(sands, q + Y * 5.13f, V.one * .64f, "79C555");
            foreach (int side in new[] { -1, 1 })
            {
                var b = q + X * side * 1.43f + Y * (1.69f + side * .54f);
                Twig(sands, b, b - X * side * 1.43f, .43f, "408852");
                sands.Taper(b, .44f, .38f, 1.55f, "5BAC55");
                Facet(sands, b + Y * 1.55f, V.one * .42f, "72C657");
            }
        }
        for (int s = -1; s <= 1; s += 2)
        {
            V p = new(-11 + s * 5, -7, 178);
            sands.Taper(p, 3.31f, 2.1f, 15, "BD593F", 5);
            sands.Taper(p + Y * 15, 2.41f, 2, 1, "FF9E57", 5);
            Twig(sands, p + Y * 13, p + Y * 16 - X * 5 * s, 2.1f, "D6643D");
        }
        Bear(sands, new(13, -.21f, 184), 1.4f);
        Twig(sands, new(12, 2, 184), new(10, 7, 184), .047f, Red);
        Facet(sands, new(10, 8, 184), new(1.31f, 1.72f, 1.25f), Coral, 10);
        foreach (var p in new V[] { new(11, -7, 132), new(20, -7, 134), new(-8, -7, 135), new(-18, -7, 138),
                                    new(-28, -7, 130) })
        {
            sands.Taper(p, 7, 6, 5.4f, "D36837", 7);
            sands.Taper(p + Y * 5.4f, 6, 4.7f, .67f, "FFB661", 7);
            sands.Taper(p + X * 3, 4.2f, 2.21f, 6.63f, "DE8140", 5);
        }
        Mount(sands, "Sandstone viaduct", shore, V.zero);
        var basalt = new Cut();
        basalt.Box(new(0, -4.2f, 238), new(104, 1.2f, 72), "3E2347");
        for (int i = 0; i < 78; i++)
        {
            float r = R(2.5f, 6), h = R(8, 31);
            V p = new(i % 2 == 0 ? R(-34, -9) : R(16, 34), -16, R(204, 272));
            basalt.Taper(p, r, r * .79f, h, i % 3 == 0 ? "553A64" : "34264C", 6);
            basalt.Taper(p + Y * h, r * .78f, r * .74f, .12f, "FF5338", 6);
            basalt.Taper(p + Y * (h + .11f), r * .74f, r * .69f, 1.47f, "363459", 6);
            Twig(basalt, p - X * .7f - Z * r, p + Y * h - Z * r * .79f, .19f, "FF4D38");
        }
        Mount(basalt, "Igneous columns", shore, V.zero);
        var fields = new Cut();
        for (int i = 0; i < 29; i++)
        {
            V p = new(i % 2 == 0 ? R(12, 38) : R(-34, -10), R(-17, 5), R(275, 336));
            float r = R(3, 7);
            fields.Taper(p - Y * 19, .13f, r, 19, "81879C", 6);
            fields.Taper(p, r, r * .96f, .6f, "B8D953", 6);
            for (int j = 0; j < 6; j++)
                Daisy(fields, p + new V(R(-.52f, .52f) * r, .61f, R(-.48f, .48f) * r), R(.5f, 1.3f));
            Cloud(fields, p + Y * R(-14, -4), R(4, 8));
        }
        foreach (var p in new V[] { new(-14, -3, 338), new(8, -4, 335), new(20, -4, 340), new(-26, -8, 330) })
            Cloud(fields, p, 8);
        Mount(fields, "The high meadows", shore, V.zero);
        var balloon = new Cut();
        for (int j = 0; j < 18; j++)
        {
            V a = Q.Euler(0, j * 20, 0) * Z, b = Q.Euler(0, j * 20 + 20, 0) * Z;
            var tint = j % 2 == 0 ? "FFE5A6" : "FA5B41";
            balloon.Face(tint, Y * 12, Y * 9 + 4 * a, Y * 9 + 4 * b);
            balloon.Quad(tint, Y * 9 + 4 * a, Y * 9 + 4 * b, Y * 6 + 4.21f * b, Y * 6 + 4.21f * a);
            balloon.Quad(tint, Y * 6 + 4.21f * a, Y * 6 + 4.21f * b, Y * 2 + 1.33f * b, Y * 2 + 1.33f * a);
            if (j % 3 == 0)
                Twig(balloon, Y * 2 + 1.36f * a, a, .066f, Bark);
        }
        balloon.Taper(-Y * 1.5f, 1, 1.24f, 1.51f, "B95A32");
        balloon.Taper(-Y * .25f, 1.31f, 1.31f, .25f, Gold);
        stage.airMail = Mount(balloon, "Last collection", shore, V.zero);
    }
}
}

using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    // LevelThirdAnniversary-inspired chapter thresholds: rising Haru 57 enter_pillar & Sky_cube monoliths,
    // parting cloud_open mist curtains, the 90s LevelBeginning Time Portal, and 3D shockwave halos + silk ribbons.
    void Thresholds(Transform world)
    {
        var taAtlas = Palette("ThirdAnniv", "57/color_3th", "FFFFFF", .10f);
        var mistMat = GlowLacquer("CloudCurtain", "F6FBFF", .18f);
        var goldGlow = GlowLacquer("PortalGold", "FFD859", .68f);
        var iceGlow = GlowLacquer("PortalCrystal", "9CF6FF", .72f);

        var gates = new List<Transform>();
        var gateTimes = new List<float>();
        float[] chapters = { 10, 20.625f, 30, 40, 47.2f, 60, 64.1f, 70.469f, 80, 91.1f, 100, 110, 120, 130, 140.313f,
                             150, 160, 170 };
        string[] accents = { "FFB84D", "7CE6E0", "E63E35", "FFE38E", "FFF2C2", "FFE824", "5CF8FF", "FFBA52", "9EF3FF",
                             "B5F8FF", "FFD494", "FFA352", "FF6229", "E8F6FF", "FFE066", "343940", "E04838", "8CE8B5" };
        for (int i = 0; i < chapters.Length; i++)
        {
            float t = chapters[i];
            float z = t * .1f * Span;
            var root = Node("Threshold • " + t.ToString("0.0"), world, new(0, -14, z));
            var trim = new Cut();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 12.8f;
                HaruCentered(root, "57/enter_pillar", new(x, .4f, 0), new(1.45f, 1.15f, 1.45f),
                             Q.Euler(0, side * 28, 0), taAtlas);
                HaruCentered(root, "57/Sky_cube", new(x * 1.22f, -2.0f, -1.6f), new(2.2f, .95f, 2.6f), Q.identity,
                             taAtlas);
                trim.Box(new(x, 3.65f, 0), new(1.6f, .20f, 1.6f), accents[i]);
                Star(trim, new(x, 4.45f, 0), .52f, accents[i]);
            }
            Mount(trim, "Threshold trim " + i, root, V.zero);
            gates.Add(root);
            gateTimes.Add(t);
        }
        stage.gates = gates.ToArray();
        stage.gateTimes = gateTimes.ToArray();

        // Parting cloud_open curtains at atmospheric world crossings
        var mistL = new List<Transform>();
        var mistR = new List<Transform>();
        float[] mistCues = { 10, 30, 40, 47.2f, 91.1f, 130, 150, 170 };
        for (int i = 0; i < mistCues.Length; i++)
        {
            float z = mistCues[i] * .1f * Span;
            for (int side = -1; side <= 1; side += 2)
            {
                var bank = new Cut();
                Cloud(bank, new(0, .6f, 0), 2.8f);
                Cloud(bank, new(side * 2.4f, -.5f, 1.6f), 2.2f);
                Cloud(bank, new(side * 1.6f, 1.5f, -1.4f), 1.9f);
                var node = Mount(bank, $"Cloud curtain {i}.{(side < 0 ? 0 : 1)}", world, new(side * 3.6f, .4f, z));
                node.GetComponent<MeshRenderer>().sharedMaterial = mistMat;
                (side < 0 ? mistL : mistR).Add(node);
            }
        }
        stage.mistLeft = mistL.ToArray();
        stage.mistRight = mistR.ToArray();
        stage.mistTimes = mistCues;

        // 90s LevelBeginning / LevelThirdAnniversary glowing Time Portal right around Jump 3's airborne arc!
        var portalPivot = Node("Time Portal • 2020->Journey", art, new(442.2f, 2.35f, 432.6f));
        portalPivot.rotation = Q.Euler(0, 90, 0);
        var ring = new Cut();
        ring.Ring(V.zero, 7.2f, .48f, "FFE066", 72);
        ring.Ring(Z * .12f, 6.55f, .34f, "9CF8FF", 72);
        ring.Ring(-Z * .12f, 7.65f, .16f, "FFFFFF", 72);
        for (int k = 0; k < 24; k++)
        {
            var q = Q.Euler(0, 0, k * 15);
            ring.Box(q * Y * 6.9f, new(.22f, k % 2 == 0 ? 1.35f : .68f, .22f), k % 2 == 0 ? "FFE373" : "B5FAFF", 0,
                     k * 15);
            if (k % 3 == 0)
                Star(ring, q * Y * 8.05f, .52f, "FFFDF0");
        }
        Mount(ring, "Portal • Chrono ring", portalPivot, V.zero);
        HaruCentered(portalPivot, "12/ClockRing_0", Z * .18f, V.one * 4.4f, Q.Euler(90, 0, 0), goldGlow);
        HaruCentered(portalPivot, "12/ClockRing_0", -Z * .18f, V.one * 4.1f, Q.Euler(90, 30, 0), iceGlow);
        stage.portal = portalPivot;

        // Flowing 3D Light Ribbons (Faded neon rails, Shuimohua dry-brush ribbons, Alley guiding streams; Heaven kept minimalist!)
        var ribbons = new Cut();
        void Ribbon(V start, float length, float ampX, float ampY, float freq, float width, string colA, string colB)
        {
            int segs = 56;
            for (int j = 0; j < segs; j++)
            {
                float u0 = j / (float)segs, u1 = (j + 1) / (float)segs;
                V P(float u) => start + new V(Sin(u * freq) * ampX, Sin(u * freq * 1.5f + 1.1f) * ampY, u * length);
                V a = P(u0), b = P(u1);
                V w = new V(.5f, .86f, 0) * width * Sin(PI * u0);
                ribbons.Quad(j % 2 == 0 ? colA : colB, a - w, b - w, b + w, a + w);
            }
        }
        // Faded cyber-gold & cyan laser streams
        Ribbon(new(-8.2f, 2.2f, 6 * Span + 2), 62, 2.1f, 1.4f, 12f, .22f, "FFEE24", "4EF8FF");
        Ribbon(new(9.2f, 2.8f, 6 * Span + 4), 60, -2.2f, 1.5f, 11.5f, .22f, "4EF8FF", "FFEE24");
        // Shuimohua calligraphy dry-brush ink ribbons (飞白水墨飘带)
        Ribbon(new(-10.5f, 3.5f, 15 * Span + 2), 64, 3.8f, 2.2f, 10.5f, .32f, "23272E", "7C828B");
        Ribbon(new(11.5f, 4.2f, 15 * Span + 4), 62, -3.6f, 2.0f, 9.8f, .28f, "4A5058", "AEB4BC");
        // The Alley (青石巷) glowing follower light-beam ribbons guiding the line home!
        Ribbon(new(-10.5f, 3.8f, 17 * Span + 2), 66, 2.6f, 1.5f, 8.8f, .26f, "FFF6B8", "8CF6FF");
        Ribbon(new(10.5f, 3.8f, 17 * Span + 2), 66, -2.6f, 1.5f, 8.8f, .26f, "9CF8FF", "FFE48F");
        stage.ribbons = Mount(ribbons, "Tenfold • Light ribbons", world, V.zero);
    }
}
}

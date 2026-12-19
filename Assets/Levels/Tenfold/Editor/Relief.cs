using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    // Details from the illustrations that blend the road edges softly into the surrounding landscape.
    // Note: Dream of Sky (Cloud stair, Jetstream, Cloud landing) has ZERO downward cones or triangular vanes!
    void Relief(Transform panel, string name, V[] v)
    {
        var g = new Cut();
        void Leaf(float x, float z, float size, float angle, string color)
        {
            V p = new(48 + x, -.469f, 48 + z);
            for (int j = -2; j <= 2; j++)
            {
                V d = Q.Euler(0, angle + j * 38, 0) * Z * (size * (1 - .16f * Abs(j)));
                V w = V.Cross(Y, d) * .28f;
                g.Face(color, p, p + d * .52f - w, p + d, .85f);
                g.Face(color, p, p + d, p + d * .52f + w);
            }
        }
        void Bearing(float x, float z, float radius)
        {
            V p = new(x, -.565f, z);
            g.Taper(p - Y * .72f, radius * .63f, radius, .72f, "AD5D32", 24);
            g.Taper(p - Y * .18f, radius, radius, .16f, "FFDA79", 24);
            for (int j = 0; j < 16; j++)
                g.Box(p - Y * .34f + Q.Euler(0, j * 22.5f, 0) * Z * radius, new(.46f, .44f, .70f), "D28D3F", j * 22.5f);
        }
        void Flakes(params int[] ends)
        {
            foreach (int ix in ends)
            {
                V a = v[ix], b = v[ix + 1], dir = V.Cross(Y, (b - a).normalized);
                V tip = V.Lerp(a, b, .61f) + dir * 1.15f - Y * 1.15f;
                g.Face("BCE8FF", a, b, tip);
                g.Face("66B8DA", a, tip, a - Y * 1.45f);
                g.Face("86D9EF", b, tip, b - Y * 1.40f);
            }
        }
        void Posy(int edge, float t)
        {
            V p = V.Lerp(v[edge], v[edge + 1], t);
            V right = (v[edge + 1] - v[edge]).normalized;
            V side = V.Cross(Y, right);
            Daisy(g, p + side * .32f + Y * .08f, .76f);
            Daisy(g, p - right * .72f + Y * .04f, .44f);
            Daisy(g, p + right * .62f - side * .32f + Y * .04f, .36f);
        }
        void MysteryNodes(int edge, float reach)
        {
            // 《秘境 / The Mystery》: subtle glowing purple-cyan root veins & crystal nodes blending the dark stone path into the misty forest
            V a = v[edge], b = v[edge + 1], dir = V.Cross(Y, (b - a).normalized);
            V basePoint = V.Lerp(a, b, .48f) - Y * .32f;
            V elbow = basePoint + dir * reach - Y * .85f;
            Twig(g, basePoint - dir * .45f, elbow, .42f, "4D3578");
            Twig(g, elbow, elbow + dir * .75f - Y * 1.25f, .24f, "3B2763");
            for (int k = 0; k < 5; k++)
            {
                V stem = basePoint + dir * .30f + Y * .12f;
                V leaf = Q.Euler(0, 72 * k, 0) * dir;
                V w = V.Cross(Y, leaf) * .20f;
                V end = stem + leaf * (k % 2 == 0 ? .72f : 1.08f) + Y * (k % 2 == 0 ? .58f : .96f);
                g.Face("7AF4FF", stem, stem + w + leaf * .38f, end);
                g.Face("7C5CFF", stem, stem - w + leaf * .38f, end);
            }
        }
        switch (name)
        {
        case "Frost":
        case "Snowfield":
            // Soft snow shoulder blending directly into the snow basin
            Rim(g, v, .025f, -.18f, "FFFFFF", .030f);
            Rim(g, v, -.18f, -.46f, "D4ECFA", .035f);
            break;
        case "Thaw":
            Rim(g, v, .025f, -.16f, "8E9632", .028f);
            Rim(g, v, -.16f, -.44f, "A8683C", .032f);
            Leaf(3.6f, .65f, .83f, 132, "DB6224"); Leaf(8.1f, 5, .52f, 31, "F8981E");
            Leaf(10, 8.3f, .74f, 161, "E87F12"); Leaf(15, 15.57f, .66f, 206, "F4A222");
            break;
        case "Ochre":
            Rim(g, v, .025f, -.16f, "8E9632", .028f);
            Rim(g, v, -.16f, -.44f, "A8683C", .032f);
            Leaf(25.5f, 23, .84f, 117, "D76C1A"); Leaf(32.82f, 28.3f, .93f, 19, "F89E14");
            Leaf(39, 35.4f, 1.2f, 240, "EB7C22"); Leaf(40.2f, 35.08f, .59f, 290, "CA6C27");
            Leaf(46.9f, 42.5f, .75f, 44, "F1A02A");
            break;
        case "Fault":
        case "Rain":
        case "Gloaming":
            Rim(g, v, .035f, -.22f, "395673", .028f);
            Rim(g, v, .048f, .030f, "9CE6FF", .020f);
            for (int j = 2; j < v.Length - 2; j += 3)
            {
                V a = v[j], b = v[j + 1];
                V beak = V.Lerp(a, b, .28f) + V.Cross(Y, (b - a).normalized) * 1.35f - Y * 2.2f;
                g.Face("4A8BA8", a, beak, b);
                g.Face("264B73", beak, b, b - Y * 5.2f);
                g.Face("1E3D66", beak, a, a - Y * 5.2f);
            }
            break;
        case "Cloud stair":
        case "Jetstream":
        case "Cloud landing":
            // Clean, pure golden-ivory trim ONLY — zero downward cones or triangular pyramids!
            Rim(g, v, .028f, -.16f, "F5D284", .022f);
            break;
        case "Pendulum":
            Bearing(344.8f, 336, 3.29f); Bearing(352.5f, 342, 3.46f); Bearing(360, 348.3f, 2.77f);
            Rim(g, v, .028f, -.22f, "D98B3A", .025f);
            break;
        case "Escapement":
            Bearing(363, 359, 2.24f); Bearing(372, 369, 2.16f);
            Rim(g, v, .028f, -.22f, "D98B3A", .025f);
            break;
        case "Rime":
        case "Halcyon":
            Rim(g, v, .03f, -.28f, "B8F6FF", .024f);
            Rim(g, v, -.68f, -.88f, "6DADFF", .022f);
            break;
        case "Floe":
            Rim(g, v, .028f, -.22f, "FFFFFF", .026f); Flakes(2, 3);
            break;
        case "Breakwater":
            Rim(g, v, .028f, -.22f, "FFFFFF", .026f); Flakes(0, 3, 5, 7, 12, 15, 18);
            break;
        case "Shelf":
            Rim(g, v, .028f, -.22f, "FFFFFF", .026f); Flakes(2, 4, 7, 11, 14, 17, 20, 21, 23);
            break;
        case "Sandbar":
        case "Arch":
            Rim(g, v, -.24f, -.58f, "FFB356", .028f);
            Rim(g, v, -.88f, -1.28f, "E8883E", .032f);
            break;
        case "Pumice":
        case "Caldera":
            Rim(g, v, -.32f, -.52f, "FF6823", .026f);
            Rim(g, v, -.52f, -.88f, "A53938", .025f);
            break;
        case "Daisy":
            Rim(g, v, .028f, -.20f, "FFFFFF", .024f);
            Posy(2, .45f); Posy(4, .50f); Posy(12, .52f); Posy(15, .48f); Posy(17, .50f);
            break;
        case "Poppy square":
        case "Windmill":
            Rim(g, v, .03f, -.15f, "D8C696", .026f);
            Rim(g, v, -.15f, -.48f, "82B84E", .034f);
            break;
        case "Root":
            // 《秘境 / The Mystery》glowing cyan/amethyst edge nodes blending into the dark purple forest
            Rim(g, v, .030f, .010f, "7CFAFF", .018f);
            Rim(g, v, .010f, -.15f, "6E56B8", .022f);
            Rim(g, v, -.15f, -.48f, "2C214D", .028f);
            MysteryNodes(2, 1.2f); MysteryNodes(6, 1.4f); MysteryNodes(10, 1.2f); MysteryNodes(13, 1.3f);
            break;
        case "Bloom":
            Rim(g, v, .030f, .010f, "7CFAFF", .018f);
            Rim(g, v, .010f, -.15f, "6E56B8", .022f);
            Rim(g, v, -.15f, -.48f, "2C214D", .028f);
            MysteryNodes(2, 1.3f); MysteryNodes(6, 1.2f); MysteryNodes(13, 1.5f); MysteryNodes(17, 1.3f);
            break;
        default:
            return;
        }
        Mount(g, "Relief • " + name, panel, V.zero);
    }
}
}

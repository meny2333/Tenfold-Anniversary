using UnityEngine;
using System.Collections.Generic;
using DancingLineFanmade.Trigger;
using V = UnityEngine.Vector3;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    readonly List<Transform> banks = new();
    readonly List<float> lifts = new();
    Material powder;
    // Haru 45/1 (Level0b). The pivot's Y is the Ease.OutBack pop-up distance travelled on beat.
    void IceBlock(Transform pivot, V centre, float width, float cue, float yaw = 0)
    {
        powder ??= Lacquer("SnowBlock", "F6FDFF");
        HaruPart(pivot, "45/Cube1x2_5x1_1", centre, new(width / 4, 1, width / 4),
                 Quaternion.Euler(0, yaw, 0), powder);
        if (cue < 0)
            return;
        banks.Add(pivot);
        lifts.Add(cue);
    }
    void Edges()
    {
        var g = new Cut();
        var group = Node("Shoulders", art, V.zero);

        // Opening Winter (0–10s, Haru 45/1): retain the iconic popping-up snow-block obstacles along Folio 0!
        int beat = 0;
        void Snowcap(float x, float z, float h)
        {
            var wall = ColliderAt("Snow ledge", group, new(x, 0, z), new(5.78f, 10, 5.78f));
            wall.gameObject.tag = "Obstacle";
            wall.center = Y * (-5.5f + .16f * (h - 1.1f));
            IceBlock(wall.transform, wall.center, wall.size.x, .3125f + .625f * beat++);
        }
        Snowcap(16.5f, 1.5f, 1.35f); Snowcap(10.5f, 10.5f, 1.1f); Snowcap(22.5f, 7.5f, 1.75f);
        Snowcap(16.5f, 16.5f, 1.24f); Snowcap(28.5f, 13.5f, 1.5f); Snowcap(22.5f, 22.5f, 1.9f);
        Snowcap(34.5f, 19.5f, 1.25f); Snowcap(28.5f, 28.5f, 1.4f); Snowcap(40.5f, 25.5f, 1.6f);
        Snowcap(34.5f, 34.5f, 1.4f); Snowcap(46.5f, 31.5f, 1.9f); Snowcap(40.5f, 40.5f, 1.22f);
        Snowcap(52.5f, 37.5f, 1.4f);
        stage.banks = banks.ToArray();
        stage.lifts = lifts.ToArray();

        // Soft terrain beds nestled flush beneath Winter & Autumn paths (Autumn hedges stay removed so roads blend naturally!)
        g.Box(new(28, -1.32f, 21), new(32, 1.6f, 74), "E2F2FA", 45);
        g.Box(new(73, -1.32f, 71), new(30, 1.6f, 68), "DE9244", 45);

        void Launch(string name, V centre, V size, float impulse)
        {
            var sensor = ColliderAt(name, group, centre, size, true);
            Property(sensor.gameObject.AddComponent<Jump>(), "power", impulse);
        }
        Launch("Cloud vault", new(224.4f, 0, 222), new(.6f, 2, 3), 570);
        Launch("Carrier wave", new(312, 0, 299.2f), new(3, 2, .6f), 477);
        Launch("Break the ice", new(435, 0, 432), new(.6f, 2, 3), 747);
        Mount(g, "Abutments • banks and borders", group, V.zero);
    }
}
}

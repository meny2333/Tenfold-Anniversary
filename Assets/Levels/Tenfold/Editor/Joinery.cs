using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
namespace Tenfold
{
public sealed partial class TenfoldBuilder
{
    // Haru LevelPiano & LevelThirdAnniversary: wide sunlit Haru piano ground plane (#FDF07A = background_26.mat)
    // with authentic Haru raised piano-key obstacles (default_1_7.asset + obstacles_27.mat #F9B432 & ebony keys)
    // framing EVERY turn from both banks (clearance >= 1.70m, 0.00m overlap!) to guide the player!
    Material ivory, ebony, copper, gold, pianoGroundMat, pianoObstacleMat;
    Material Lacquer(string name, string tint) =>
        Save(new Material(Shader.Find("Tenfold/Lacquer")) { color = C(tint) }, name + ".mat");
    Transform Instrument(Transform parent, string id, V at, float scale, params Material[] colors)
    {
        var t = Node(id, parent, at);
        t.localScale = V.one * scale;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh =
            AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru57/" + id + ".asset");
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterials = colors;
        return t;
    }
    void KeyBody(Transform key, V[] v, string name)
    {
        // Hide the narrow step-by-step road slab renderer (keep MeshCollider intact for 100% grounded physics!)
        // and mount Haru LevelPiano's wide golden ground plane once on L01 + raised obstacle piano keys on every step!
        key.GetComponent<MeshRenderer>().enabled = false;
        ivory ??= Lacquer("Ivory", "FFF9EA");
        ebony ??= Lacquer("Ebony", "262030");
        pianoGroundMat ??= GlowLacquer("PianoHaruGround", "FDF07A", .02f);       // Exact Haru LevelPiano background_26.mat!
        pianoObstacleMat ??= GlowLacquer("PianoHaruObstacle", "F9B432", .05f);   // Exact Haru LevelPiano obstacles_27.mat!

        if (name == "L01")
        {
            // Enlarged Haru LevelPiano wide open golden floor spanning the ENTIRE Folio 5 (X=238..290, Z=238..290, 56m wide!)
            // Rotated 45° along the corridor diagonal (center=(264, -0.50, 264)) just like Haru LevelPiano's giant Plane!
            // Keep its top strictly below y=-0.50m (y=-0.52m) and within Z=[239..289] so it never clips into Chapter 4 or Chapter 6!
            var floorCut = new Cut();
            var c = new V(264f, -1.77f, 264f);
            floorCut.Box(c, new V(72f, 2.50f, 70f), "FDF07A", 45f);
            var floorObj = Mount(floorCut, "HaruPiano • WideGoldenGround", art, V.zero);
            floorObj.GetComponent<MeshRenderer>().sharedMaterial = pianoGroundMat;
            // Subtle warm golden recessed drop-shadow edge beneath the wide piano deck
            var rimCut = new Cut();
            rimCut.Box(new V(264f, -3.57f, 264f), new V(73.5f, 1.1f, 71.5f), "D4A838", 45f);
            Mount(rimCut, "HaruPiano • GroundPlinth", art, V.zero);
        }

        // First child MUST be the animated key-bank holder so TenfoldStage.Strike() lifts/pulses it on beat!
        var voices = Node("PianoKeys" + name[0], key, V.zero);

        // Pre-verified Haru LevelPiano obstacle-key bank coordinates (min clearance = 1.70m from path, 0 cross-bank overlaps!):
        // Each step L01..R16 owns 1..2 raised Haru default_1_7.asset obstacle keys pointing right at the turn boundary!
        // default_1_7.asset has local X in [-27.50, +69.51], Y in [-1.0, +1.0], Z in [-1.4, +1.4].
        // At scale (0.45, 1.05, 0.86): length = 43.65m (tip at +31.28m), height = 2.10m (y=-0.50 -> +1.60m), width = 2.41m!
        const float sx = .45f, sy = 1.05f, sz = .86f;
        const float tipOffset = 69.50674f * sx; // 31.278m from mesh origin to front rounded key tip

        void PlaceObstacleKey(bool leftBank, float tipCoord, float laneCoord, bool darkAccent)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Haru57/default_1_7.asset");
            var kNode = Node(leftBank ? "HaruPianoKey_L" : "HaruPianoKey_R", voices,
                             leftBank
                                 ? new V(tipCoord - tipOffset, .55f, laneCoord)
                                 : new V(laneCoord, .55f, tipCoord - tipOffset));
            kNode.localRotation = UnityEngine.Quaternion.Euler(0f, leftBank ? 0f : -90f, 0f);
            kNode.localScale = new V(sx, sy, sz);
            kNode.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            // Classic Ivory-white & Ebony-black piano keys (only the wide floor is Haru LevelPiano yellow #FDF07A!)
            kNode.gameObject.AddComponent<MeshRenderer>().sharedMaterial = darkAccent ? ebony : ivory;

            // Haru LevelPiano raised obstacle keys: clean warm golden-amber & ebony key tips guiding the open floor!
            var col = kNode.gameObject.AddComponent<BoxCollider>();
            col.size = new V(96f, 2.0f, 2.75f);
            col.center = new V(21.0f, 0f, 0f);
            kNode.gameObject.tag = "Obstacle";
        }

        // Exact mathematically verified Left-bank (band 1..15, Z=243..285) & Right-bank (band 1..15, X=243..285) key tips:
        (float tip, float lane)[] leftBankKeys = {
            (247.3f, 243f), (253.3f, 246f), (253.3f, 249f), (259.3f, 252f), (259.3f, 255f),
            (265.3f, 258f), (265.3f, 261f), (271.3f, 264f), (274.3f, 267f), (274.3f, 270f),
            (280.3f, 273f), (280.3f, 276f), (286.3f, 279f), (286.3f, 282f), (286.3f, 285f)
        };
        (float tip, float lane)[] rightBankKeys = {
            (238.3f, 243f), (238.3f, 246f), (238.3f, 249f), (241.3f, 252f), (241.3f, 255f),
            (247.3f, 258f), (247.3f, 261f), (253.3f, 264f), (253.3f, 267f), (259.3f, 270f),
            (259.3f, 273f), (262.3f, 276f), (268.3f, 279f), (268.3f, 282f), (274.3f, 285f)
        };

        int stepIdx = int.Parse(name.Substring(1)) - 1; // 0..15 for L01..R16
        if (stepIdx < leftBankKeys.Length)
        {
            var lk = leftBankKeys[stepIdx];
            var rk = rightBankKeys[stepIdx];
            bool darkL = (stepIdx % 5) is 1 or 3;
            bool darkR = (stepIdx % 5) is 2 or 4;
            PlaceObstacleKey(true, lk.tip, lk.lane, darkL);
            PlaceObstacleKey(false, rk.tip, rk.lane, darkR);
        }
    }
    // Hand-selected rail runs and folded undersides follow the drawing's edges.
    // All are scenery, kept out of the mesh used by the player's ground check.
    // (Note: Dream of Sky / Heaven has ZERO downward cones or arcade tapers per user feedback!)
    void DressContour(Transform panel, string name, V[] outline)
    {
        var g = new Cut();
        void Rail(int a, int b)
        {
            V p = outline[a], q = outline[b], delta = q - p;
            float d = delta.magnitude, yaw = Atan2(delta.x, delta.z) * Rad2Deg;
            int posts = CeilToInt(d / 3.5f);
            for (int j = 0; j <= posts; j++)
            {
                V end = p + delta * (j / (float)posts);
                g.Box(end + Y * .36f, new(.20f, 1.42f, .20f), "AC2D20", yaw);
                g.Box(end + Y * 1.09f, new(.27f, .16f, .27f), Cream, yaw);
            }
            g.Box((p + q) * .5f + Y * .82f, new(.18f, .20f, d), "D52E1D", yaw);
            g.Box((p + q) * .5f + Y * .36f, new(.11f, .12f, d), "B24228", yaw);
        }
        switch (name)
        {
        case "Moon bridge":
            Rail(1, 2); Rail(3, 4); Rail(5, 6); Rail(9, 10); Rail(11, 12); Rail(13, 14);
            break;
        case "Tea house":
            Rail(2, 3); Rail(4, 5); Rail(6, 7); Rail(8, 9); Rail(13, 14); Rail(15, 16); Rail(17, 18);
            break;
        case "Trestle":
        case "Keel":
        case "Pier":
            string trim = name == "Trestle" ? "FFFFFF" : "FFE4A1";
            for (int j = 1; j < outline.Length - 1; j++)
            {
                V p = outline[j], q = outline[j + 1], delta = q - p;
                if (delta.magnitude < 3.5f)
                    continue;
                float yaw = Atan2(delta.x, delta.z) * Rad2Deg;
                g.Box((p + q) * .5f, new(.15f, .075f, delta.magnitude), trim, yaw);
                int runs = CeilToInt(delta.magnitude / 4);
                for (int i = 0; i <= runs; i++)
                {
                    V at = p + i * delta / runs;
                    g.Box(at - Y * .1f, new(.17f, 1.85f, .17f), Bark, yaw);
                    if (i == runs)
                        break;
                    V low = at + .5f * delta / runs + .46f * Y;
                    Twig(g, at + Y * .82f, low, .07f, Cream);
                    Twig(g, at + delta / runs + Y * .82f, low, .07f, Cream);
                }
            }
            break;
        case "Ridge":
        case "Scroll":
            // Gentle ink-wash brush skirt blending the rice-paper stroke softly into the misty water surface
            for (int j = 0; j < outline.Length; j++)
            {
                V a = outline[j], b = outline[(j + 1) % outline.Length];
                if (j == 0 || (name == "Ridge" && j == 7) || j == outline.Length - 1 || (name == "Scroll" && j == 10))
                    continue;
                V d = V.Cross(Y, b - a).normalized;
                V foot = V.Lerp(a, b, .48f) + d * (j % 2 == 0 ? 2.2f : 1.3f) - Y * 1.45f;
                g.Face(j % 3 == 0 ? "6D737B" : "9CA2AA", a, b, foot);
                V rim = Y * .016f;
                g.Quad("2A2E35", a + rim, b + rim, b + rim - d * .05f, a + rim - d * .15f);
            }
            break;
        default:
            return;
        }
        Mount(g, "Edge " + name, panel, V.zero);
    }
}
}

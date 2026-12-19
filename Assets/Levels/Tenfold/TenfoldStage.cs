using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
[DefaultExecutionOrder(500)]
public sealed partial class TenfoldStage : MonoBehaviour
{
    public Transform subject, pivot;
    public Camera lens;
    public Color[] skies;
    public V[] path, cues;
    public Transform[] shelves, banks;
    public float[] lifts;
    // LocalPosAnimator in Level0b moves -3.2 to -2.2, Ease 27. Sample by absolute time for restarts.
    public const float RiseSeconds = .3908333f;
    void Snowbanks(float t)
    {
        for (int j = 0; j < banks.Length; j++)
        {
            float phase = Clamp01((t - lifts[j]) / RiseSeconds);
            float height = DG.Tweening.DOVirtual.EasedValue(0, 1, phase, DG.Tweening.Ease.OutBack);
            V p = banks[j].localPosition;
            if (p.y != height)
                banks[j].localPosition = new(p.x, height, p.z);
        }
    }
    public MeshRenderer[] gems = new MeshRenderer[10], crowns = new MeshRenderer[3];
    public Transform[] letters = new Transform[10], wings = new Transform[6], bursts = new Transform[14];
    public Transform[] balloons, keys, mills, ripples;
    public V[] strokes;
    Transform[] voices, hammers;
    void Strike(int j, float t, V c)
    {
        if (voices == null)
        {
            voices = new Transform[keys.Length];
            hammers = new Transform[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                voices[i] = keys[i].GetChild(0);
                hammers[i] = keys[i].Find("HamerSet/Piano_Hammer");
            }
        }
        float Hit(float seconds) => 1 - Fade(Abs(t - c.y), 0, seconds);
        // Haru LevelPiano obstacle keys rise cleanly out of the wide sunlit ground ahead of the player and pulse on beat!
        float rise = DG.Tweening.DOVirtual.EasedValue(0f, 1f, Clamp01((t - (c.y - 2.4f)) / .45f), DG.Tweening.Ease.OutBack);
        float sink = Fade(t, c.z, c.z + 1.1f);
        float yOff = -2.2f * (1f - rise) - .32f * Hit(.28f) - 2.6f * sink;
        V vp = voices[j].localPosition;
        voices[j].localPosition = new V(vp.x, yOff, vp.z);
        if (hammers[j])
            hammers[j].localRotation = Q.Euler(-90 * Hit(1), 0, 0);
    }
    public Transform snow, leaves, rain, bolt, embers, petals, dragon, koi, lanterns;
    public MeshRenderer dragonInk;
    MaterialPropertyBlock brush;
    static readonly int Wave = Shader.PropertyToID("_InkWave"), FogVec = Shader.PropertyToID("_TenfoldFog");
    public int Lit { get; private set; }
    public int Acts { get; private set; }
    public const float Speed = 9.6f;
    float coda;
    public static readonly V Ahead = new V(1, 0, 1).normalized, Side = new V(1, 0, -1).normalized;
    static float Fade(float t, float a, float b) => SmoothStep(0, 1, InverseLerp(a, b, t));
    void OnEnable()
    {
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowProjection = ShadowProjection.StableFit;
        QualitySettings.shadowDistance = 78f;
        QualitySettings.shadowCascades = 2;
        if (lens)
            lens.depthTextureMode |= DepthTextureMode.Depth;
    }
    void LateUpdate()
    {
        var p = subject.position;
        float t = (p.x + p.z) / Speed;
        // The last chord rings on after the player has stopped moving.
        coda = t < 180 ? 0 : Min(coda + Time.deltaTime, 4);
        Stage(t);
    }
    // Expressive camera choreography: seconds, downward pitch, heading, boom distance.
    static readonly Vector4[] shots = {
        new(0, 31, 33, 30),        new(3.5f, 52, 49, 33),     new(8, 59, 39, 36),       new(12, 41, 31, 31),
        new(17.5f, 56, 57, 35),    new(21, 30, 48, 32),       new(24.375f, 48, 27, 33), new(28, 58, 53, 34),
        new(31, 35, 56, 33),       new(34.5f, 62, 34, 34),    new(38.5f, 46, 45, 34),   new(42, 33, 60, 37),
        new(45.2f, 40, 43, 37),    new(47, 25, 21, 31),       new(48.2f, 50, 51, 39),   new(51.5f, 58, 47, 41),
        new(54.5f, 44, 36, 36),    new(57.8f, 60, 46, 34),    new(60.2f, 48, 42, 33),   new(62.6f, 61, 55, 35),
        new(64.12f, 26, 69, 31),   new(65.4f, 47, 44, 39),    new(67.8f, 57, 33, 38),   new(70.2f, 36, 56, 36),
        new(74.5f, 52, 32, 38),    new(79, 46, 48, 34),       new(83, 64, 59, 36),      new(86.8f, 38, 50, 34),
        new(90, 34, 38, 38),       new(91.1f, 20, 16, 33),    new(92.6f, 35, 46, 40),   new(95.5f, 51, 57, 38),
        new(99, 38, 36, 35),       new(103, 31, 48, 39),      new(106.5f, 49, 55, 36),  new(110, 56, 41, 36),
        new(113.5f, 35, 30, 35),   new(117, 48, 44, 35),      new(120.5f, 59, 51, 36),  new(123.5f, 36, 37, 35),
        new(127, 46, 46, 36),      new(130.5f, 29, 57, 36),   new(135, 53, 36, 38),     new(139, 32, 48, 34),
        new(143, 45, 55, 33),      new(146.8f, 56, 42, 35),   new(149.6f, 24, 48, 37),  new(153.2f, 25, 46, 38),
        new(157.0f, 31, 44, 37),   new(160.5f, 35, 34, 34),   new(164.5f, 52, 56, 35),  new(168, 42, 38, 35),
        new(170.5f, 32, 52, 36),   new(174, 46, 36, 37),      new(177.5f, 36, 45, 36),  new(180, 17, 45, 38)
    };
    public void Stage(float t)
    {
        float Bank(float start, float peak, float end) => Fade(t, start, peak) * (1 - Fade(t, peak, end));
        int i = Clamp((int)((t + 2) / 10), 0, skies.Length - 1);
        var sky = Color.Lerp(skies[Max(0, i - 1)], skies[i], Fade(t, i * 10 - 2.4f, i * 10 + 2.4f));
        sky = Color.Lerp(sky, new Color(.14f, .11f, .33f), Fade(t, 24, 26.3f) * (1 - Fade(t, 28.7f, 31)));
        float lightning = Max(0, 1 - Min(Abs(t - 21.875f), Abs(t - 24.375f)) * 4);
        // LevelThirdAnniversary FogTimeAnimator style: fog pulls closer across chapter boundaries, opens on vistas.
        float boundary = 1 - Abs(Repeat(t + 1.5f, 10) - 1.5f) / 1.5f;
        float fogPulse = Clamp01(boundary);
        float vista = Bank(40, 46, 50) + Bank(63.5f, 67, 70) + Bank(91, 96, 108) + Bank(149, 155, 160) +
                      Fade(t, 170, 178);
        // Crisp, transparent atmosphere (no upper-screen white-out haze!)
        float fogStart = Clamp(40 - 6 * fogPulse + 8 * vista, 30, 52);
        float fogEnd = Clamp(96 - 10 * fogPulse + 18 * vista, 80, 124);
        var fogTint = Color.Lerp(sky, new Color(.94f, .96f, 1f), .04f + .10f * fogPulse + lightning * .45f);
        lens.backgroundColor = Color.Lerp(sky, Color.white, lightning * .64f);
        RenderSettings.fogColor = fogTint;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        Shader.SetGlobalVector(FogVec, new Vector4(fogStart, fogEnd, -3.2f, .76f));

        Snowbanks(t);
        int n = 1;
        while (n < shots.Length - 1 && t > shots[n].x)
            n++;
        var a = shots[n - 1];
        var b = shots[n];
        var k = Vector4.Lerp(a, b, Fade(t, a.x, b.x));
        float roll = 6.2f * Bank(46, 47, 48.2f) - 7.0f * Bank(63, 64.12f, 65.2f) + 5.8f * Bank(90, 91.1f, 92.5f) -
                     3.2f * Bank(20.5f, 22.5f, 25) + 3.6f * Bank(149.5f, 153, 158.5f);
        pivot.rotation = Q.Euler(k.y, k.z, roll);
        lens.fieldOfView = 38.5f - 2.2f * Bank(0, 2, 6) + 5.5f * Bank(41, 47, 49.5f) + 6.5f * Bank(63, 64.2f, 67) -
                           2.4f * Bank(81, 86, 89.5f) + 8.0f * Bank(89.8f, 91.1f, 93.4f) +
                           4.5f * Bank(129, 133.5f, 138.5f) + 6.5f * Bank(149, 153.5f, 159.5f) +
                           5.0f * Fade(t, 170, 178) * (1 - Fade(t, 178.5f, 180));
        float lead = 5 + 1.3f * Fade(t, 48, 50) * (1 - Fade(t, 58, 60)) + .9f * Bank(149.5f, 154, 159);
        V scenicShift = Side * (1.8f * Bank(149.5f, 154, 159) - 1.4f * Bank(82, 86.5f, 89.8f));
        pivot.localPosition =
            V.Lerp(Ahead * lead + scenicShift, Ahead * 7.0f + Side * 1.4f + V.up * 4.2f, Fade(t, 177.5f, 180));
        lens.transform.localPosition = V.back * k.w;

        Advance(t, t + coda);
        for (int j = 0; j < shelves.Length; j++)
        {
            var c = cues[j];
            shelves[j].position = V.down * (8 * (1 - Fade(t, c.x, c.y)) + 10 * Fade(t, c.z, c.z + 1.5f));
        }
        for (int j = 0; j < keys.Length; j++)
        {
            var c = strokes[j];
            // Haru LevelPiano style: the wide golden piano ground stays solid & flat at y = 0,
            // while the flanking piano-key obstacles (voices[j]) press/pulse cleanly on every beat!
            Strike(j, t, c);
            keys[j].localPosition = V.zero;
        }
        Lit = Acts = 0;
        for (int j = 0; j < gems.Length; j++)
        {
            bool on = !gems[j].enabled;
            if (on)
                Lit++;
            letters[j].localScale = on ? V.one : V.zero;
        }
        for (int j = 0; j < 3; j++)
        {
            bool open = !crowns[j].enabled;
            if (open)
                Acts++;
            float start = j == 0 ? 20.625f : j == 1 ? 70.46875f : 140.3125f;
            float pull = open ? Fade(t, start - .14f, start + 1.08f) : 0;
            for (int side = 0; side < 2; side++)
            {
                var wing = wings[2 * j + side];
                int sign = side == 0 ? -1 : 1;
                wing.localPosition = j == 0   ? new V(sign * (9 + pull * 5), -13 * pull, 0)
                                     : j == 1 ? new V(sign * (7 + pull * 15), 3 * pull, 0)
                                              : new V(sign * (9 + pull * 5), 11 * pull, 0);
                wing.localRotation = Q.Euler(0, 0, j == 2 ? -sign * pull * 57 : 0);
                if (j == 2)
                    wing.localScale = V.one * (1 - Fade(t, 141.2f, 142.15f));
            }
        }
        // World-space motion stays reversible when the template revives at a crown.
        snow.localPosition = new V(Sin(t) * .85f, -t * 1.13f, 0);
        leaves.localPosition = new V(4 * Sin(t * .72f), 12 - t * .93f, Cos(t) * 1.7f);
        rain.localPosition = new V(0, -(t - 20) * 12, 0);
        bolt.localScale = lightning > .1f ? V.one : V.zero;
        embers.localPosition = new V(1.2f * Sin(t * 1.7f), (t - 28) * .92f, Cos(t));
        petals.localPosition = new V(3 * Sin(t * 1.13f), 4 - (t - 140) * .68f, Cos(t * 1.3f));
        for (int j = 0; j < mills.Length; j++)
            mills[j].localRotation = Q.Euler(0, 0, t * (j % 2 == 0 ? 47 : -55));
        for (int j = 0; j < balloons.Length; j++)
        {
            balloons[j].localPosition =
                new V(Sin(t + j), .95f * Sin(t * 1.45f + j) + 6 * Fade(t, 44 + j, 46 + j), 0);
            balloons[j].localRotation = Q.Euler(0, 0, 6 * Sin(t + j));
        }
        koi.localRotation = Q.Euler(0, t * 32, 0);
        Signal(t);
        // Keep the painted Shuimohua Loong handscroll framed clearly above the ink road without crossing the deck!
        float sweep = Fade(t, 148.5f, 160.2f);
        float unroll = Fade(t, 148.4f, 152.0f) * (1 - Fade(t, 159.3f, 161.2f));
        dragon.localPosition = new V(.8f - .8f * sweep, 10.6f, 576f + 42f * sweep);
        dragon.localRotation = Q.Euler(8f, -3f, 0f);
        brush ??= new MaterialPropertyBlock();
        brush.Clear();
        brush.SetVector(Wave, new Vector4((t - 150f) * 1.6f, unroll, 0, 0));
        dragonInk.SetPropertyBlock(brush);
        for (int j = 0; j < ripples.Length; j++)
            ripples[j].localScale = V.one * Lerp(.03f, 1, Fade(t, 147.5f + j * 1.875f, 151 + j * 1.875f));
        lanterns.localPosition = new V(.28f * Sin(t * 1.3f), .08f * Sin(t * 2), .3f * Sin(t));
        // Spring-Festival firework bursts removed per user request.
        for (int j = 0; j < bursts.Length; j++)
            if (bursts[j]) bursts[j].localScale = V.zero;
    }
}
}

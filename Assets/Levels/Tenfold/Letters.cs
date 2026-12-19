using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
namespace Tenfold
{
public sealed partial class TenfoldStage
{
    public Transform[] ice, gears, buildings;
    public Transform bits;
    public V[] roofs;
    public Transform[] gates, mistLeft, mistRight;
    public float[] gateTimes, mistTimes;
    public GameObject alleyBranchRoot;
    public AnimationClip alleyBranchClip;
    public Transform[] alleyExtend;
    public Transform portal, ribbons;
    public MeshRenderer caption, veil;
    public MeshRenderer[] sparks;
    void Signal(float t)
    {
        bits.localPosition = V.up * (1.6f * Sin(1.83f * t) - 9 * (1 - Fade(t, 58, 60)) - 11 * Fade(t, 64.3f, 65.6f));
        bits.localRotation = Quaternion.Euler(16 * Fade(t, 63.44f, 64.95f), 0, 0);
        for (int i = 0; i < buildings.Length; i++)
        {
            V p = roofs[i];
            float at = 62 + (p.z - 32) * .11f;
            buildings[i].localPosition =
                p - V.up * (36 * (1 - Fade(t, at, at + 1.23f)) + 40 * Fade(t, at + 4.4f, at + 5.7f));
        }
    }
    public Transform mail, clockHand, ship, airMail;
    static readonly int Moment = Shader.PropertyToID("_LetterTime"), Stamp = Shader.PropertyToID("_Stamp"),
                        FlashId = Shader.PropertyToID("_Flash"), FocusId = Shader.PropertyToID("_Focus");
    static readonly Vector2[] textCues = { new(.15f, 5.5f),      new(48.6f, 53.5f),    new(79.4f, 85.6f),
                                           new(89.45f, 92.55f),  new(130.25f, 135.5f), new(170.3f, 175.2f),
                                           new(179.65f, 183.95f) };
    // Musical white-screen transitions (白屏转场): peak time, peak alpha, attack s, decay s, RGB tint
    static readonly (float at, float peak, float attack, float decay, V tint)[] flashes = {
        (20.625f, .78f, .14f, .55f, new(.90f, .98f, 1.0f)),
        (24.375f, .60f, .10f, .42f, new(.88f, .97f, 1.0f)),
        (40.000f, .72f, .18f, .58f, new(1.0f, .98f, .90f)),
        (47.650f, .86f, .15f, .62f, new(1.0f, .99f, .94f)),
        (64.140f, .76f, .13f, .52f, new(.86f, .99f, 1.0f)),
        (70.469f, .80f, .15f, .56f, new(1.0f, .95f, .84f)),
        (91.090f, .94f, .16f, .72f, new(.94f, .99f, 1.0f)),
        (120.00f, .56f, .16f, .48f, new(1.0f, .92f, .84f)),
        (140.31f, .84f, .15f, .60f, new(1.0f, .98f, .88f)),
        (150.00f, .82f, .16f, .62f, new(1.0f, .97f, .86f)),
        (170.00f, .80f, .16f, .62f, new(1.0f, .95f, .84f)),
    };
    void Advance(float t, float now)
    {
        Shader.SetGlobalFloat(Moment, now);
        var props = brush ??= new MaterialPropertyBlock();
        props.Clear();
        props.SetFloat(Moment, now);
        foreach (var layer in sparks)
            layer.SetPropertyBlock(props);

        // Screen-space white-out flash & dreamy atmospheric mist veil
        if (veil)
        {
            float flashA = 0;
            V flashTint = V.one;
            for (int j = 0; j < flashes.Length; j++)
            {
                var f = flashes[j];
                float dt = now - f.at;
                if (dt < -f.attack || dt > f.decay)
                    continue;
                float w = dt < 0 ? SmoothStep(0, 1, 1 + dt / f.attack) : Pow(1 - dt / f.decay, 1.75f);
                if (w * f.peak > flashA)
                {
                    flashA = w * f.peak;
                    flashTint = f.tint;
                }
            }
            if (flashA > .001f)
            {
                V vp = lens.WorldToViewportPoint(subject.position);
                props.Clear();
                props.SetVector(FlashId, new Vector4(flashA, flashTint.x, flashTint.y, flashTint.z));
                props.SetVector(FocusId, new Vector4(Clamp01(vp.x), Clamp01(vp.y), lens.aspect, 0f));
                veil.enabled = true;
                veil.SetPropertyBlock(props);
            }
            else
                veil.enabled = false;
        }

        // LevelThirdAnniversary-style rising/rotating threshold monoliths
        if (gates != null)
            for (int j = 0; j < gates.Length; j++)
            {
                float gt = gateTimes[j];
                float enter = Clamp01((t - (gt - 3.4f)) / 2.2f);
                float lift = DG.Tweening.DOVirtual.EasedValue(-15f, 0f, enter, DG.Tweening.Ease.OutBack);
                float sink = -14f * Fade(t, gt + 3.5f, gt + 5.5f);
                V gp = gates[j].localPosition;
                gates[j].localPosition = new V(gp.x, lift + sink, gp.z);
                gates[j].localRotation = Q.Euler(0, 18f * (1 - enter), 0);
            }

        // Parting cloud_open mist curtains
        if (mistLeft != null)
            for (int j = 0; j < mistTimes.Length; j++)
            {
                float mt = mistTimes[j];
                float open = Fade(t, mt - 2.6f, mt + .35f);
                float vis = Fade(t, mt - 5.5f, mt - 3.2f) * (1 - Fade(t, mt + 1.8f, mt + 3.6f));
                float x = Lerp(3.2f, 14.8f, open);
                float y = .4f + .35f * Sin(t * 1.4f + j);
                float z = mistLeft[j].localPosition.z;
                mistLeft[j].localPosition = new V(-x, y, z);
                mistRight[j].localPosition = new V(x, y, z);
                mistLeft[j].localScale = mistRight[j].localScale = V.one * vis;
            }

        // 90s LevelBeginning Time Portal ring
        if (portal)
        {
            float pVis = Fade(t, 86.5f, 89.2f) * (1 - Fade(t, 92.2f, 94.0f));
            portal.localScale = V.one * pVis;
            portal.localRotation = Q.Euler(0, 90, t * 48f);
        }

        // Flowing 3D light ribbons gentle breathing
        if (ribbons)
            ribbons.localPosition = new V(.35f * Sin(t * 1.5f), .28f * Cos(t * 1.9f), 0);

        // 100% Authentic Haru LevelAlley Part6FairyForest growing tree-branch & blooming flower animation (Scene_14.anim)!
        // Cube(66) entrance (Haru Z=705.01, Linia.094) grows at animTime ~13.55s; Cube(86) finish (Haru Z=775.14) at ~20.55s.
        // We lead slightly ahead of the player so the living branches & orange flowers grow right in front of the player!
        if (alleyBranchRoot && alleyBranchClip)
        {
            float clipLen = alleyBranchClip.length;
            float animT = Clamp(13.55f + (t + coda - 168.75f) * .88f, 0f, clipLen);
            alleyBranchClip.SampleAnimation(alleyBranchRoot, animT);
        }
        if (alleyExtend != null)
        {
            for (int i = 0; i < alleyExtend.Length; i++)
            {
                if (!alleyExtend[i]) continue;
                float u = Clamp01((t + coda - (175.8f + i * .18f)) / .48f);
                float sc = DG.Tweening.DOVirtual.EasedValue(0f, 1f, u, DG.Tweening.Ease.OutBack);
                alleyExtend[i].localScale = V.one * sc;
            }
        }

        caption.enabled = false;
        props.Clear();
        props.SetFloat(Moment, now);
        for (int j = 0; j < textCues.Length; j++)
        {
            var cue = textCues[j];
            if (now < cue.x || now > cue.y)
                continue;
            caption.enabled = true;
            float alpha = Fade(now, cue.x, cue.x + .56f) * (1 - Fade(now, cue.y - .63f, cue.y));
            props.SetVector(Stamp, new Vector4(j, alpha, 1 - Fade(now, cue.x, cue.x + .72f), lens.aspect));
            caption.SetPropertyBlock(props);
        }
        float run = Min(t, 78) + Max(0, t - 89.75f);
        for (int i = 0; i < gears.Length; i++)
        {
            float turn = (i % 2 == 0 ? 1 : -1) * (i < 4 ? 27 : 34);
            if (i >= 8)
                gears[i].localPosition = new V(i == 8 ? -6 : 15, -7, 0) * Fade(t, 89.7f, 91.36f);
            gears[i].localRotation = Q.Euler(0, 0, turn * (run + 1.9f * Fade(t, 89.75f, 90.94f)));
        }
        clockHand.localRotation = Q.Euler(0, 0, -6 * Floor(run * 1.6f) - 347 * Fade(t, 89.75f, 91));
        for (int i = 0; i < ice.Length; i++)
        {
            float x = Clamp01((t - 89.68f - .054f * (i % 11)) / 1.48f), side = i < 11 ? -1 : 1;
            ice[i].localPosition = new V(x * side * (11 + i % 4), x * (25 - 36 * x), -7 * x);
            ice[i].localRotation = Q.Euler(x * 146, 0, side * (9 - 180 * x));
            ice[i].localScale = V.one * (1 - Fade(x, .55f, 1));
        }
        ship.localPosition =
            new V(-7.4f - 13 * Fade(t, 101, 106.7f), -2.13f + .34f * Sin(2 * t), 60 + 62 * Fade(t, 96, 109));
        ship.localRotation = Q.Euler(0, -31, Sin(t * 1.7f) * 4);
        airMail.localPosition = new V(-10 - 2 * Sin(t), -7 + 11 * Fade(t, 128, 137), 290 + 29 * Fade(t, 130, 139));
        airMail.localRotation = Q.Euler(0, 6 * t, 4 * Sin(t));
        // A single envelope flies in and out of the margins of the playfield. Freeze the seal at the dial.
        float beat = t * Speed * .70710678f;
        V letter = new(-8 + Sin(t * .93f) * 2, 3.7f + Sin(t * 1.59f), beat + 9);
        letter = V.Lerp(new(-4.5f, 2.7f, 4), letter, Fade(t, 0, 2.8f));
        if (t < 8)
            letter.x += 5 * Sin(PI * Fade(t, .22f, 4));
        if (t >= 69 && t < 97)
        {
            letter.x = 9 + 2 * Sin(t);
            letter = V.Lerp(letter, new(-5, 4, 589), Fade(t, 81, 85));
            letter = V.Lerp(letter, new(1, 6, 615), Fade(t, 86, 89.7f));
            letter = V.Lerp(letter, new(-5, 5, beat + 11), Fade(t, 89.7f, 91.3f));
            // Slip beneath the postmark, then sail past the bears as the words fade.
            letter.y -= 2.1f * Fade(t, 90.2f, 91.1f) * (1 - Fade(t, 92.4f, 93.65f));
        }
        if (t > 167)
        {
            letter.x = -14 + 1.3f * Sin(t);
            letter = V.Lerp(letter, new(-11, 4, 1210), Fade(t, 174, 177.6f));
            letter = V.Lerp(letter, new(3, 2, 1225), Fade(t, 177.6f, 180));
        }
        if (t > 80 && t < 94)
            letter.x -= 3 * Fade(t, 81, 84) * (1 - Fade(t, 90, 93));
        mail.localPosition = letter;
        mail.localRotation = Q.Euler(30, 15 * Sin(t), 12 * Cos(t * 1.4f));
        float Envelope(float a, float b) => Fade(t, a, a + 1) * (1 - Fade(t, b - 1, b));
        mail.localScale = V.one * (1.04f * (1 - Fade(t, 6, 8)) + Envelope(34, 39) + Envelope(69, 77) +
                                   1.2f * Envelope(82, 94) + Envelope(131, 139) + Envelope(169, 179.87f));
    }
}
}

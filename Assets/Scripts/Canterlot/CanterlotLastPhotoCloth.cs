using System.Collections.Generic;
using UnityEngine;

// Deterministic XPBD cloth for the last opening print.
//
// Photo paper, not a flag: structural and shear constraints are effectively
// rigid (compliance ~0), bending is soft enough to drape and recover. One
// corner is held by the magic hand with inverse mass 0; everything else
// follows from inertia, gravity, drag and a little wind.
//
// The magic also scales the sheet as it flies to the lens, so the same uniform
// scale is applied to the constraint rest lengths (and, by the owner, to the
// flatten targets). Before every solve the positions are contracted about the
// centroid by the same ratio, which keeps every distance constraint satisfied
// while the scale changes, so the shrink never fights the paper.
//
// XPBD (Macklin et al. 2016) with per-vertex inverse masses, the Lagrange
// multiplier reset at the start of every fixed substep, fixed dt and no scene
// queries, so a seek to any time re-simulates the exact same state from the
// pickup frame.
public sealed class CanterlotLastPhotoCloth
{
    public const float Dt = 1f / 120f;
    public const int DefaultIterations = 16;

    public readonly int Nx;
    public readonly int Ny;
    public readonly Vector3[] Pos;          // world space
    public readonly Vector3[] FlatTargets;  // world targets, rewritten by the owner each substep
    public readonly Vector2[] Uv;
    public int HandIndex;
    public int HeldSteps;

    readonly Vector3[] _init;
    readonly Vector3[] _prev;
    readonly Vector3[] _vel;
    readonly float[] _w;                    // inverse mass, 0 = pinned
    readonly int[] _cA, _cB;
    readonly float[] _cRest, _cAlpha, _cLambda;
    readonly float _drag;
    float _scale = 1f;

    public int ConstraintCount => _cA.Length;
    public float SimTime => HeldSteps * Dt;
    public float Scale => _scale;

    public CanterlotLastPhotoCloth(int nx, int ny, Vector3[] initial, Vector2[] uv, int handIndex,
        float stretchCompliance, float shearCompliance, float bendCompliance, float drag)
    {
        Nx = nx; Ny = ny;
        int count = nx * ny;
        _init = (Vector3[])initial.Clone();
        Pos = (Vector3[])initial.Clone();
        FlatTargets = new Vector3[count];
        Uv = uv;
        HandIndex = handIndex;
        _prev = new Vector3[count];
        _vel = new Vector3[count];
        _w = new float[count];
        _drag = drag;

        var a = new List<int>(count * 6);
        var b = new List<int>(count * 6);
        var rest = new List<float>(count * 6);
        var alpha = new List<float>(count * 6);
        float invDt2 = 1f / (Dt * Dt);

        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int p = j * nx + i;
                if (i + 1 < nx) Add(a, b, rest, alpha, initial, p, p + 1, stretchCompliance * invDt2);
                if (j + 1 < ny) Add(a, b, rest, alpha, initial, p, p + nx, stretchCompliance * invDt2);
                if (i + 1 < nx && j + 1 < ny)
                {
                    Add(a, b, rest, alpha, initial, p, p + nx + 1, shearCompliance * invDt2);
                    Add(a, b, rest, alpha, initial, p + 1, p + nx, shearCompliance * invDt2);
                }
                if (i + 2 < nx) Add(a, b, rest, alpha, initial, p, p + 2, bendCompliance * invDt2);
                if (j + 2 < ny) Add(a, b, rest, alpha, initial, p, p + nx * 2, bendCompliance * invDt2);
            }

        _cA = a.ToArray();
        _cB = b.ToArray();
        _cRest = rest.ToArray();
        _cAlpha = alpha.ToArray();
        _cLambda = new float[_cA.Length];
        Reset();
    }

    static void Add(List<int> a, List<int> b, List<float> rest, List<float> alpha,
        Vector3[] pos, int ia, int ib, float alphaTilde)
    {
        float len = Vector3.Distance(pos[ia], pos[ib]);
        if (len < 1e-5f) return;
        a.Add(ia); b.Add(ib); rest.Add(len); alpha.Add(alphaTilde);
    }

    public void Reset()
    {
        for (int i = 0; i < Pos.Length; i++)
        {
            Pos[i] = _init[i];
            _prev[i] = _init[i];
            _vel[i] = Vector3.zero;
            _w[i] = 1f;
        }
        for (int i = 0; i < _cLambda.Length; i++) _cLambda[i] = 0f;
        _scale = 1f;
        HeldSteps = 0;
    }

    // One fixed substep.
    //  pins     : magic support points. Each gets inverse mass 0 and is placed
    //             exactly on its target, so constraints cannot drag it away.
    //             The list grows from the grabbed corner to the four corners to
    //             a distributed grid, which is what keeps the sheet readable
    //             while it is carried instead of collapsing into a ball.
    //  scale    : current uniform magic scale; rest lengths and the pre-solve
    //             contraction both use it so the sheet shrinks as one piece.
    //  flatWeight 0..1 projects the free vertices onto FlatTargets (the flatten
    //             constraint that erases wrinkles as the magic settles it).
    //  hardFlat : at the end of the beat the sheet must be exactly on the
    //             camera plane; every vertex is written to its target so the
    //             moving camera can never leave a gap at the frame edge.
    public void Step(Vector3 gravity, Vector3 wind, float flatWeight, float scale,
        bool hardFlat, int[] pinIdx, Vector3[] pinPos, int pinCount,
        int iterations = DefaultIterations)
    {
        if (scale < 1e-4f) scale = 1e-4f;
        float ratio = scale / _scale;
        if (ratio < 0.999999f || ratio > 1.000001f)
        {
            Vector3 c = Vector3.zero;
            for (int i = 0; i < Pos.Length; i++) c += Pos[i];
            c /= Pos.Length;
            for (int i = 0; i < Pos.Length; i++)
            {
                Pos[i] = c + (Pos[i] - c) * ratio;
                _prev[i] = c + (_prev[i] - c) * ratio;
                _vel[i] *= ratio;
            }
            _scale = scale;
        }

        float dt = Dt;
        float damp = 1f / (1f + _drag * dt);
        for (int i = 0; i < Pos.Length; i++)
        {
            _vel[i] = (_vel[i] + (gravity + wind) * dt) * damp;
            _prev[i] = Pos[i];
            Pos[i] += _vel[i] * dt;
            _w[i] = 1f;
        }

        if (pinIdx != null)
            for (int k = 0; k < pinCount; k++)
            {
                int i = pinIdx[k];
                _w[i] = 0f;
                Pos[i] = pinPos[k];
            }

        for (int c = 0; c < _cLambda.Length; c++) _cLambda[c] = 0f;

        for (int it = 0; it < iterations; it++)
        {
            for (int c = 0; c < _cA.Length; c++)
            {
                int ia = _cA[c], ib = _cB[c];
                float wa = _w[ia], wb = _w[ib];
                float wsum = wa + wb;
                if (wsum < 1e-8f) continue;
                Vector3 d = Pos[ib] - Pos[ia];
                float len = d.magnitude;
                if (len < 1e-6f) continue;
                float C = len - _cRest[c] * _scale;
                float alpha = _cAlpha[c];
                float dlambda = (-C - alpha * _cLambda[c]) / (wsum + alpha);
                _cLambda[c] += dlambda;
                Vector3 n = d * (1f / len);
                Pos[ia] -= n * (dlambda * wa);
                Pos[ib] += n * (dlambda * wb);
            }
            if (flatWeight > 0f)
            {
                float k = flatWeight / iterations;
                for (int i = 0; i < Pos.Length; i++)
                    if (_w[i] > 0f) Pos[i] = Vector3.Lerp(Pos[i], FlatTargets[i], k);
            }
        }

        if (hardFlat && FlatTargets != null)
            for (int i = 0; i < Pos.Length; i++) Pos[i] = FlatTargets[i];

        for (int i = 0; i < Pos.Length; i++) _vel[i] = (Pos[i] - _prev[i]) / dt;
        HeldSteps++;
    }

    // RMS deviation of the sheet from its best-fit plane, in metres. Used as a
    // real "flatness" acceptance value, not a visual guess.
    public float FlatnessRms(out Vector3 centroid)
        => FlatnessRmsOf(Pos, Nx, Ny, out centroid);

    // Same measurement for a position array that has no solver behind it
    // (the baked sheet), so diagnostics keep the identical acceptance value.
    public static float FlatnessRmsOf(Vector3[] pos, int nx, int ny, out Vector3 centroid)
    {
        centroid = Vector3.zero;
        for (int i = 0; i < pos.Length; i++) centroid += pos[i];
        centroid /= pos.Length;
        Vector3 normal = Vector3.zero;
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int p = j * nx + i;
                if (i + 1 < nx && j + 1 < ny)
                {
                    Vector3 e1 = pos[p + 1] - pos[p];
                    Vector3 e2 = pos[p + nx] - pos[p];
                    normal += Vector3.Cross(e1, e2);
                }
            }
        if (normal.sqrMagnitude < 1e-9f) normal = Vector3.up;
        normal.Normalize();
        float sum = 0f;
        for (int i = 0; i < pos.Length; i++)
        {
            float d = Vector3.Dot(pos[i] - centroid, normal);
            sum += d * d;
        }
        return Mathf.Sqrt(sum / pos.Length);
    }
}

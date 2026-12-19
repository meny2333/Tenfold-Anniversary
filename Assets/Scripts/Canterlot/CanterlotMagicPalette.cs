using UnityEngine;

// Level-wide energy colour. Alpha and brightness are separate controls; this
// palette never recolours photographs, gems, architecture or the white flash.
public static class CanterlotMagicPalette
{
    public static readonly Color Pink = new Color(1f, 128f / 255f, 191f / 255f, 1f);

    public static Color WithAlpha(float alpha) => new Color(Pink.r, Pink.g, Pink.b, alpha);

    // Pink hue at the material's original light level. The max channel is the
    // one number the old material used for its brightness, so scaling Pink by
    // it keeps the emission strength (PL_MagicEdge 0.85 stays 0.85, not 1).
    // Material colour get/set round-trips at ~1e-7 (SF2 reads 0.5499999 after
    // writing 0.55), so the strength is quantised to 1e-6: the rounded max maps
    // back to the same value and a second call writes the same colour.
    public static Color WithStrength(float strength, float alpha)
    {
        strength = Mathf.Round(strength * 1000000f) / 1000000f;
        return new Color(Pink.r * strength, Pink.g * strength, Pink.b * strength, alpha);
    }

    // Explicit energy-only allowlist. PL_ConjuredViolet is the road line, not
    // energy; SC_Glow_* is the M6 stone crack core (near-black albedo
    // 0.002/0.003/0.005, zero emission, visible 85.2-99.4 s in the statue
    // blocks) and Harmony_Gem/Rim are solid art: none belong in this list.
    public static bool IsEnergyMaterial(string name) =>
        name == "MO_HM_Aura" || name == "PL_MagicEdge" ||
        name == "SF2_QuillQuietMagic" || name == "SF4_StatueImpact" ||
        name == "VS_Harmony_Aura" || name == "VS_Harmony_Core" ||
        name == "D_Statue_BeamWhite" || name == "D_Statue_BeamViolet";

    // Called only when authoring/loading a listed material, never by a scene
    // scan in Update. Existing emission strength, opacity and texture survive:
    // only the hue moves to Pink, multiplied by the old max channel.
    public static bool Apply(Material material)
    {
        if (!material || !IsEnergyMaterial(material.name)) return false;
        bool beam = material.shader && material.shader.name == "DLMTP/StatueHarmonyBeam";
        if (material.HasProperty("_Color"))
        {
            Color old = material.GetColor("_Color");
            if (beam)
            {
                // The old HDR beam RGB *was* its light level; move it to the
                // independent intensity control once, then tint at unit
                // strength so the beam is not gained twice.
                material.SetFloat("_Intensity", Mathf.Max(material.GetFloat("_Intensity"),
                    old.maxColorComponent));
                material.SetColor("_Color", WithAlpha(old.a));
            }
            else if (old.maxColorComponent > 0f)
            {
                material.SetColor("_Color", WithStrength(old.maxColorComponent, old.a));
            }
        }
        if (material.HasProperty("_EmissionColor"))
        {
            Color old = material.GetColor("_EmissionColor");
            if (old.maxColorComponent > 0f)
                material.SetColor("_EmissionColor", WithStrength(old.maxColorComponent, old.a));
        }
        return true;
    }
}

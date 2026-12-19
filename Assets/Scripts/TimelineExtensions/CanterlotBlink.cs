using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

[Serializable]
public sealed class CanterlotShaderParameter : ParameterOverride<Shader> { }

// A local, seekable artistic accent. It never writes _CanterlotEV.
[Serializable]
[PostProcess(typeof(CanterlotBlinkRenderer), PostProcessEvent.AfterStack, "Canterlot/Two Frame Blink")]
public sealed class CanterlotBlink : PostProcessEffectSettings
{
    public FloatParameter white = new FloatParameter { value = 0 };
    public FloatParameter exposure = new FloatParameter { value = 0 };
    public CanterlotShaderParameter shader = new CanterlotShaderParameter();

    public override bool IsEnabledAndSupported(PostProcessRenderContext context)
    {
        return enabled.value && shader.value && (white.value > 0 || exposure.value > 0);
    }
}

public sealed class CanterlotBlinkRenderer : PostProcessEffectRenderer<CanterlotBlink>
{
    public override void Render(PostProcessRenderContext context)
    {
        var sheet = context.propertySheets.Get(settings.shader.value);
        sheet.properties.SetVector("_Pulse", new Vector4(settings.white.value, settings.exposure.value, 0, 0));
        context.command.BlitFullscreenTriangle(context.source, context.destination, sheet, 0);
    }
}

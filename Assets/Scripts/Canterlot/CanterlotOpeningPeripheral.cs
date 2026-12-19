using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

[Serializable]
public sealed class OpeningPeripheralShaderParameter : ParameterOverride<Shader> { }

// Opening-only post effect. The owning environment creates a global volume on
// the active Game camera's layer and drives its weight with the same exact
// [0,14) state machine as the exterior materials.
[Serializable]
[PostProcess(typeof(CanterlotOpeningPeripheralRenderer), PostProcessEvent.AfterStack,
    "Canterlot/Opening Peripheral Moon")]
public sealed class CanterlotOpeningPeripheral : PostProcessEffectSettings
{
    public OpeningPeripheralShaderParameter shader =
        new OpeningPeripheralShaderParameter();
    public FloatParameter intensity = new FloatParameter { value = 1f };
    public FloatParameter moonRim = new FloatParameter { value = 0.52f };
    public FloatParameter debugMode = new FloatParameter { value = 0f };
    public IntParameter cameraInstanceId = new IntParameter { value = 0 };
    public IntParameter cameraSceneHandle = new IntParameter { value = 0 };
    // Opening source frame 350 maps to 11.6333333s. The radial peripheral
    // blur ends there; the separate OpeningRefocus effect owns the fourth
    // segment's defocus-to-clear transition. The moon rim is not gated.
    public FloatParameter blurCutoff = new FloatParameter { value = 11.633333f };
    // -1 follows the authoritative director time. 0/1 are review-only forces.
    public FloatParameter blurGateOverride = new FloatParameter { value = -1f };

    public static float BlurGate(double time, float cutoff)
    {
        return time >= cutoff ? 0f : 1f;
    }

    public override bool IsEnabledAndSupported(PostProcessRenderContext context)
    {
        int cameraId = cameraInstanceId.value;
        var camera = context.camera;
        return enabled.value &&
               shader.value &&
               intensity.value > 0f &&
               cameraId != 0 &&
               camera &&
               camera.cameraType == CameraType.Game &&
               camera.GetInstanceID() == cameraId &&
               camera.gameObject.scene.IsValid() &&
               camera.gameObject.scene.isLoaded &&
               camera.gameObject.scene.handle == cameraSceneHandle.value;
    }
}

public sealed class CanterlotOpeningPeripheralRenderer :
    PostProcessEffectRenderer<CanterlotOpeningPeripheral>
{
    static readonly int BlurredTexId =
        Shader.PropertyToID("_CanterlotOpeningBlurredTex");
    static readonly int BlurredTexShaderId =
        Shader.PropertyToID("_BlurredTex");
    static readonly int BlurTempId =
        Shader.PropertyToID("_CanterlotOpeningBlurTemp");

    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render(PostProcessRenderContext context)
    {
        var sheet = context.propertySheets.Get(settings.shader.value);
        sheet.properties.SetVector(
            "_CameraDepthTexture_TexelSize",
            new Vector4(
                1f / context.width, 1f / context.height,
                context.width, context.height));
        sheet.properties.SetFloat("_PeripheralIntensity", settings.intensity.value);
        sheet.properties.SetFloat("_MoonRimStrength", settings.moonRim.value);
        sheet.properties.SetFloat("_DebugMode", settings.debugMode.value);
        float blurGate = settings.blurGateOverride.value >= 0f
            ? Mathf.Clamp01(settings.blurGateOverride.value)
            : BlurGateFromDirector(settings.blurCutoff.value);
        sheet.properties.SetFloat("_PeripheralBlurGate", blurGate);
        sheet.properties.SetVector(
            "_MoonRimColor", new Vector4(0.10f, 0.46f, 0.62f, 1f));

        var cmd = context.command;
        int width = Mathf.Max(1, context.width / 2);
        int height = Mathf.Max(1, context.height / 2);
        var blurTexel = new Vector4(1f / width, 1f / height, 0f, 0f);

        cmd.BeginSample("CanterlotOpeningPeripheral");
        context.GetScreenSpaceTemporaryRT(
            cmd, BlurTempId, 0, context.sourceFormat,
            RenderTextureReadWrite.Default, FilterMode.Bilinear, width, height);
        context.GetScreenSpaceTemporaryRT(
            cmd, BlurredTexId, 0, context.sourceFormat,
            RenderTextureReadWrite.Default, FilterMode.Bilinear, width, height);
        try
        {
            sheet.properties.SetVector("_BlurTexel", blurTexel);
            sheet.properties.SetVector("_BlurDirection", new Vector4(1f, 0f, 0f, 0f));
            cmd.BlitFullscreenTriangle(context.source, BlurTempId, sheet, 0);

            sheet.properties.SetVector("_BlurDirection", new Vector4(0f, 1f, 0f, 0f));
            cmd.BlitFullscreenTriangle(BlurTempId, BlurredTexId, sheet, 0);

            cmd.SetGlobalTexture(BlurredTexShaderId, BlurredTexId);
            cmd.BlitFullscreenTriangle(
                context.source, context.destination, sheet, 1);
        }
        finally
        {
            cmd.ReleaseTemporaryRT(BlurTempId);
            cmd.ReleaseTemporaryRT(BlurredTexId);
            cmd.EndSample("CanterlotOpeningPeripheral");
        }
    }

    static float BlurGateFromDirector(float cutoff)
    {
        return CanterlotOpeningPeripheral.BlurGate(
            CanterlotOpeningCameraTime.Current, cutoff);
    }
}

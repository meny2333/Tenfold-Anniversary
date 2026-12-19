using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

[Serializable]
public sealed class OpeningRefocusShaderParameter : ParameterOverride<Shader> { }

// Opening-only screen-space defocus. This is deliberately independent from the
// peripheral moon effect: the fourth opening segment keeps this effect while
// the peripheral radial blur is gated off at c3.
[Serializable]
[PostProcess(typeof(CanterlotOpeningRefocusRenderer), PostProcessEvent.AfterStack,
    "Canterlot/Opening Refocus")]
public sealed class CanterlotOpeningRefocus : PostProcessEffectSettings
{
    public OpeningRefocusShaderParameter shader =
        new OpeningRefocusShaderParameter();
    public FloatParameter intensity = new FloatParameter { value = 0f };
    public FloatParameter blurSizePixels = new FloatParameter { value = 11f };
    public FloatParameter debugMode = new FloatParameter { value = 0f };

    public override bool IsEnabledAndSupported(PostProcessRenderContext context)
    {
        var camera = context.camera;
        return enabled.value &&
               shader.value &&
               intensity.value > 0f &&
               camera &&
               camera.cameraType == CameraType.Game &&
               camera.CompareTag("MainCamera") &&
               IsOpeningCamera(camera);
    }

    static bool IsOpeningCamera(Camera camera)
    {
        // Legacy pre-migration scenes render directly from CamFollow. After the
        // Cinemachine migration that source camera is disabled and
        // CM_OutputCamera renders the Brain's resolved pose, so only the live
        // bridge's own output camera is allowed in addition to the legacy name.
        if (camera.name == "CamFollow") return true;
        var bridge = CanterlotCinemachineCameraBridge.Active;
        return bridge && bridge.IsBoundOutputCamera(camera);
    }
}

public sealed class CanterlotOpeningRefocusRenderer :
    PostProcessEffectRenderer<CanterlotOpeningRefocus>
{
    static readonly int BlurredTexId =
        Shader.PropertyToID("_CanterlotOpeningRefocusBlurredTex");
    static readonly int BlurredTexShaderId =
        Shader.PropertyToID("_BlurredTex");
    static readonly int BlurTempId =
        Shader.PropertyToID("_CanterlotOpeningRefocusTemp");

    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.None;
    }

    public override void Render(PostProcessRenderContext context)
    {
        float intensity = Mathf.Clamp01(settings.intensity.value);
        if (intensity <= 0f) return;

        var sheet = context.propertySheets.Get(settings.shader.value);
        int width = Mathf.Max(1, context.width / 2);
        int height = Mathf.Max(1, context.height / 2);
        // 11 source pixels at half resolution, spread over the six-tap
        // separable kernel used by the opening peripheral shader.
        float texelScale = Mathf.Max(0.25f, settings.blurSizePixels.value) / 12f;
        var blurTexel = new Vector4(
            texelScale / width, texelScale / height, 0f, 0f);

        var cmd = context.command;
        cmd.BeginSample("CanterlotOpeningRefocus");
        context.GetScreenSpaceTemporaryRT(
            cmd, BlurTempId, 0, context.sourceFormat,
            RenderTextureReadWrite.Default, FilterMode.Bilinear, width, height);
        context.GetScreenSpaceTemporaryRT(
            cmd, BlurredTexId, 0, context.sourceFormat,
            RenderTextureReadWrite.Default, FilterMode.Bilinear, width, height);
        try
        {
            sheet.properties.SetVector("_BlurTexel", blurTexel);
            sheet.properties.SetVector(
                "_BlurDirection", new Vector4(1f, 0f, 0f, 0f));
            cmd.BlitFullscreenTriangle(context.source, BlurTempId, sheet, 0);

            sheet.properties.SetVector(
                "_BlurDirection", new Vector4(0f, 1f, 0f, 0f));
            cmd.BlitFullscreenTriangle(BlurTempId, BlurredTexId, sheet, 0);

            cmd.SetGlobalTexture(BlurredTexShaderId, BlurredTexId);
            sheet.properties.SetFloat("_RefocusIntensity", intensity);
            cmd.BlitFullscreenTriangle(
                context.source, context.destination, sheet, 1);
        }
        finally
        {
            cmd.ReleaseTemporaryRT(BlurTempId);
            cmd.ReleaseTemporaryRT(BlurredTexId);
            cmd.EndSample("CanterlotOpeningRefocus");
        }
    }
}

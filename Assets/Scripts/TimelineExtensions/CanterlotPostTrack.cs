using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.Timeline;

namespace DancingLineFanmade.Timeline
{
    public sealed class CanterlotPostBehaviour : PlayableBehaviour
    {
        public AnimationCurve white, exposure, bloom, focus, focalLength;
        public bool depthOfField;
        public float start, end, aperture;
    }

    public sealed class CanterlotPostMixer : PlayableBehaviour
    {
        PostProcessVolume volume;

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            volume = playerData as PostProcessVolume;
            if (!volume) return;
            // Always write the neutral state, including reverse/random seeks.
            volume.weight = 0;
            for (int i = 0; i < playable.GetInputCount(); i++)
            {
                if (playable.GetInputWeight(i) <= 0) continue;
                var input = (ScriptPlayable<CanterlotPostBehaviour>)playable.GetInput(i);
                var b = input.GetBehaviour();
                float time = (float)input.GetTime();
                if (time < b.start || time >= b.end) continue;
                volume.weight = 1;
                var profile = volume.profile;
                if (b.depthOfField)
                {
                    if (!profile.TryGetSettings(out DepthOfField dof)) continue;
                    dof.enabled.Override(true);
                    dof.focusDistance.Override(Mathf.Max(.1f, b.focus.Evaluate(time)));
                    dof.focalLength.Override(Mathf.Clamp(b.focalLength.Evaluate(time), 1, 300));
                    dof.aperture.Override(b.aperture);
                }
                else
                {
                    if (profile.TryGetSettings(out CanterlotBlink blink))
                    {
                        blink.white.Override(b.white.Evaluate(time));
                        blink.exposure.Override(b.exposure.Evaluate(time));
                    }
                    if (profile.TryGetSettings(out Bloom bloom))
                    {
                        float value = b.bloom.Evaluate(time);
                        bloom.intensity.Override(value);
                        bloom.enabled.Override(value > 0);
                    }
                }
            }
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            if (volume) volume.weight = 0;
        }
    }

    [TrackBindingType(typeof(PostProcessVolume))]
    [TrackClipType(typeof(CanterlotPostClip))]
    [TrackColor(.8f, .78f, .6f)]
    public sealed class CanterlotPostTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return ScriptPlayable<CanterlotPostMixer>.Create(graph, inputCount);
        }
    }
}

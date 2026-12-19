using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace DancingLineFanmade.Timeline
{
    public class GlobalFloatBehaviour : PlayableBehaviour
    {
        public string property;
        public AnimationCurve curve;
    }

    public class GlobalFloatMixer : PlayableBehaviour
    {
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            int count = playable.GetInputCount();
            for (int i = 0; i < count; i++)
            {
                if (playable.GetInputWeight(i) <= 0f) continue;
                var behaviour = ((ScriptPlayable<GlobalFloatBehaviour>)playable.GetInput(i)).GetBehaviour();
                if (behaviour == null || string.IsNullOrEmpty(behaviour.property)) continue;
                float value = behaviour.curve != null ? behaviour.curve.Evaluate((float)playable.GetInput(i).GetTime()) : 0f;
                Shader.SetGlobalFloat(behaviour.property, value);
            }
        }
    }

    [TrackClipType(typeof(GlobalFloatClip))]
    [TrackColor(0.90f, 0.60f, 0.20f)]
    public class GlobalFloatTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return ScriptPlayable<GlobalFloatMixer>.Create(graph, inputCount);
        }
    }
}

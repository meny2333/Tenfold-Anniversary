using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace DancingLineFanmade.Timeline
{
    [Serializable]
    public class MaterialFloatEntry
    {
        public Material material;
        public string property = "_Value";
        public AnimationCurve curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        public bool clampZero = true;
    }

    public class MaterialFloatBehaviour : PlayableBehaviour
    {
        public MaterialFloatEntry[] entries;
    }

    public class MaterialFloatMixer : PlayableBehaviour
    {
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            int count = playable.GetInputCount();
            for (int i = 0; i < count; i++)
            {
                if (playable.GetInputWeight(i) <= 0f) continue;
                var behaviour = ((ScriptPlayable<MaterialFloatBehaviour>)playable.GetInput(i)).GetBehaviour();
                if (behaviour == null || behaviour.entries == null) continue;
                float time = (float)playable.GetInput(i).GetTime();
                for (int e = 0; e < behaviour.entries.Length; e++)
                {
                    var entry = behaviour.entries[e];
                    if (!entry.material || string.IsNullOrEmpty(entry.property)) continue;
                    float value = entry.curve != null ? entry.curve.Evaluate(time) : 0f;
                    if (entry.clampZero) value = Mathf.Max(0f, value);
                    if (entry.material.HasProperty(entry.property)) entry.material.SetFloat(entry.property, value);
                }
            }
        }
    }

    [TrackClipType(typeof(MaterialFloatClip))]
    [TrackColor(0.25f, 0.55f, 0.90f)]
    public class MaterialFloatTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return ScriptPlayable<MaterialFloatMixer>.Create(graph, inputCount);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.Playables;

namespace DancingLineFanmade.Timeline
{
    /// <summary>
    /// Animation-track style clip for global shader floats (for example color-grading
    /// exposure). Mirrors Unity's Time Dilation custom track sample: a clip curve is
    /// applied by the track mixer without any scene-side driver component.
    /// </summary>
    [Serializable]
    public class GlobalFloatClip : PlayableAsset
    {
        public string property = "_GlobalFloat";
        public AnimationCurve curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<GlobalFloatBehaviour>.Create(graph);
            var behaviour = playable.GetBehaviour();
            behaviour.property = property;
            behaviour.curve = curve;
            return playable;
        }
    }
}

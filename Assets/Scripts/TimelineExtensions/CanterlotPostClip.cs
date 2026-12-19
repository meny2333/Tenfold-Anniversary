using UnityEngine;
using UnityEngine.Playables;

namespace DancingLineFanmade.Timeline
{
    public sealed class CanterlotPostClip : PlayableAsset
    {
        public AnimationCurve white = AnimationCurve.Constant(0, 190, 0);
        public AnimationCurve exposure = AnimationCurve.Constant(0, 190, 0);
        public AnimationCurve bloom = AnimationCurve.Constant(0, 190, 0);
        public AnimationCurve focus = AnimationCurve.Constant(0, 190, 10000);
        public AnimationCurve focalLength = AnimationCurve.Constant(0, 190, 30);
        public bool depthOfField;
        public float start, end = 190, aperture = 8;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<CanterlotPostBehaviour>.Create(graph);
            var b = playable.GetBehaviour();
            b.white = white; b.exposure = exposure; b.bloom = bloom;
            b.focus = focus; b.focalLength = focalLength;
            b.depthOfField = depthOfField; b.start = start; b.end = end; b.aperture = aperture;
            return playable;
        }
    }

}

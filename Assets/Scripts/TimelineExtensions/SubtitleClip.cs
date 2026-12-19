using UnityEngine;
using UnityEngine.Playables;

namespace DancingLineFanmade.Timeline
{
    public class SubtitleBehaviour : PlayableBehaviour { }

    public class SubtitleClip : PlayableAsset
    {
        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            return ScriptPlayable<SubtitleBehaviour>.Create(graph);
        }
    }
}

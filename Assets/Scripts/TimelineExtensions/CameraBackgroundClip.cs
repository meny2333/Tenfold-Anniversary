using UnityEngine;
using UnityEngine.Playables;

namespace DancingLineFanmade.Timeline
{
    public class CameraBackgroundClip : PlayableAsset
    {
        public Color color = new Color(38f / 255f, 46f / 255f, 68f / 255f);

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<CameraBackgroundBehaviour>.Create(graph);
            playable.GetBehaviour().color = color;
            return playable;
        }
    }
}

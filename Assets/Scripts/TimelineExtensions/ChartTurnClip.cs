using System;
using UnityEngine;
using UnityEngine.Playables;

namespace DancingLineFanmade.Timeline
{
    /// <summary>
    /// Chart clip: an ordered list of corner positions. The track mixer turns the
    /// template player when it reaches each corner (position based, so it survives
    /// low frame rates where physics triggers are tunnelled).
    /// </summary>
    [Serializable]
    public class ChartTurnClip : PlayableAsset
    {
        public Vector3[] corners = new Vector3[0];
        public float radius = 2.5f;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<ChartTurnBehaviour>.Create(graph);
            var behaviour = playable.GetBehaviour();
            behaviour.corners = corners;
            behaviour.radius = radius;
            return playable;
        }
    }
}

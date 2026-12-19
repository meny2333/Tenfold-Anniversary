using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using DancingLineFanmade.Level;

namespace DancingLineFanmade.Timeline
{
    [Serializable]
    public class ChartTurnBehaviour : PlayableBehaviour
    {
        public Vector3[] corners;
        public float radius = 2.5f;
    }

    public class ChartTurnMixer : PlayableBehaviour
    {
        int index;

        public override void OnGraphStart(Playable playable) { index = 0; }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (playable.GetInputCount() == 0) return;
            var b = ((ScriptPlayable<ChartTurnBehaviour>)playable.GetInput(0)).GetBehaviour();
            if (b == null || b.corners == null || b.corners.Length == 0) return;
            var player = Player.Instance;
            if (!player) return;
            var pos = player.transform.position;
            // Turn on the corner plane rather than by radius: frame-rate independent and
            // it does not cut the corner (turning early walks the player off the road).
            while (index < b.corners.Length)
            {
                Vector3 dir = index > 0
                    ? (b.corners[index] - b.corners[index - 1]).normalized
                    : player.transform.forward;
                float remaining = Vector3.Dot(b.corners[index] - pos, dir);
                float passed = -remaining;
                if (remaining > 0.05f) break;
                // turn even if the frame stepped past the corner; skipping would send the
                // player straight through the next wall/edge
                player.Turn();
                index++;
                pos = player.transform.position;
            }
        }
    }

    [TrackClipType(typeof(ChartTurnClip))]
    [TrackColor(0.20f, 0.80f, 0.40f)]
    public class ChartTurnTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return ScriptPlayable<ChartTurnMixer>.Create(graph, inputCount);
        }
    }
}

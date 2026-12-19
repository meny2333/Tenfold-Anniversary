using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace DancingLineFanmade.Timeline
{
    public class SubtitleMixer : PlayableBehaviour
    {
        CanterlotSubtitles presenter;
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            presenter = playerData as CanterlotSubtitles;
            if (!presenter) return;
            for (int i = 0; i < playable.GetInputCount(); i++)
            {
                if (playable.GetInputWeight(i) <= 0) continue;
                presenter.DisplayAt(playable.GetInput(i).GetTime());
                return;
            }
            presenter.DisplayAt(-1);
        }
        public override void OnPlayableDestroy(Playable playable)
        {
            if (presenter) presenter.DisplayAt(-1);
        }
    }

    [TrackClipType(typeof(SubtitleClip))]
    [TrackBindingType(typeof(CanterlotSubtitles))]
    [TrackColor(.95f, .5f, .65f)]
    public class SubtitleTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            return ScriptPlayable<SubtitleMixer>.Create(graph, inputCount);
        }
    }
}

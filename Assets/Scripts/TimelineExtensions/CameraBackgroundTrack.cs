using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using System.Linq;

namespace DancingLineFanmade.Timeline
{
    public class CameraBackgroundBehaviour : PlayableBehaviour
    {
        public Color color;
    }

    public class CameraBackgroundMixer : PlayableBehaviour
    {
        Camera camera;
        Camera[] cameras;
        CameraClearFlags[] originalFlags;
        Color[] originalColors;

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var boundCamera = playerData as Camera;
            if (!boundCamera) return;
            if (camera != boundCamera)
            {
                Restore();
                camera = boundCamera;
                var set = camera.GetComponent<CameraBackgroundSet>();
                cameras = set && set.cameras != null && set.cameras.Length > 0
                    ? set.cameras.Where(c => c).Distinct().ToArray()
                    : new[] { camera };
                originalFlags = cameras.Select(c => c.clearFlags).ToArray();
                originalColors = cameras.Select(c => c.backgroundColor).ToArray();
            }
            for (int index = 0; index < playable.GetInputCount(); index++)
            {
                if (playable.GetInputWeight(index) <= 0f) continue;
                var behaviour = ((ScriptPlayable<CameraBackgroundBehaviour>)playable.GetInput(index)).GetBehaviour();
                foreach (var target in cameras)
                {
                    target.clearFlags = CameraClearFlags.SolidColor;
                    target.backgroundColor = behaviour.color;
                }
                return;
            }
            Restore();
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            Restore();
        }

        void Restore()
        {
            if (!camera) return;
            for (int i = 0; i < cameras.Length; i++)
            {
                if (!cameras[i]) continue;
                cameras[i].clearFlags = originalFlags[i];
                cameras[i].backgroundColor = originalColors[i];
            }
        }
    }

    [TrackClipType(typeof(CameraBackgroundClip))]
    [TrackBindingType(typeof(Camera))]
    [TrackColor(0.20f, 0.30f, 0.45f)]
    public class CameraBackgroundTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject owner, int inputCount)
        {
            return ScriptPlayable<CameraBackgroundMixer>.Create(graph, inputCount);
        }
    }
}

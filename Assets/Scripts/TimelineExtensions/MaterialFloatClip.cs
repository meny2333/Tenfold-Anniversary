using System;
using UnityEngine;
using UnityEngine.Playables;

namespace DancingLineFanmade.Timeline
{
    /// <summary>
    /// Animation-track style clip for material floats. Unity's Animator cannot write
    /// material properties, so this clip carries its own curves and the track mixer
    /// applies them while the clip is active.
    /// </summary>
    [Serializable]
    public class MaterialFloatClip : PlayableAsset
    {
        public MaterialFloatEntry[] entries = new MaterialFloatEntry[0];

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<MaterialFloatBehaviour>.Create(graph);
            playable.GetBehaviour().entries = entries;
            return playable;
        }
    }
}

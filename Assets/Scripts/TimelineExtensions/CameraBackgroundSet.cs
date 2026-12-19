using UnityEngine;

namespace DancingLineFanmade.Timeline
{
    // One Timeline background track can drive both cameras in a hard-cut pair.
    public sealed class CameraBackgroundSet : MonoBehaviour
    {
        public Camera[] cameras;
    }
}

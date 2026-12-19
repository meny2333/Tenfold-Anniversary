using UnityEngine;

[DisallowMultipleComponent]
public sealed class ScreenBlinkDemoOrbit : MonoBehaviour
{
    [SerializeField] private Vector3 axis = new Vector3(0.15f, 1f, 0.08f);
    [SerializeField] private float degreesPerSecond = 22f;

    private void Update()
    {
        if (!Application.isPlaying || axis.sqrMagnitude < 0.0001f)
            return;
        transform.Rotate(axis.normalized, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}

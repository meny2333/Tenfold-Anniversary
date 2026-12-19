using UnityEngine;

[DisallowMultipleComponent]
public sealed class PonyMagicDemoOrbit : MonoBehaviour
{
    [SerializeField] private Vector3 axis = new Vector3(0.12f, 1f, 0.08f);
    [SerializeField] private float degreesPerSecond = 18f;

    private void Update()
    {
        if (axis.sqrMagnitude > 0.0001f)
        {
            transform.Rotate(axis.normalized, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}

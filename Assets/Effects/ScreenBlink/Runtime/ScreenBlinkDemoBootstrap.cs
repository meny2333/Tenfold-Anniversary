using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Demo-only scene bootstrap. It creates a compact lit corridor at runtime so
/// the saved scene stays small; the blink effect itself is owned by
/// ScreenBlinkController and is active in edit mode before Play.
/// </summary>
[DisallowMultipleComponent]
public sealed class ScreenBlinkDemoBootstrap : MonoBehaviour
{
    [SerializeField] private ScreenBlinkController controller;
    [SerializeField] private bool buildEnvironment = true;

    private void Awake()
    {
        if (controller == null)
            controller = FindAnyObjectByType<ScreenBlinkController>();
        BuildNow();
    }

    /// <summary>Also callable by the editor review so Camera.Render sees the demo set.</summary>
    public void BuildNow()
    {
        if (!buildEnvironment || GameObject.Find("Demo Environment") != null)
            return;
        BuildEnvironment();
    }

    private static void BuildEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.04f, 0.05f, 0.08f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 10f;
        RenderSettings.fogEndDistance = 34f;
        RenderSettings.fogColor = new Color(0.012f, 0.016f, 0.028f);
        RenderSettings.reflectionIntensity = 0.35f;

        Material floor = MakeMaterial("Demo Floor", new Color(0.10f, 0.075f, 0.05f),
            0.08f, 0.62f);
        Material wall = MakeMaterial("Demo Wall", new Color(0.035f, 0.045f, 0.065f),
            0.15f, 0.28f);
        Material rib = MakeMaterial("Demo Rib", new Color(0.11f, 0.08f, 0.055f),
            0.30f, 0.50f);
        Material pedestal = MakeMaterial("Demo Pedestal", new Color(0.025f, 0.03f, 0.045f),
            0.55f, 0.72f);
        Material metal = MakeMaterial("Demo Metal", new Color(0.16f, 0.18f, 0.22f),
            0.88f, 0.86f);
        Material amber = MakeEmissive("Demo Amber", new Color(1f, 0.42f, 0.10f) * 2.6f);
        Material cyan = MakeEmissive("Demo Cyan", new Color(0.10f, 0.68f, 1f) * 2.2f);
        Material portal = MakeEmissive("Demo Portal", new Color(1f, 0.76f, 0.44f) * 3.6f);

        GameObject root = new GameObject("Demo Environment");
        Transform t = root.transform;
        AddCube(t, "Floor", new Vector3(0f, -0.1f, 5f),
            new Vector3(10f, 0.2f, 30f), floor);
        AddCube(t, "Ceiling", new Vector3(0f, 4.8f, 5f),
            new Vector3(10f, 0.15f, 30f), wall);
        AddCube(t, "Wall L", new Vector3(-5f, 2.35f, 5f),
            new Vector3(0.25f, 4.8f, 30f), wall);
        AddCube(t, "Wall R", new Vector3(5f, 2.35f, 5f),
            new Vector3(0.25f, 4.8f, 30f), wall);
        AddCube(t, "End Wall", new Vector3(0f, 2.35f, 19.8f),
            new Vector3(10.2f, 4.8f, 0.3f), wall);

        for (int i = 0; i < 6; i++)
        {
            float z = -5f + i * 4f;
            AddCube(t, "Rib L " + i, new Vector3(-4.7f, 2.3f, z),
                new Vector3(0.42f, 4.6f, 0.35f), rib);
            AddCube(t, "Rib R " + i, new Vector3(4.7f, 2.3f, z),
                new Vector3(0.42f, 4.6f, 0.35f), rib);
            AddCube(t, "Beam " + i, new Vector3(0f, 4.58f, z),
                new Vector3(9.4f, 0.18f, 0.25f), rib);
            AddCube(t, "Amber L " + i, new Vector3(-4.46f, 2.25f, z),
                new Vector3(0.035f, 3.6f, 0.045f), amber);
            AddCube(t, "Amber R " + i, new Vector3(4.46f, 2.25f, z),
                new Vector3(0.035f, 3.6f, 0.045f), amber);
        }

        AddCube(t, "Floor Guide L", new Vector3(-0.7f, 0.012f, 5f),
            new Vector3(0.045f, 0.02f, 29f), cyan);
        AddCube(t, "Floor Guide R", new Vector3(0.7f, 0.012f, 5f),
            new Vector3(0.045f, 0.02f, 29f), cyan);

        AddCube(t, "Pedestal Base", new Vector3(0f, 0.12f, 0f),
            new Vector3(1.8f, 0.24f, 1.8f), pedestal);
        AddCube(t, "Pedestal Stem", new Vector3(0f, 0.72f, 0f),
            new Vector3(0.65f, 1.1f, 0.65f), pedestal);
        AddCube(t, "Pedestal Top", new Vector3(0f, 1.32f, 0f),
            new Vector3(1.95f, 0.12f, 1.95f), pedestal);
        AddCylinder(t, "Pedestal Ring", new Vector3(0f, 1.4f, 0f),
            Quaternion.identity, new Vector3(1.45f, 0.025f, 1.45f), cyan);
        GameObject hero = AddCube(t, "Hero Cube", new Vector3(0f, 1.86f, 0f),
            new Vector3(0.62f, 0.62f, 0.62f), metal);
        hero.AddComponent<ScreenBlinkDemoOrbit>();

        AddCylinder(t, "Portal Rim", new Vector3(0f, 2.5f, 19.55f),
            Quaternion.Euler(90f, 0f, 0f), new Vector3(4.7f, 0.06f, 4.7f), pedestal);
        AddCylinder(t, "Portal Disk", new Vector3(0f, 2.5f, 19.42f),
            Quaternion.Euler(90f, 0f, 0f), new Vector3(4.2f, 0.04f, 4.2f), portal);

        AddSphere(t, "Warm Orb", new Vector3(-3.3f, 2.8f, 7f),
            Vector3.one * 0.55f, amber);
        AddSphere(t, "Metal Orb", new Vector3(3.4f, 3.1f, 12f),
            Vector3.one * 0.7f, metal);
        AddSphere(t, "Cyan Orb", new Vector3(-3.5f, 1.6f, 15f),
            Vector3.one * 0.45f, cyan);

        GameObject key = new GameObject("Key Light");
        Light directional = key.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.55f, 0.68f, 1f);
        directional.intensity = 0.45f;
        directional.shadows = LightShadows.Soft;
        key.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

        AddPointLight(t, "Warm Entry", new Vector3(0f, 3.6f, -4f),
            new Color(1f, 0.52f, 0.22f), 4.5f, 11f);
        AddPointLight(t, "Cool Mid", new Vector3(0f, 3.6f, 5f),
            new Color(0.18f, 0.62f, 1f), 3.5f, 10f);
        AddPointLight(t, "Portal Glow", new Vector3(0f, 2.5f, 17.5f),
            new Color(1f, 0.66f, 0.35f), 5.5f, 10f);
        AddPointLight(t, "Pedestal Glow", new Vector3(0f, 2.6f, 0f),
            new Color(0.2f, 0.75f, 1f), 2.8f, 6f);
    }

    private static Material MakeMaterial(string name, Color color, float metallic, float smoothness)
    {
        Material material = new Material(Shader.Find("Standard")) { name = name };
        material.color = color;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        return material;
    }

    private static Material MakeEmissive(string name, Color emission)
    {
        Material material = MakeMaterial(name, Color.black, 0f, 0.5f);
        material.SetColor("_EmissionColor", emission);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return material;
    }

    private static GameObject AddCube(Transform parent, string name, Vector3 position,
        Vector3 scale, Material material)
    {
        return AddPrimitive(parent, PrimitiveType.Cube, name, position, Quaternion.identity,
            scale, material);
    }

    private static GameObject AddCylinder(Transform parent, string name, Vector3 position,
        Quaternion rotation, Vector3 scale, Material material)
    {
        return AddPrimitive(parent, PrimitiveType.Cylinder, name, position, rotation, scale,
            material);
    }

    private static GameObject AddSphere(Transform parent, string name, Vector3 position,
        Vector3 scale, Material material)
    {
        return AddPrimitive(parent, PrimitiveType.Sphere, name, position, Quaternion.identity,
            scale, material);
    }

    private static GameObject AddPrimitive(Transform parent, PrimitiveType type, string name,
        Vector3 position, Quaternion rotation, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
        {
            if (Application.isPlaying)
                Destroy(collider);
            else
                DestroyImmediate(collider);
        }
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        return go;
    }

    private static void AddPointLight(Transform parent, string name, Vector3 position,
        Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }
}

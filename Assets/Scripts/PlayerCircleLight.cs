using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PlayerCircleLight : MonoBehaviour
{
    private Light2D playerLight;
    private TimeOfDayLighting timeOfDayLighting;
    private int nightStartsAt = 20;
    private int morningStartsAt = 5;
    private float darknessThreshold = 0.45f;

    public void Configure(Color color, float intensity, float innerRadius, float outerRadius,
        int nightStartHour, int morningStartHour, float darkThreshold)
    {
        nightStartsAt = Mathf.Clamp(nightStartHour, 0, 23);
        morningStartsAt = Mathf.Clamp(morningStartHour, 0, 23);
        darknessThreshold = Mathf.Max(0f, darkThreshold);

        if (playerLight == null)
            CreateLight();

        playerLight.color = color;
        playerLight.intensity = Mathf.Max(0f, intensity);
        playerLight.pointLightInnerRadius = Mathf.Max(0f, innerRadius);
        playerLight.pointLightOuterRadius = Mathf.Max(innerRadius, outerRadius);
    }

    private void Awake()
    {
        CreateLight();
        timeOfDayLighting = FindFirstObjectByType<TimeOfDayLighting>();
    }

    private void CreateLight()
    {
        if (playerLight != null) return;

        GameObject lightObject = new GameObject("Player Circle Light");
        lightObject.transform.SetParent(transform, false);
        playerLight = lightObject.AddComponent<Light2D>();
        playerLight.lightType = Light2D.LightType.Point;
        playerLight.blendStyleIndex = 0;
        playerLight.shadowsEnabled = false;
        playerLight.intensity = 0f;
    }

    private void Update()
    {
        if (playerLight == null) return;

        int hour = GameTimeManager.Instance != null ? GameTimeManager.Instance.CurrentHour : 12;
        bool isNight = hour >= nightStartsAt || hour < morningStartsAt;
        bool isDark = timeOfDayLighting != null
            && timeOfDayLighting.CurrentIntensity <= darknessThreshold;
        playerLight.enabled = isNight || isDark;
    }
}
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Light2D))]
public class TimeOfDayLighting : MonoBehaviour
{
    [Header("Mulai Setiap Fase")]
    [FormerlySerializedAs("dawnStartsAt")]
    [SerializeField, Range(0, 23)] private int morningStartsAt = 5;
    [FormerlySerializedAs("fullDaylightAt")]
    [SerializeField, Range(0, 23)] private int dayStartsAt = 7;
    [FormerlySerializedAs("sunsetStartsAt")]
    [SerializeField, Range(0, 23)] private int eveningStartsAt = 17;
    [SerializeField, Range(0, 23)] private int nightStartsAt = 20;
    [SerializeField, Range(0, 23)] private int midnightStartsAt = 23;
    [SerializeField, Min(0f)] private float transitionMinutes = 30f;

    [Header("Warna dan Intensitas per Fase")]
    [SerializeField] private Color morningColor = new Color(1f, 0.78f, 0.58f);
    [SerializeField, Min(0f)] private float morningIntensity = 0.85f;
    [SerializeField] private Color dayColor = Color.white;
    [SerializeField, Min(0f)] private float dayIntensity = 1f;
    [SerializeField] private Color eveningColor = new Color(1f, 0.58f, 0.35f);
    [SerializeField, Min(0f)] private float eveningIntensity = 0.7f;
    [SerializeField] private Color nightColor = new Color(0.48f, 0.58f, 0.85f);
    [SerializeField, Min(0f)] private float nightIntensity = 0.25f;
    [SerializeField] private Color midnightColor = new Color(0.3f, 0.36f, 0.62f);
    [SerializeField, Min(0f)] private float midnightIntensity = 0.15f;

    private Light2D globalLight;
    public float CurrentIntensity => globalLight != null ? globalLight.intensity : 1f;

    private void Awake()
    {
        globalLight = GetComponent<Light2D>();
    }

    private void OnEnable()
    {
        GameTimeManager.OnTimeChanged += HandleTimeChanged;

        if (GameTimeManager.Instance != null)
        {
            GameTimeManager time = GameTimeManager.Instance;
            HandleTimeChanged(time.CurrentDay, time.CurrentHour, time.CurrentMinute);
        }
    }

    private void OnDisable()
    {
        GameTimeManager.OnTimeChanged -= HandleTimeChanged;
    }

    private void HandleTimeChanged(int day, int hour, int minute)
    {
        if (globalLight == null) return;

        float time = hour + minute / 60f;
        if (time < morningStartsAt)
            time += 24f;

        int[] phaseStarts = { morningStartsAt, dayStartsAt, eveningStartsAt, nightStartsAt, midnightStartsAt };
        Color[] phaseColors = { morningColor, dayColor, eveningColor, nightColor, midnightColor };
        float[] phaseIntensities = { morningIntensity, dayIntensity, eveningIntensity, nightIntensity, midnightIntensity };

        int currentPhase = phaseStarts.Length - 1;
        for (int i = 0; i < phaseStarts.Length; i++)
        {
            if (phaseStarts[i] <= time)
                currentPhase = i;
        }

        float phaseElapsedMinutes = (time - phaseStarts[currentPhase]) * 60f;
        float blend = transitionMinutes > 0f
            ? Mathf.Clamp01(phaseElapsedMinutes / transitionMinutes)
            : 1f;
        int previousPhase = (currentPhase + phaseStarts.Length - 1) % phaseStarts.Length;

        globalLight.color = Color.Lerp(phaseColors[previousPhase], phaseColors[currentPhase], blend);
        globalLight.intensity = Mathf.Lerp(phaseIntensities[previousPhase], phaseIntensities[currentPhase], blend);
    }
}
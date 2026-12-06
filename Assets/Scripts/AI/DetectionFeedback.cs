using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DetectionFeedback : MonoBehaviour
{
    [Header("Постобработка")]
    [SerializeField] private Volume volume;

    [Tooltip("Интенсивность виньетки")]
    [SerializeField, Range(0f, 1f)] private float maxVignette = 0.45f;

    [SerializeField] private Color vignetteColor = Color.black;

    [SerializeField, Range(-100f, 0f)] private float maxDesaturation = -40f;

    [Header("Сердцебиение")]
    [SerializeField] private AudioSource heartbeat;

    [SerializeField, Range(0f, 1f)] private float maxVolume = 0.8f;
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.4f;

    [Header("Плавность")]
    [SerializeField] private float riseSpeed = 0.8f;
    [SerializeField] float fadeSpeed = 1.5f;

    [SerializeField] private float shownDebug;

    private Vignette vignette;
    private ColorAdjustments colorAdjustments;
    private float shown;

    private void Start()
    {
        if (volume != null)
        {
            volume.profile.TryGet(out vignette);
            volume.profile.TryGet(out colorAdjustments);

            if (vignette == null)
                Debug.LogWarning("Нет Vignette");
            if (colorAdjustments == null)
                Debug.LogWarning("Нет ColorAdjustments");
        }

        if (heartbeat != null)
        {
            heartbeat.loop = true;
            heartbeat.volume = 0f;
            heartbeat.Play();
        }
    }

    private void Update()
    {
        float target = GetHighestValue();
        float speed = target > shown ? riseSpeed : fadeSpeed;
        shown = Mathf.MoveTowards(shown, target, speed * Time.deltaTime);
        shownDebug = shown;
        ApplyEffects(shown);
    }

    private float GetHighestValue()
    {
        float highest = 0f;
        foreach (DetectionMeter meter in DetectionMeter.All)
        {
            if (meter != null && meter.Value > highest) highest = meter.Value;
        }
        return highest;
    }

    private void ApplyEffects(float value)
    {
        if (vignette != null)
        {
            vignette.intensity.Override(value * maxVignette);
            vignette.color.Override(vignetteColor);
        }

        if (colorAdjustments != null)
            colorAdjustments.saturation.Override(value * maxDesaturation);

        if (heartbeat != null)
        {
            float curve = value * value;
            heartbeat.volume = curve * maxVolume;
            heartbeat.pitch = Mathf.Lerp(minPitch, maxPitch, value);
        }
    }
}

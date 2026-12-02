
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class MadnessScreenFeedback : MonoBehaviour
{
    [Header("Referencias")]
    public ExpeditionStats expeditionStats;
    public Volume globalVolume;

    [Header("Locura")]
    public float effectStart = 50f;
    public float criticalStart = 80f;

    [Header("Vignette")]
    [Range(0f, 1f)]
    public float maxIntensity = 0.45f;

    public float transitionSpeed = 2f;

    public Color normalColor =
        new Color(0.05f, 0.02f, 0.02f);

    public Color criticalColor =
        new Color(0.5f, 0.02f, 0.02f);

    [Header("Pulsacion critica")]
    public float pulseSpeed = 1.5f;
    public float pulseIntensity = 0.12f;

    private Vignette vignette;
    private float currentIntensity;

    void Start()
    {
        if (globalVolume == null ||
            !globalVolume.profile.TryGet(out vignette))
        {
            Debug.LogWarning(
                "Falta configurar Vignette"
            );

            enabled = false;
            return;
        }

        vignette.active = true;
        vignette.intensity.overrideState = true;
        vignette.color.overrideState = true;

        vignette.intensity.value = 0f;
    }

    void Update()
    {
        if (expeditionStats == null)
            return;

        float madness =
            expeditionStats.CurrentStress /
            (float)Mathf.Max(1, expeditionStats.maxStress)
            * 100f;

        // Intensidad progresiva

        float progress = Mathf.InverseLerp(
            effectStart, 100f, madness
        );

        float targetIntensity =
            progress * maxIntensity;

        // Transicion hacia el color rojo

        float criticalProgress = Mathf.InverseLerp(
            criticalStart, 100f, madness
        );

        Color targetColor = Color.Lerp(
            normalColor,
            criticalColor,
            criticalProgress
        );

        // Suavizar las transiciones

        currentIntensity = Mathf.MoveTowards(
            currentIntensity,
            targetIntensity,
            transitionSpeed * Time.deltaTime
        );

        vignette.color.value = Color.Lerp(
            vignette.color.value,
            targetColor,
            Mathf.Clamp01(
                transitionSpeed * Time.deltaTime
            )
        );

        // Pulsacion de locura critica

        float pulse = 0f;

        if (!expeditionStats.IsDead)
        {
            pulse =
                (Mathf.Sin(
                    Time.time * pulseSpeed * Mathf.PI * 2f
                ) + 1f) * 0.5f;

            pulse *= pulseIntensity * criticalProgress;
        }

        vignette.intensity.value = Mathf.Clamp01(
            currentIntensity + pulse
        );
    }

    void OnDisable()
    {
        if (vignette != null)
        {
            vignette.intensity.value = 0f;
        }
    }
}

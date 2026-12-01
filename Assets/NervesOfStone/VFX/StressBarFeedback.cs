
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class StressBarFeedback : MonoBehaviour
{
    [Header("Referencias")]
    public ExpeditionStats expeditionStats;
    public Image fillImage;

    [Header("Animacion de la barra")]
    public float fillSpeed = 40f;

    [Header("Colores del estres")]
    public Color calmColor = new Color(0.35f, 0.65f, 0.3f);
    public Color warningColor = new Color(0.95f, 0.8f, 0.2f);
    public Color dangerColor = new Color(1f, 0.35f, 0.05f);
    public Color criticalColor = new Color(0.8f, 0.05f, 0.05f);

    [Header("Pulsacion critica")]
    [Range(0f, 100f)]
    public float pulseThreshold = 80f;

    public float pulseSpeed = 1.5f;

    [Range(0f, 1f)]
    public float pulseIntensity = 0.6f;

    public Color pulseColor = new Color(1f, 0.4f, 0.3f);

    private Slider stressBar;
    private float displayedStress;
    private bool initialized;

    public bool IsSettled
    {
        get
        {
            return initialized &&
                expeditionStats != null &&
                Mathf.Abs(displayedStress -
                expeditionStats.CurrentStress) < 0.01f;
        }
    }

    void Awake()
    {
        stressBar = GetComponent<Slider>();

        stressBar.interactable = false;
        stressBar.wholeNumbers = false;
        stressBar.transition = Selectable.Transition.None;

        if (fillImage == null && stressBar.fillRect != null)
        {
            fillImage = stressBar.fillRect.GetComponent<Image>();
        }
    }

    void LateUpdate()
    {
        if (expeditionStats == null)
            return;

        float maximum = Mathf.Max(1f, expeditionStats.maxStress);
        float targetStress = expeditionStats.CurrentStress;

        stressBar.minValue = 0f;
        stressBar.maxValue = maximum;

        if (!initialized)
        {
            displayedStress = targetStress;
            initialized = true;
        }

        // Movimiento suave de la barra

        displayedStress = Mathf.MoveTowards(
            displayedStress,
            targetStress,
            Mathf.Max(0.01f, fillSpeed) * Time.deltaTime
        );

        stressBar.SetValueWithoutNotify(displayedStress);

        float percentage = Mathf.Clamp01(
            displayedStress / maximum
        ) * 100f;

        float actualPercentage =
            targetStress / maximum * 100f;

        Color currentColor = GetStressColor(percentage);

        // Pulsacion cuando el estres es critico

        if (actualPercentage >= pulseThreshold &&
            actualPercentage < 100f)
        {
            float pulse = (
                Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f)
                + 1f
            ) * 0.5f;

            currentColor = Color.Lerp(
                currentColor,
                pulseColor,
                pulse * pulseIntensity
            );
        }

        // Color fijo cuando los heroes mueren

        if (expeditionStats.IsDead)
        {
            currentColor = criticalColor;
        }

        if (fillImage != null)
        {
            fillImage.color = currentColor;
        }
    }

    Color GetStressColor(float stress)
    {
        if (stress < 40f)
        {
            return Color.Lerp(
                calmColor,
                warningColor,
                stress / 40f
            );
        }

        if (stress < 70f)
        {
            return Color.Lerp(
                warningColor,
                dangerColor,
                (stress - 40f) / 30f
            );
        }

        return Color.Lerp(
            dangerColor,
            criticalColor,
            (stress - 70f) / 30f
        );
    }
}

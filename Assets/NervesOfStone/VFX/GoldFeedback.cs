
using UnityEngine;
using TMPro;

public class GoldFeedback : MonoBehaviour
{
    [Header("Referencias")]
    public ExpeditionStats expeditionStats;
    public GoldCoinVFX goldCoinVFX;

    [Header("Animacion del contador")]
    public float countSpeed = 60f;
    public float pulseDuration = 0.4f;

    [Range(0f, 0.5f)]
    public float pulseScale = 0.2f;

    [Header("Colores")]
    public Color goldColor = new Color(0.9f, 0.75f, 0.2f);
    public Color flashColor = new Color(1f, 1f, 0.8f);
    public Color deathColor = new Color(0.8f, 0.1f, 0.1f);

    private TMP_Text goldText;
    private Vector3 originalScale;

    private float displayedGold;
    private float pulseTimer;
    private int previousGold;
    private bool initialized;

    public bool IsSettled
    {
        get
        {
            return initialized &&
                expeditionStats != null &&
                Mathf.Abs(displayedGold -
                expeditionStats.CurrentGold) < 0.01f;
        }
    }

    void Awake()
    {
        goldText = GetComponent<TMP_Text>();
        originalScale = transform.localScale;
    }

    void LateUpdate()
    {
        if (expeditionStats == null || goldText == null)
            return;

        int pendingGold = goldCoinVFX != null
      ? goldCoinVFX.PendingGold
      : 0;

        int targetGold = Mathf.Max(
            0,
            expeditionStats.CurrentGold - pendingGold
        );

        if (!initialized)
        {
            displayedGold = targetGold;
            previousGold = targetGold;
            initialized = true;
        }

        // Detectar cuando conseguimos oro

        if (targetGold > previousGold)
        {
            pulseTimer = pulseDuration;
        }
        else if (targetGold < previousGold)
        {
            pulseTimer = 0f;
        }

        previousGold = targetGold;

        // Animar el valor del contador

        displayedGold = Mathf.MoveTowards(
            displayedGold,
            targetGold,
            Mathf.Max(0.01f, countSpeed) * Time.deltaTime
        );

        goldText.text =
            Mathf.RoundToInt(displayedGold) +
            " / " + expeditionStats.goldObjective;

        // Animacion de recompensa

        float pulse = 0f;

        if (pulseTimer > 0f)
        {
            pulse = Mathf.Clamp01(
                pulseTimer / Mathf.Max(0.01f, pulseDuration)
            );

            pulseTimer -= Time.deltaTime;
        }

        transform.localScale =
            originalScale * (1f + pulse * pulseScale);

        goldText.color = Color.Lerp(
            goldColor,
            flashColor,
            pulse
        );

        // Perder todo el oro al morir

        if (expeditionStats.IsDead)
        {
            goldText.color = deathColor;
            transform.localScale = originalScale;
        }
    }
}

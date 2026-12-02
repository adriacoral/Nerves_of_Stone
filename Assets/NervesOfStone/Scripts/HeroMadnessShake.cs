
using UnityEngine;

public class HeroMadnessShake : MonoBehaviour
{
    [Header("Referencias")]
    public ExpeditionStats expeditionStats;

    [Header("Locura")]
    [Range(0f, 99f)]
    public float shakeStart = 40f;

    [Header("Temblor")]
    public float maxRotation = 8f;
    public float maxDisplacement = 0.035f;
    public float shakeSpeed = 18f;
    public float smoothSpeed = 3f;

    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private float seed;
    private float intensity;

    void Awake()
    {
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;

        seed = Random.Range(0f, 1000f);
    }

    void LateUpdate()
    {
        if (expeditionStats == null)
            return;

        if (expeditionStats.IsDead)
        {
            intensity = 0f;
            ResetShake();
            return;
        }

        // Calcular el porcentaje de locura

        float madness =
            expeditionStats.CurrentStress /
            (float)Mathf.Max(1, expeditionStats.maxStress)
            * 100f;

        // Intensidad progresiva

        float targetIntensity =
            Mathf.InverseLerp(
                shakeStart, 100f, madness
            );

        intensity = Mathf.MoveTowards(
            intensity,
            targetIntensity,
            smoothSpeed * Time.deltaTime
        );

        // Movimiento irregular

        float time = Time.time * shakeSpeed;

        float noiseX =
            Mathf.PerlinNoise(seed, time) * 2f - 1f;

        float noiseZ =
            Mathf.PerlinNoise(seed + 100f, time)
            * 2f - 1f;

        // Desplazamiento

        transform.localPosition =
            originalPosition +
            new Vector3(noiseX, 0f, noiseZ)
            * maxDisplacement * intensity;

        // Inclinacion

        transform.localRotation =
            originalRotation *
            Quaternion.Euler(
                noiseX * maxRotation * intensity,
                0f,
                noiseZ * maxRotation * intensity
            );
    }

    void ResetShake()
    {
        transform.localPosition = originalPosition;
        transform.localRotation = originalRotation;
    }

    void OnDisable()
    {
        intensity = 0f;
        ResetShake();
    }
}

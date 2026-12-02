
using System.Collections;
using UnityEngine;

public class HeroDeathFeedback : MonoBehaviour
{
    [Header("Heroes")]
    public Transform[] heroPivots = new Transform[3];

    [Header("Animacion de muerte")]
    public float fallAngle = 90f;
    public float fallDuration = 0.4f;
    public float fallDelay = 0.15f;
    public float fallLift = 0.08f;

    private Vector3[] originalPositions;
    private Quaternion[] originalRotations;

    void Awake()
    {
        originalPositions =
            new Vector3[heroPivots.Length];

        originalRotations =
            new Quaternion[heroPivots.Length];

        for (int i = 0; i < heroPivots.Length; i++)
        {
            if (heroPivots[i] == null)
                continue;

            originalPositions[i] =
                heroPivots[i].localPosition;

            originalRotations[i] =
                heroPivots[i].localRotation;
        }
    }

    public IEnumerator PlayDeath()
    {
        if (heroPivots.Length == 0)
            yield break;

        float duration = Mathf.Max(
            0.01f, fallDuration
        );

        float delay = Mathf.Max(0f, fallDelay);

        float totalDuration =
            duration + delay * (heroPivots.Length - 1);

        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            for (int i = 0; i < heroPivots.Length; i++)
            {
                float t = Mathf.Clamp01(
                    (elapsed - i * delay) / duration
                );

                // Acelerar la caida

                ApplyFall(i, t * t);
            }

            elapsed += Time.deltaTime;

            yield return null;
        }

        for (int i = 0; i < heroPivots.Length; i++)
        {
            ApplyFall(i, 1f);
        }
    }

    void ApplyFall(int index, float progress)
    {
        Transform pivot = heroPivots[index];

        if (pivot == null)
            return;

        float direction =
            index % 2 == 0 ? 1f : -1f;

        pivot.localRotation =
            Quaternion.AngleAxis(
                fallAngle * progress * direction,
                Vector3.forward
            ) * originalRotations[index];

        pivot.localPosition =
            originalPositions[index] +
            Vector3.up * fallLift * progress;
    }

    public void ResetHeroes()
    {
        for (int i = 0; i < heroPivots.Length; i++)
        {
            ApplyFall(i, 0f);
        }
    }
}

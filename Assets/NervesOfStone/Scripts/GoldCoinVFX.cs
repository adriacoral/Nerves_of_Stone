
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class GoldCoinVFX : MonoBehaviour
{
    [Header("Referencias")]
    public Image coinPrefab;
    public Canvas feedbackCanvas;
    public RectTransform goldTarget;
    public Camera mainCamera;

    [Header("Cantidad de monedas")]
    public int coinsPerTenGold = 5;
    public int maxCoins = 25;

    [Header("Aparicion")]
    public float spawnHeight = 1.2f;
    public float spreadRadius = 100f;
    public float spawnInterval = 0.04f;
    public float burstDuration = 0.25f;

    [Header("Viaje hacia el contador")]
    public float travelDuration = 0.65f;
    public float curveHeight = 120f;

    [Header("Rotacion y escala")]
    public float spinSpeed = 720f;
    public float minScale = 0.7f;
    public float maxScale = 1.2f;
    [Header("Estelas")]
    public Image trailPrefab;
    public float trailWidth = 12f;
    public float trailMaxLength = 100f;
    public float trailFollowSpeed = 12f;

    [Header("Destellos")]
    public Image impactPrefab;
    public float impactDuration = 0.3f;
    public float impactScale = 1.2f;
    [Header("Sonido")]
    public AudioSource coinAudioSource;
    public AudioClip coinCollectSound;

    [Range(0f, 1f)]
    public float coinVolume = 0.3f;

    public float minPitch = 0.9f;
    public float maxPitch = 1.2f;
    public float soundInterval = 0.065f;

    private float nextSoundTime;
    public int PendingGold { get; private set; }

    private readonly List<RectTransform> activeCoins =
        new List<RectTransform>();

    public void PlayCoins(RoomTile room, int goldAmount)
    {
        if (goldAmount <= 0 || room == null)
            return;

        if (coinPrefab == null ||
            feedbackCanvas == null ||
            goldTarget == null)
        {
            Debug.LogWarning("Faltan referencias en GoldCoinVFX");
            return;
        }

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        Vector3 worldPosition =
            room.transform.position +
            Vector3.up * spawnHeight;

        Vector2 screenPosition =
            mainCamera.WorldToScreenPoint(worldPosition);

        Vector2 startPosition =
            ScreenToCanvas(screenPosition);

        int coinCount = Mathf.Clamp(
            Mathf.CeilToInt(
                goldAmount / 10f * coinsPerTenGold
            ),
            1,
            Mathf.Max(1, maxCoins)
        );

        coinCount = Mathf.Min(coinCount, goldAmount);

        PendingGold += goldAmount;

        StartCoroutine(
            SpawnCoins(startPosition, coinCount, goldAmount)
        );
    }


    IEnumerator SpawnCoins(
        Vector2 position,
        int count,
        int goldAmount)
    {
        int goldPerCoin = goldAmount / count;
        int remainingGold = goldAmount % count;

        for (int i = 0; i < count; i++)
        {
            Image coin = Instantiate(
                coinPrefab,
                feedbackCanvas.transform
            );

            coin.raycastTarget = false;

            RectTransform rect = coin.rectTransform;

            rect.anchorMin = Vector2.one * 0.5f;
            rect.anchorMax = Vector2.one * 0.5f;
            rect.pivot = Vector2.one * 0.5f;

            rect.anchoredPosition = position;

            activeCoins.Add(rect);
            if (trailPrefab != null)
            {
                StartCoroutine(AnimateTrail(rect));
            }

            int coinValue = goldPerCoin;

            if (i < remainingGold)
            {
                coinValue++;
            }

            StartCoroutine(
                AnimateCoin(rect, position, coinValue)
            );

            yield return new WaitForSeconds(spawnInterval);
        }
    }


    IEnumerator AnimateCoin(
        RectTransform coin,
        Vector2 startPosition,
        int coinValue)
    {
        // Direccion aleatoria de salida

        Vector2 randomOffset =
            Random.insideUnitCircle * spreadRadius;

        randomOffset.y =
            Mathf.Abs(randomOffset.y) + 30f;

        Vector2 burstPosition =
            startPosition + randomOffset;

        float scale = Random.Range(
            minScale,
            maxScale
        );

        float spin = Random.Range(0f, 360f);

        float elapsed = 0f;
        float burstTime = Mathf.Max(
            0.01f, burstDuration
        );

        // FASE 1: Explosion de monedas

        while (elapsed < burstTime)
        {
            float t = elapsed / burstTime;

            float smooth =
                1f - Mathf.Pow(1f - t, 3f);

            coin.anchoredPosition =
                Vector2.Lerp(
                    startPosition,
                    burstPosition,
                    smooth
                );

            spin += spinSpeed * Time.deltaTime;

            ApplySpin(coin, spin, scale);

            elapsed += Time.deltaTime;

            yield return null;
        }

        // FASE 2: Viaje hacia el contador

        elapsed = 0f;

        float duration = Mathf.Max(
            0.01f,
            travelDuration * Random.Range(0.85f, 1.15f)
        );

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            // Aceleracion hacia el destino
            float progress = t * t;

            Vector2 target = GetTargetPosition();

            Vector2 controlPoint =
                (burstPosition + target) * 0.5f +
                Vector2.up * curveHeight;

            // Curva Bezier

            float u = 1f - progress;

            Vector2 position =
                u * u * burstPosition +
                2f * u * progress * controlPoint +
                progress * progress * target;

            coin.anchoredPosition = position;

            spin += spinSpeed * Time.deltaTime;

            float finalScale = Mathf.Lerp(
                scale,
                scale * 0.3f,
                progress
            );

            ApplySpin(coin, spin, finalScale);

            elapsed += Time.deltaTime;

            yield return null;
        }

        // FASE 3: Recoger la moneda

        coin.anchoredPosition = GetTargetPosition();
        PlayCoinSound();
        if (impactPrefab != null)
        {
            StartCoroutine(
                AnimateImpact(coin.anchoredPosition)
            );
        }

        PendingGold = Mathf.Max(
            0,
            PendingGold - coinValue
        );

        activeCoins.Remove(coin);

        Destroy(coin.gameObject);
    }

    public void ClearCoins()
    {
        StopAllCoroutines();

        foreach (RectTransform coin in activeCoins)
        {
            if (coin != null)
            {
                coin.gameObject.SetActive(false);
                Destroy(coin.gameObject);
            }
        }

        activeCoins.Clear();

        PendingGold = 0;
        nextSoundTime = 0f;

        if (coinAudioSource != null)
        {
            coinAudioSource.Stop();
        }
    }

    void OnDisable()
    {
        ClearCoins();
    }

    IEnumerator AnimateTrail(RectTransform coin)
    {
        Image trail = Instantiate(
            trailPrefab,
            feedbackCanvas.transform
        );

        trail.raycastTarget = false;

        RectTransform rect = trail.rectTransform;

        rect.anchorMin = Vector2.one * 0.5f;
        rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;

        // Colocar la estela detras de la moneda
        rect.SetSiblingIndex(coin.GetSiblingIndex());

        activeCoins.Add(rect);

        Vector2 tailPosition = coin.anchoredPosition;
        Color originalColor = trail.color;

        while (coin != null &&
               coin.gameObject.activeInHierarchy)
        {
            Vector2 headPosition = coin.anchoredPosition;

            tailPosition = Vector2.Lerp(
                tailPosition,
                headPosition,
                1f - Mathf.Exp(
                    -Mathf.Max(0.01f, trailFollowSpeed)
                    * Time.deltaTime
                )
            );

            Vector2 direction =
                headPosition - tailPosition;

            float length = Mathf.Min(
                direction.magnitude,
                trailMaxLength
            );

            Vector2 tail = headPosition -
                direction.normalized * length;

            rect.anchoredPosition =
                (headPosition + tail) * 0.5f;

            rect.sizeDelta = new Vector2(
                length,
                trailWidth
            );

            float angle = Mathf.Atan2(
                direction.y,
                direction.x
            ) * Mathf.Rad2Deg;

            rect.localRotation =
                Quaternion.Euler(0f, 0f, angle);

            Color color = originalColor;

            color.a *= Mathf.Clamp01(length / 15f);

            trail.color = color;

            yield return null;
        }

        activeCoins.Remove(rect);

        Destroy(trail.gameObject);
    }

    IEnumerator AnimateImpact(Vector2 position)
    {
        Image spark = Instantiate(
            impactPrefab,
            feedbackCanvas.transform
        );

        spark.raycastTarget = false;

        RectTransform rect = spark.rectTransform;

        rect.anchorMin = Vector2.one * 0.5f;
        rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;

        rect.anchoredPosition = position +
            Random.insideUnitCircle * 20f;

        activeCoins.Add(rect);

        Vector3 originalScale = rect.localScale;
        Color originalColor = spark.color;

        float rotation = Random.Range(0f, 360f);

        float elapsed = 0f;
        float duration = Mathf.Max(
            0.01f, impactDuration
        );

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            float scale = Mathf.Lerp(
                0.3f,
                impactScale,
                Mathf.Sqrt(t)
            );

            rect.localScale =
                originalScale * scale;

            rect.localRotation = Quaternion.Euler(
                0f, 0f, rotation + t * 45f
            );

            Color color = originalColor;
            color.a *= 1f - t;

            spark.color = color;

            elapsed += Time.deltaTime;

            yield return null;
        }

        activeCoins.Remove(rect);

        Destroy(spark.gameObject);
    }
    void PlayCoinSound()
    {
        if (coinAudioSource == null ||
            coinCollectSound == null)
            return;

        if (Time.time < nextSoundTime)
            return;

        nextSoundTime = Time.time + soundInterval;

        coinAudioSource.pitch = Random.Range(
            minPitch,
            maxPitch
        );

        coinAudioSource.PlayOneShot(
            coinCollectSound,
            coinVolume
        );
    }
    void ApplySpin(
        RectTransform coin,
        float angle,
        float scale)
    {
        float width = Mathf.Max(
            0.12f,
            Mathf.Abs(
                Mathf.Cos(angle * Mathf.Deg2Rad)
            )
        );

        coin.localScale = new Vector3(
            width * scale,
            scale,
            1f
        );
    }

    Vector2 GetTargetPosition()
    {
        Canvas targetCanvas =
            goldTarget.GetComponentInParent<Canvas>()
                .rootCanvas;

        Camera uiCamera =
            targetCanvas.renderMode ==
            RenderMode.ScreenSpaceOverlay
            ? null
            : targetCanvas.worldCamera;

        Vector3 center = goldTarget.TransformPoint(
            goldTarget.rect.center
        );

        Vector2 screenPosition =
            RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                center
            );

        return ScreenToCanvas(screenPosition);
    }

    Vector2 ScreenToCanvas(Vector2 screenPosition)
    {
        RectTransform canvasRect =
            feedbackCanvas.GetComponent<RectTransform>();

        RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                null,
                out Vector2 localPosition
            );

        return localPosition - canvasRect.rect.center;
    }
}

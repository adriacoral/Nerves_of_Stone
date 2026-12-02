using System.Collections;
using UnityEngine;
using TMPro;

public class RoomFeedback : MonoBehaviour
{
    [Header("Referencias")]
    public TextMeshProUGUI floatingTextPrefab;
    public Canvas feedbackCanvas;
    public Camera mainCamera;
    public GoldCoinVFX goldCoinVFX;

    [Header("Animacion")]
    public float lifeTime = 1.2f;
    public float riseDistance = 0.8f;
    public float spawnHeight = 1.2f;
    public float textSeparation = 0.45f;

    [Header("Escala")]
    public float initialScale = 0.7f;
    public float maximumScale = 1.2f;

    [Header("Colores")]
    public Color stressColor = new Color(1f, 0.2f, 0.2f);
    public Color recoveryColor = new Color(0.3f, 1f, 0.3f);
    public Color goldColor = new Color(1f, 0.8f, 0.1f);

    public void ShowFeedback(
        RoomTile room,
        int stressChange,
        int goldChange)
    {
        if (floatingTextPrefab == null || room == null || feedbackCanvas == null)
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return;

        Vector3 position = room.transform.position + Vector3.up * spawnHeight;

        // Texto de estrés
        if (stressChange != 0)
        {
            string sign = stressChange > 0 ? "+" : "";
            Color color = stressChange > 0 ? stressColor : recoveryColor;

            SpawnText(
                sign + stressChange + " EST",
                position,
                color
            );
        }
        // Generar monedas al conseguir oro

        if (goldChange > 0 && goldCoinVFX != null)
        {
            goldCoinVFX.PlayCoins(room, goldChange);
        }
        // Texto de oro
        if (goldChange != 0)
        {
            Vector3 goldPosition = position;

            if (stressChange != 0)
            {
                goldPosition -= mainCamera.transform.up * textSeparation;
            }

            string sign = goldChange > 0 ? "+" : "";
            Color color = goldChange > 0 ? goldColor : stressColor;

            SpawnText(
                sign + goldChange + " G",
                goldPosition,
                color
            );
        }
    }

    void SpawnText(
        string message,
        Vector3 worldPosition,
        Color color)
    {
        TextMeshProUGUI popup = Instantiate(
            floatingTextPrefab,
            feedbackCanvas.transform
        );

        popup.text = message;
        popup.color = color;

        StartCoroutine(
            AnimateText(popup, worldPosition, color)
        );
    }

    IEnumerator AnimateText(
        TextMeshProUGUI popup,
        Vector3 startWorldPosition,
        Color originalColor)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, lifeTime);

        RectTransform rect = popup.rectTransform;
        Vector3 baseScale = Vector3.one * initialScale;

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            // Subida en el mundo
            Vector3 currentWorldPosition =
                startWorldPosition + Vector3.up * riseDistance * t;

            // Convertir a pantalla
            Vector3 screenPosition =
                RectTransformUtility.WorldToScreenPoint(
                    mainCamera,
                    currentWorldPosition
                );

            rect.position = screenPosition;

            // Escala
            float scale;

            if (t < 0.2f)
            {
                scale = Mathf.Lerp(
                    initialScale,
                    maximumScale,
                    t / 0.2f
                );
            }
            else
            {
                scale = Mathf.Lerp(
                    maximumScale,
                    1f,
                    (t - 0.2f) / 0.8f
                );
            }

            rect.localScale = baseScale * scale;

            // Fade
            Color color = originalColor;
            color.a *= 1f - Mathf.InverseLerp(0.5f, 1f, t);
            popup.color = color;

            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(popup.gameObject);
    }
}
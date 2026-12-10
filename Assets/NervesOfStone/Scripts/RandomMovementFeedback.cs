
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RandomMovementFeedback : MonoBehaviour
{
    [Header("Referencias")]
    public DungeonPath dungeonPath;

    [Header("Animacion de la ruleta")]
    [Min(1)]
    public int flashes = 12;

    public float initialInterval = 0.04f;
    public float finalInterval = 0.18f;

    [Header("Resultado")]
    public float resultHoldTime = 0.3f;

    private readonly Dictionary<RoomTile, GameObject>
        indicators =
        new Dictionary<RoomTile, GameObject>();

    void Start()
    {
        if (dungeonPath == null)
            return;

        foreach (RoomTile room in dungeonPath.rooms)
        {
            if (room == null)
                continue;

            Transform indicator =
                room.transform.Find("MovementIndicator");

            if (indicator != null)
            {
                indicators[room] = indicator.gameObject;

                indicator.gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning(
                    "Falta MovementIndicator en " +
                    room.name
                );
            }
        }
    }

    public IEnumerator PlayRoulette(RoomTile destination)
    {
        HideAll();

        if (dungeonPath == null ||
            destination == null)
        {
            yield break;
        }

        // Guardar los destinos disponibles

        List<RoomTile> candidates =
            new List<RoomTile>();

        foreach (RoomTile room in dungeonPath.PossibleRooms)
        {
            if (room != null &&
                indicators.ContainsKey(room))
            {
                candidates.Add(room);
            }
        }

        if (candidates.Count == 0)
            yield break;

        // Si hay varios destinos, reproducir la ruleta

        if (candidates.Count > 1)
        {
            int index = Random.Range(
                0, candidates.Count
            );

            int steps = Mathf.Max(1, flashes);

            for (int i = 0; i < steps; i++)
            {
                ShowRoom(candidates[index]);

                float progress =
                    i / (float)Mathf.Max(1, steps - 1);

                // Ralentizar progresivamente

                float interval = Mathf.Lerp(
                    initialInterval,
                    finalInterval,
                    progress * progress
                );

                yield return new WaitForSeconds(
                    Mathf.Max(0.01f, interval)
                );

                // Pasar a otra habitacion

                index = (index + 1) %
                    candidates.Count;
            }
        }

        // Mostrar el destino definitivo

        ShowRoom(destination);

        yield return new WaitForSeconds(
            resultHoldTime
        );
    }

    void ShowRoom(RoomTile room)
    {
        HideAll();

        if (room != null &&
            indicators.TryGetValue(
                room, out GameObject indicator))
        {
            indicator.SetActive(true);
        }
    }

    public void HideAll()
    {
        foreach (GameObject indicator in indicators.Values)
        {
            if (indicator != null)
            {
                indicator.SetActive(false);
            }
        }
    }

    void OnDisable()
    {
        HideAll();
    }
}

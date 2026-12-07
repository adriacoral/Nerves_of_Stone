using System.Collections.Generic;
using UnityEngine;

public class SkullDestinationFeedback : MonoBehaviour
{
    [Header("Referencias")]
    public DungeonPath dungeonPath;
    public HeroMovement heroMovement;
    public RoomManager roomManager;

    public GameObject skullPrefab;

    [Header("Materiales")]
    public Material enemyMaterial;
    public Material eliteMaterial;

    [Header("Escala")]
    public float enemyScale = 1f;
    public float eliteScale = 1.25f;

    [Header("Posicion")]
    public float heightOffset = 1.5f;
    public Vector3 positionOffset = Vector3.zero;

    [Header("Flotacion")]
    public float floatAmplitude = 0.15f;
    public float floatSpeed = 2f;

    [Header("Rotacion")]
    public float rotationSpeed = 35f;

    private readonly List<GameObject> markers =
        new List<GameObject>();

    void LateUpdate()
    {
        if (dungeonPath == null ||
            heroMovement == null ||
            roomManager == null ||
            skullPrefab == null)
        {
            HideAll();
            return;
        }

        if (!heroMovement.ExpeditionActive ||
            heroMovement.IsMoving ||
            roomManager.IsSwapping ||
            PauseMenu.IsPaused)
        {
            HideAll();
            return;
        }

        int markerIndex = 0;

        foreach (RoomTile room in dungeonPath.PossibleRooms)
        {
            if (room == null)
                continue;

            bool isEnemy =
                room.roomType == RoomTile.RoomType.Enemy;

            bool isElite =
                room.roomType == RoomTile.RoomType.Elite;

            if (!isEnemy && !isElite)
                continue;

            if (markerIndex >= markers.Count)
            {
                CreateMarker();
            }

            GameObject marker = markers[markerIndex];

            float floating =
                Mathf.Sin(Time.time * floatSpeed)
                * floatAmplitude;

            marker.transform.position =
                room.transform.position +
                positionOffset +
                Vector3.up *
                (heightOffset + floating);

            marker.transform.rotation =
                Quaternion.Euler(
                    0f,
                    Time.time * rotationSpeed,
                    0f
                );

            ApplyAppearance(marker, isElite);

            marker.SetActive(true);

            markerIndex++;
        }

        for (int i = markerIndex; i < markers.Count; i++)
        {
            markers[i].SetActive(false);
        }
    }

    void CreateMarker()
    {
        GameObject marker = Instantiate(
            skullPrefab,
            transform
        );

        marker.name =
            "SkullMarker_" + markers.Count;

        marker.SetActive(false);

        markers.Add(marker);
    }

    void ApplyAppearance(
        GameObject marker,
        bool isElite)
    {
        if (marker == null)
            return;

        float targetScale =
            isElite ? eliteScale : enemyScale;

        marker.transform.localScale =
            Vector3.one * targetScale;

        Material targetMaterial =
            isElite ? eliteMaterial : enemyMaterial;

        if (targetMaterial == null)
            return;

        Renderer[] renderers =
            marker.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
                continue;

            Material[] mats = renderer.materials;

            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = targetMaterial;
            }

            renderer.materials = mats;
        }
    }

    void HideAll()
    {
        foreach (GameObject marker in markers)
        {
            if (marker != null)
            {
                marker.SetActive(false);
            }
        }
    }

    void OnDisable()
    {
        HideAll();
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HeroMovement : MonoBehaviour
{
    [Header("Referencias")]
    public Transform hero;
    public Transform routeAnchor;

    public DungeonPath dungeonPath;
    public RoomManager roomManager;
    public Button advanceButton;

    [Header("Movimiento")]
    public float moveSpeed = 4f;
    public float roomWaitTime = 0.5f;
    public float heroHeight = 0f;

    public bool IsMoving { get; private set; }

    public void StartExpedition()
    {
        if (hero == null ||
            routeAnchor == null ||
            dungeonPath == null ||
            roomManager == null)
        {
            Debug.LogWarning("Faltan referencias");
            return;
        }

        if (IsMoving || roomManager.IsSwapping)
            return;

        if (dungeonPath.pathLine == null ||
            dungeonPath.CurrentPath.Count < 2)
        {
            Debug.LogWarning("No existe una ruta valida");
            return;
        }

        if (dungeonPath.pathLine.positionCount !=
            dungeonPath.CurrentPath.Count)
        {
            Debug.LogWarning("La linea no coincide con la ruta");
            return;
        }

        StartCoroutine(FollowPath());
    }

    IEnumerator FollowPath()
    {
        IsMoving = true;

        roomManager.SetRoomsLocked(true);

        if (advanceButton != null)
            advanceButton.interactable = false;

        List<RoomTile> path =
            new List<RoomTile>(dungeonPath.CurrentPath);

        LineRenderer line = dungeonPath.pathLine;

        // Guardamos los puntos de la linea
        Vector3[] points = new Vector3[line.positionCount];

        line.GetPositions(points);

        // Compensamos el desplazamiento del grupo
        Vector3 pivotOffset =
            hero.position - routeAnchor.position;

        // Colocamos el grupo en la entrada
        hero.position = points[0] +
            pivotOffset + Vector3.up * heroHeight;

        Debug.Log("Expedicion iniciada");

        for (int i = 1; i < points.Length; i++)
        {
            Vector3 target = points[i] +
                pivotOffset + Vector3.up * heroHeight;

            while (Vector3.Distance(
                hero.position, target) > 0.01f)
            {
                hero.position = Vector3.MoveTowards(
                    hero.position,
                    target,
                    Mathf.Max(moveSpeed, 0.01f) *
                    Time.deltaTime
                );

                yield return null;
            }

            hero.position = target;

            Debug.Log("Habitacion visitada: " +
                path[i].roomType);

            if (i < points.Length - 1)
            {
                yield return new WaitForSeconds(
                    roomWaitTime
                );
            }
        }

        Debug.Log("Los heroes han llegado a la salida");

        IsMoving = false;

        roomManager.SetRoomsLocked(false);

        if (advanceButton != null)
            advanceButton.interactable = true;
    }
}

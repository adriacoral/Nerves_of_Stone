using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class RoomManager : MonoBehaviour
{
    [Header("Camara")]
    public Camera mainCamera;

    [Header("Animacion de intercambio")]
    public float liftHeight = 3f;
    public float liftDuration = 0.25f;
    public float swapDuration = 0.55f;
    public float dropDuration = 0.25f;
    public float curveDistance = 2.2f;

    private RoomTile selectedRoom;

    public bool IsSwapping { get; private set; }
    public bool RoomsLocked { get; private set; }

    void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }

    public void SetRoomsLocked(bool locked)
    {
        RoomsLocked = locked;

        if (locked && selectedRoom != null)
        {
            selectedRoom.SetSelected(false);
            selectedRoom = null;
        }
    }

    void Update()
    {
        if (IsSwapping || RoomsLocked)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
                return;

            if (mainCamera == null)
                return;

            Ray ray = mainCamera.ScreenPointToRay(
                Input.mousePosition
            );

            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                RoomTile room = hit.collider
                    .GetComponentInParent<RoomTile>();

                if (room != null && room.isMovable)
                {
                    SelectRoom(room);
                }
            }
        }
    }

    void SelectRoom(RoomTile room)
    {
        if (selectedRoom == null)
        {
            selectedRoom = room;
            selectedRoom.SetSelected(true);
        }
        else if (selectedRoom == room)
        {
            selectedRoom.SetSelected(false);
            selectedRoom = null;
        }
        else
        {
            StartCoroutine(
                AnimateSwap(selectedRoom, room)
            );
        }
    }


    IEnumerator AnimateSwap(RoomTile roomA, RoomTile roomB)
    {
        IsSwapping = true;

        Vector3 posA = roomA.transform.position;
        Vector3 posB = roomB.transform.position;

        Vector3 lift = Vector3.up * liftHeight;

        Vector3 direction = posB - posA;
        direction.y = 0;

        Vector3 side = Vector3.Cross(
            Vector3.up,
            direction.normalized
        );

        // FASE 1: Elevar las habitaciones

        yield return MovePair(
            roomA, roomB,
            posA, posA + lift,
            posB, posB + lift,
            liftDuration,
            Vector3.zero
        );

        // FASE 2: Intercambiar las habitaciones

        yield return MovePair(
            roomA, roomB,
            posA + lift, posB + lift,
            posB + lift, posA + lift,
            swapDuration,
            side * curveDistance
        );

        // FASE 3: Bajar las habitaciones

        yield return MovePair(
            roomA, roomB,
            posB + lift, posB,
            posA + lift, posA,
            dropDuration,
            Vector3.zero
        );

        roomA.SetSelected(false);
        roomB.SetSelected(false);

        selectedRoom = null;

        // FASE 4: Actualizar el recorrido

        DungeonPath dungeonPath = GetComponent<DungeonPath>();

        if (dungeonPath != null)
        {
            dungeonPath.RoomsSwapped(roomA, roomB);
        }

        IsSwapping = false;
    }


    IEnumerator MovePair(
        RoomTile roomA, RoomTile roomB,
        Vector3 startA, Vector3 endA,
        Vector3 startB, Vector3 endB,
        float duration,
        Vector3 curve)
    {
        duration = Mathf.Max(duration, 0.01f);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            float smooth = Mathf.SmoothStep(0f, 1f, t);

            Vector3 offset = curve *
                Mathf.Sin(smooth * Mathf.PI);

            roomA.transform.position =
                Vector3.Lerp(startA, endA, smooth)
                + offset;

            roomB.transform.position =
                Vector3.Lerp(startB, endB, smooth)
                - offset;

            elapsed += Time.deltaTime;

            yield return null;
        }

        roomA.transform.position = endA;
        roomB.transform.position = endB;

    }
}
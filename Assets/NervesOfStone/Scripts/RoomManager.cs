using UnityEngine;

public class RoomManager : MonoBehaviour
{
    public Camera mainCamera;

    private RoomTile selectedRoom;

    void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        Debug.Log("RoomManager iniciado");
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log("Clic detectado");

            if (mainCamera == null)
            {
                Debug.LogError("No hay camara asignada");
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(
                Input.mousePosition
            );

            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                Debug.Log("Objeto detectado: " + hit.collider.name);

                RoomTile room = hit.collider
                    .GetComponentInParent<RoomTile>();

                if (room == null)
                {
                    Debug.LogWarning("El objeto no tiene RoomTile");
                    return;
                }

                if (!room.isMovable)
                {
                    Debug.LogWarning("Esta habitacion no se puede mover");
                    return;
                }

                SelectRoom(room);
            }
            else
            {
                Debug.Log("No se ha detectado ningun Collider");
            }
        }
    }

    void SelectRoom(RoomTile room)
    {
        if (selectedRoom == null)
        {
            selectedRoom = room;
            selectedRoom.SetSelected(true);

            Debug.Log("Habitacion seleccionada: " + room.name);
        }
        else if (selectedRoom == room)
        {
            selectedRoom.SetSelected(false);
            selectedRoom = null;

            Debug.Log("Seleccion cancelada");
        }
        else
        {
            Vector3 oldPosition = selectedRoom.transform.position;

            selectedRoom.transform.position = room.transform.position;
            room.transform.position = oldPosition;

            selectedRoom.SetSelected(false);
            selectedRoom = null;

            Debug.Log("Habitaciones intercambiadas correctamente");
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

public class DungeonPath : MonoBehaviour
{
    [Header("Tablero")]
    public int columns = 4;
    public int rows = 3;

    public RoomTile[] rooms = new RoomTile[12];

    [Header("Visualizacion")]
    public LineRenderer pathLine;
    public float pathHeight = 0.2f;

    public RoomTile CurrentRoom { get; private set; }

    public List<RoomTile> CurrentPath { get; private set; }
        = new List<RoomTile>();

    void Start()
    {
        ResetTraversal();
    }

    // REINICIAR LA EXPEDICION

    public void ResetTraversal()
    {
        foreach (RoomTile room in rooms)
        {
            if (room != null)
            {
                room.SetVisited(false);
                room.SetSelected(false);
            }
        }

        CurrentRoom = FindRoom(
            RoomTile.RoomType.Entrance
        );

        RecalculatePath();
    }

    // ACTUALIZAR LA POSICION DE LOS HEROES

    public void SetCurrentRoom(RoomTile room)
    {
        if (room == null)
            return;

        CurrentRoom = room;

        room.SetVisited(true);

        RecalculatePath();
    }

    // BUSCAR UNA HABITACION POR SU TIPO

    RoomTile FindRoom(RoomTile.RoomType type)
    {
        foreach (RoomTile room in rooms)
        {
            if (room != null &&
                room.roomType == type)
            {
                return room;
            }
        }

        return null;
    }

    // ACTUALIZAR EL TABLERO AL INTERCAMBIAR

    public void RoomsSwapped(
        RoomTile roomA,
        RoomTile roomB)
    {
        int indexA = System.Array.IndexOf(
            rooms, roomA
        );

        int indexB = System.Array.IndexOf(
            rooms, roomB
        );

        if (indexA < 0 || indexB < 0)
            return;

        rooms[indexA] = roomB;
        rooms[indexB] = roomA;

        RecalculatePath();
    }

    // CALCULAR EL CAMINO MAS CORTO

    public void RecalculatePath()
    {
        CurrentPath.Clear();

        RoomTile exitRoom = FindRoom(
            RoomTile.RoomType.Exit
        );

        if (CurrentRoom == null ||
            exitRoom == null ||
            rooms.Length != columns * rows)
        {
            DrawPath();
            return;
        }

        int start = System.Array.IndexOf(
            rooms, CurrentRoom
        );

        int end = System.Array.IndexOf(
            rooms, exitRoom
        );

        if (start < 0 || end < 0)
        {
            DrawPath();
            return;
        }

        Queue<int> queue = new Queue<int>();

        int[] previous = new int[rooms.Length];

        for (int i = 0; i < previous.Length; i++)
        {
            previous[i] = -1;
        }

        queue.Enqueue(start);
        previous[start] = start;

        // Direcciones:
        // Derecha, abajo, izquierda y arriba

        int[] dx = { 1, 0, -1, 0 };
        int[] dy = { 0, 1, 0, -1 };

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();

            if (current == end)
                break;

            int x = current % columns;
            int y = current / columns;

            for (int direction = 0;
                 direction < 4;
                 direction++)
            {
                int nx = x + dx[direction];
                int ny = y + dy[direction];

                if (nx < 0 || nx >= columns ||
                    ny < 0 || ny >= rows)
                {
                    continue;
                }

                int next = ny * columns + nx;

                if (previous[next] != -1)
                    continue;

                RoomTile nextRoom = rooms[next];

                if (nextRoom == null)
                    continue;

                // Evitar habitaciones visitadas

                if (nextRoom.IsVisited)
                    continue;

                previous[next] = current;

                queue.Enqueue(next);
            }
        }

        // Si no existe un recorrido

        if (previous[end] == -1)
        {
            DrawPath();
            return;
        }

        // Reconstruir el recorrido

        int step = end;

        while (step != start)
        {
            CurrentPath.Add(rooms[step]);

            step = previous[step];
        }

        CurrentPath.Add(rooms[start]);

        CurrentPath.Reverse();

        DrawPath();
    }

    // DIBUJAR LA LINEA AZUL

    public bool CanSwapWithoutBlockingPath(
        RoomTile roomA,
        RoomTile roomB)
    {
        if (roomA == null || roomB == null)
            return false;

        // Si ninguna habitacion es la salida,
        // la conectividad del tablero no cambia.

        if (roomA.roomType != RoomTile.RoomType.Exit &&
            roomB.roomType != RoomTile.RoomType.Exit)
        {
            return true;
        }

        int start = System.Array.IndexOf(
            rooms, CurrentRoom
        );

        RoomTile newExitPosition =
            roomA.roomType == RoomTile.RoomType.Exit
            ? roomB
            : roomA;

        int end = System.Array.IndexOf(
            rooms, newExitPosition
        );

        if (start < 0 || end < 0)
            return false;

        Queue<int> queue = new Queue<int>();
        bool[] visited = new bool[rooms.Length];

        queue.Enqueue(start);
        visited[start] = true;

        int[] dx = { 1, 0, -1, 0 };
        int[] dy = { 0, 1, 0, -1 };

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();

            if (current == end)
                return true;

            int x = current % columns;
            int y = current / columns;

            for (int i = 0; i < 4; i++)
            {
                int nx = x + dx[i];
                int ny = y + dy[i];

                if (nx < 0 || nx >= columns ||
                    ny < 0 || ny >= rows)
                {
                    continue;
                }

                int next = ny * columns + nx;

                if (visited[next])
                    continue;

                if (rooms[next] == null ||
                    rooms[next].IsVisited)
                {
                    continue;
                }

                visited[next] = true;
                queue.Enqueue(next);
            }
        }

        return false;
    }

    void DrawPath()
    {
        if (pathLine == null)
            return;

        pathLine.useWorldSpace = true;

        if (CurrentPath.Count < 2)
        {
            pathLine.positionCount = 0;
            return;
        }

        pathLine.positionCount =
            CurrentPath.Count;

        for (int i = 0; i < CurrentPath.Count; i++)
        {
            Vector3 position =
                CurrentPath[i].transform.position +
                Vector3.up * pathHeight;

            pathLine.SetPosition(i, position);
        }
    }
}

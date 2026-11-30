using UnityEngine;
using System;
using System.Collections.Generic;

public class DungeonPath : MonoBehaviour
{
    [Header("Cuadricula")]
    public int columns = 4;
    public int rows = 3;

    public RoomTile[] rooms = new RoomTile[12];

    [Header("Visualizacion")]
    public LineRenderer pathLine;
    public float pathHeight = 0.2f;

    public List<RoomTile> CurrentPath { get; private set; }
        = new List<RoomTile>();

    private Vector2Int[] directions =
    {
        new Vector2Int(1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(-1, 0),
        new Vector2Int(0, -1)
    };

    void Start()
    {
        RecalculatePath();
    }

    public void RecalculatePath()
    {
        CurrentPath.Clear();

        if (pathLine != null)
            pathLine.positionCount = 0;

        if (rooms.Length != columns * rows)
        {
            Debug.LogError("Tamano de cuadricula incorrecto");
            return;
        }

        int start = Array.FindIndex(rooms,
            r => r != null &&
            r.roomType == RoomTile.RoomType.Entrance);

        int end = Array.FindIndex(rooms,
            r => r != null &&
            r.roomType == RoomTile.RoomType.Exit);

        if (start == -1 || end == -1)
        {
            Debug.LogWarning("Falta la entrada o la salida");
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

        // Buscar el camino mas corto

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();

            if (current == end)
                break;

            int x = current % columns;
            int y = current / columns;

            foreach (Vector2Int dir in directions)
            {
                int nx = x + dir.x;
                int ny = y + dir.y;

                if (nx < 0 || nx >= columns ||
                    ny < 0 || ny >= rows)
                    continue;

                int next = ny * columns + nx;

                if (rooms[next] == null ||
                    previous[next] != -1)
                    continue;

                previous[next] = current;
                queue.Enqueue(next);
            }
        }

        if (previous[end] == -1)
        {
            Debug.LogWarning("No existe un camino");
            return;
        }

        // Guardar el recorrido

        int step = end;

        while (step != start)
        {
            CurrentPath.Add(rooms[step]);
            step = previous[step];
        }

        CurrentPath.Add(rooms[start]);
        CurrentPath.Reverse();

        DrawPath();

        Debug.Log("Ruta calculada: " +
            CurrentPath.Count + " habitaciones");
    }

    void DrawPath()
    {
        if (pathLine == null)
            return;

        pathLine.useWorldSpace = true;
        pathLine.positionCount = CurrentPath.Count;

        for (int i = 0; i < CurrentPath.Count; i++)
        {
            Vector3 position =
                CurrentPath[i].transform.position;

            position.y += pathHeight;

            pathLine.SetPosition(i, position);
        }
    }

    public void RoomsSwapped(RoomTile roomA, RoomTile roomB)
    {
        int indexA = Array.IndexOf(rooms, roomA);
        int indexB = Array.IndexOf(rooms, roomB);

        if (indexA == -1 || indexB == -1)
        {
            Debug.LogWarning("Habitacion fuera de la cuadricula");
            return;
        }

        rooms[indexA] = roomB;
        rooms[indexB] = roomA;

        RecalculatePath();
    }
}

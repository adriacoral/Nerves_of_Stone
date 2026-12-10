
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TutorialSpotlight : MaskableGraphic
{
    [Header("Referencias")]
    public DungeonPath dungeonPath;
    public Camera mainCamera;
    public RectTransform advanceButton;

    [Header("Tamaño de los huecos")]
    public Vector2 roomHoleSize =
        new Vector2(150f, 150f);

    public Vector2 roomOffset = Vector2.zero;
    public float roomHeight = 0f;
    public float buttonPadding = 12f;

    [Header("Opciones")]
    public bool highlightCurrentRoom = false;
    public bool highlightMovableRooms = false;
    public bool highlightAdvanceButton = true;

    [Header("Iluminacion personalizada")]
    public bool customHighlight = false;

    public List<RoomTile> highlightedRooms =
        new List<RoomTile>();

    public List<RectTransform> highlightedUI =
        new List<RectTransform>();

    private readonly List<Rect> holes =
        new List<Rect>();

    void LateUpdate()
    {
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(
        VertexHelper vh)
    {
        vh.Clear();

        Rect area = rectTransform.rect;

        holes.Clear();

        // Crear huecos sobre las habitaciones

        if (dungeonPath != null &&
            mainCamera != null)
        {

            if (customHighlight)
            {
                foreach (RoomTile room in highlightedRooms)
                {
                    AddRoomHole(room);
                }
            }
            else if (highlightMovableRooms)
            {
                foreach (RoomTile room in dungeonPath.rooms)
                {
                    if (room != null && room.CanMove)
                    {
                        AddRoomHole(room);
                    }
                }
            }
            else
            {
                foreach (RoomTile room in dungeonPath.PossibleRooms)
                {
                    AddRoomHole(room);
                }
            }


            if (highlightCurrentRoom)
            {
                AddRoomHole(
                    dungeonPath.CurrentRoom
                );
            }
        }

        // Crear hueco sobre el boton Avanzar

        if (highlightAdvanceButton && advanceButton != null)
        {
            Vector3[] corners = new Vector3[4];

            advanceButton.GetWorldCorners(corners);

            Vector2 min = ScreenToLocal(
                RectTransformUtility.WorldToScreenPoint(
                    null, corners[0]
                )
            );

            Vector2 max = ScreenToLocal(
                RectTransformUtility.WorldToScreenPoint(
                    null, corners[2]
                )
            );

            AddHole(Rect.MinMaxRect(
                min.x - buttonPadding,
                min.y - buttonPadding,
                max.x + buttonPadding,
                max.y + buttonPadding
            ));

        }

        if (customHighlight)
        {
            foreach (RectTransform target in highlightedUI)
            {
                AddUIHole(target);
            }
        }
        // Dividir la pantalla en rectangulos

        List<float> xs = new List<float>();
        List<float> ys = new List<float>();

        xs.Add(area.xMin);
        xs.Add(area.xMax);

        ys.Add(area.yMin);
        ys.Add(area.yMax);

        foreach (Rect hole in holes)
        {
            xs.Add(hole.xMin);
            xs.Add(hole.xMax);

            ys.Add(hole.yMin);
            ys.Add(hole.yMax);
        }

        xs.Sort();
        ys.Sort();

        // Dibujar solo fuera de los huecos

        for (int x = 0; x < xs.Count - 1; x++)
        {
            for (int y = 0; y < ys.Count - 1; y++)
            {
                Rect part = Rect.MinMaxRect(
                    xs[x],
                    ys[y],
                    xs[x + 1],
                    ys[y + 1]
                );

                bool insideHole = false;

                foreach (Rect hole in holes)
                {
                    if (hole.Contains(part.center))
                    {
                        insideHole = true;
                        break;
                    }
                }

                if (!insideHole)
                {
                    AddQuad(vh, part);
                }
            }
        }
    }

    void AddUIHole(RectTransform target)
    {
        if (target == null)
            return;

        Vector3[] corners = new Vector3[4];

        target.GetWorldCorners(corners);

        Vector2 min = ScreenToLocal(
            RectTransformUtility.WorldToScreenPoint(
                null, corners[0]
            )
        );

        Vector2 max = ScreenToLocal(
            RectTransformUtility.WorldToScreenPoint(
                null, corners[2]
            )
        );

        AddHole(Rect.MinMaxRect(
            min.x - buttonPadding,
            min.y - buttonPadding,
            max.x + buttonPadding,
            max.y + buttonPadding
        ));
    }

    void AddRoomHole(RoomTile room)
    {
        if (room == null)
            return;

        Vector3 worldPosition =
            room.transform.position +
            Vector3.up * roomHeight;

        Vector3 screenPosition =
            mainCamera.WorldToScreenPoint(
                worldPosition
            );

        if (screenPosition.z <= 0f)
            return;

        Vector2 center =
            ScreenToLocal(screenPosition) +
            roomOffset;

        AddHole(new Rect(
            center - roomHoleSize * 0.5f,
            roomHoleSize
        ));
    }

    void AddHole(Rect hole)
    {
        Rect area = rectTransform.rect;

        float xMin = Mathf.Max(
            area.xMin, hole.xMin
        );

        float yMin = Mathf.Max(
            area.yMin, hole.yMin
        );

        float xMax = Mathf.Min(
            area.xMax, hole.xMax
        );

        float yMax = Mathf.Min(
            area.yMax, hole.yMax
        );

        if (xMax <= xMin || yMax <= yMin)
            return;

        holes.Add(Rect.MinMaxRect(
            xMin, yMin, xMax, yMax
        ));
    }

    Vector2 ScreenToLocal(Vector2 position)
    {
        RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                rectTransform,
                position,
                null,
                out Vector2 localPosition
            );

        return localPosition;
    }

    void AddQuad(VertexHelper vh, Rect rect)
    {
        if (rect.width <= 0f ||
            rect.height <= 0f)
            return;

        int index = vh.currentVertCount;

        vh.AddVert(
            new Vector3(rect.xMin, rect.yMin),
            color, Vector2.zero
        );

        vh.AddVert(
            new Vector3(rect.xMin, rect.yMax),
            color, Vector2.zero
        );

        vh.AddVert(
            new Vector3(rect.xMax, rect.yMax),
            color, Vector2.zero
        );

        vh.AddVert(
            new Vector3(rect.xMax, rect.yMin),
            color, Vector2.zero
        );

        vh.AddTriangle(
            index, index + 1, index + 2
        );

        vh.AddTriangle(
            index, index + 2, index + 3
        );
    }
}

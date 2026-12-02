
using UnityEngine;

public class RoomTile : MonoBehaviour
{
    public enum RoomType
    {
        Entrance,
        Corridor,
        Enemy,
        Elite,
        Campfire,
        Exit
    }

    [Header("Configuracion")]
    public RoomType roomType;
    public bool isMovable = true;

    [Header("Indicadores")]
    public GameObject selectionIndicator;
    public GameObject lockIndicator;

    public bool IsVisited { get; private set; }

    public bool CanMove
    {
        get
        {
            return isMovable && !IsVisited;
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectionIndicator != null)
        {
            selectionIndicator.SetActive(
                selected && CanMove
            );
        }
    }

    public void SetVisited(bool visited)
    {
        IsVisited = visited;

        if (lockIndicator != null)
        {
            lockIndicator.SetActive(visited);
        }

        if (visited)
        {
            SetSelected(false);
        }
    }
}

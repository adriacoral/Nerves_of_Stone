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

    public RoomType roomType;

    public bool isMovable = true;

    public GameObject selectionIndicator;

    public void SetSelected(bool selected)
    {
        if (selectionIndicator != null)
        {
            selectionIndicator.SetActive(selected);
        }
    }
}
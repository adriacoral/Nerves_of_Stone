
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class BoardManager : MonoBehaviour
{
    [Header("Referencias")]
    public DungeonPath dungeonPath;
    public Transform boardOrigin;

    [Header("Distribucion del tablero")]
    [Min(0.01f)]
    public float spacingX = 7.35f;

    [Min(0.01f)]
    public float spacingZ = 6.75f;

    public bool invertColumns = false;
    public bool invertRows = false;

    [Header("Enemigos")]
    public GameObject enemyPrefab;

    public Vector3 enemyOffset = Vector3.zero;

    public float enemyScale = 1f;
    public float eliteScale = 1.25f;

    [Header("Correccion de pivotes")]
    public Renderer[] roomFloors = new Renderer[12];


#if UNITY_EDITOR

    // ========================================
    // 0. CORREGIR PIVOTES
    // ========================================

    [ContextMenu("0. Corregir pivotes")]
    public void CenterRoomPivots()
    {
        if (Application.isPlaying)
            return;

        if (!ValidateBoard() || !ValidateFloors())
            return;

        // Comprobar todas las habitaciones
        // antes de realizar modificaciones

        foreach (RoomTile tile in dungeonPath.rooms)
        {
            Transform room = tile.transform;

            Renderer roomRenderer =
                room.GetComponent<Renderer>();

            if (roomRenderer != null &&
                roomRenderer.enabled)
            {
                Debug.LogError(
                    room.name +
                    " tiene un Renderer activo en el padre."
                );

                return;
            }

            foreach (Collider col in
                room.GetComponents<Collider>())
            {
                if (!(col is BoxCollider))
                {
                    Debug.LogError(
                        "Collider no compatible en " +
                        room.name
                    );

                    return;
                }
            }
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName("Corregir pivotes");

        for (int i = 0;
             i < dungeonPath.rooms.Length;
             i++)
        {
            Transform room =
                dungeonPath.rooms[i].transform;

            Vector3 center =
                roomFloors[i].bounds.center;

            // Conservar la altura original

            center.y = room.position.y;

            // Guardar las posiciones de los hijos

            List<Transform> children =
                new List<Transform>();

            List<Vector3> positions =
                new List<Vector3>();

            foreach (Transform child in room)
            {
                children.Add(child);
                positions.Add(child.position);

                Undo.RecordObject(
                    child, "Conservar hijo"
                );
            }

            // Guardar la posicion de los colliders

            BoxCollider[] colliders =
                room.GetComponents<BoxCollider>();

            Vector3[] colliderCenters =
                new Vector3[colliders.Length];

            for (int c = 0; c < colliders.Length; c++)
            {
                Undo.RecordObject(
                    colliders[c],
                    "Conservar collider"
                );

                colliderCenters[c] =
                    room.TransformPoint(
                        colliders[c].center
                    );
            }

            // Centrar el pivote

            Undo.RecordObject(
                room, "Centrar pivote"
            );

            room.position = center;

            // Recuperar la posicion de los hijos

            for (int j = 0; j < children.Count; j++)
            {
                children[j].position = positions[j];

                RecordPrefabChanges(children[j]);
            }

            // Recuperar la posicion de los colliders

            for (int c = 0; c < colliders.Length; c++)
            {
                colliders[c].center =
                    room.InverseTransformPoint(
                        colliderCenters[c]
                    );

                RecordPrefabChanges(colliders[c]);
            }

            RecordPrefabChanges(room);

            Debug.Log(
                room.name + " centrada en " +
                room.position
            );
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "Pivotes corregidos correctamente."
        );
    }


    // ========================================
    // 1. DETECTAR DIMENSIONES
    // ========================================

    [ContextMenu("1. Detectar dimensiones")]
    public void DetectBoardSpacing()
    {
        if (Application.isPlaying)
            return;

        if (!ValidateBoard())
            return;

        int columns = dungeonPath.columns;
        int rows = dungeonPath.rows;

        if (columns < 2 || rows < 2)
        {
            Debug.LogError(
                "Se necesitan al menos dos filas " +
                "y dos columnas para detectar distancias."
            );

            return;
        }

        float totalX = 0f;
        float totalZ = 0f;

        int countX = 0;
        int countZ = 0;

        float signX = 0f;
        float signZ = 0f;

        // Medir la separacion entre todas
        // las habitaciones adyacentes

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                int index = row * columns + col;

                Vector3 current =
                    dungeonPath.rooms[index]
                    .transform.position;

                // Separacion horizontal

                if (col < columns - 1)
                {
                    Vector3 next =
                        dungeonPath.rooms[index + 1]
                        .transform.position;

                    float difference = next.x - current.x;

                    if (Mathf.Abs(difference) < 0.01f ||
                        (countX > 0 &&
                        Mathf.Sign(difference) != signX))
                    {
                        Debug.LogError(
                            "Separacion X incorrecta. " +
                            "Revisa los pivotes y el orden de Rooms."
                        );

                        return;
                    }

                    signX = Mathf.Sign(difference);

                    totalX += difference;
                    countX++;
                }

                // Separacion vertical

                if (row < rows - 1)
                {
                    Vector3 next =
                        dungeonPath.rooms[index + columns]
                        .transform.position;

                    float difference = next.z - current.z;

                    if (Mathf.Abs(difference) < 0.01f ||
                        (countZ > 0 &&
                        Mathf.Sign(difference) != signZ))
                    {
                        Debug.LogError(
                            "Separacion Z incorrecta. " +
                            "Revisa los pivotes y el orden de Rooms."
                        );

                        return;
                    }

                    signZ = Mathf.Sign(difference);

                    totalZ += difference;
                    countZ++;
                }
            }
        }

        float averageX = totalX / countX;
        float averageZ = totalZ / countZ;

        Undo.RecordObject(
            this, "Detectar dimensiones"
        );

        spacingX = Mathf.Abs(averageX);
        spacingZ = Mathf.Abs(averageZ);

        invertColumns = averageX < 0f;
        invertRows = averageZ > 0f;

        EditorUtility.SetDirty(this);

        RecordPrefabChanges(this);

        Debug.Log(
            "Dimensiones detectadas correctamente. " +
            "Spacing X: " + spacingX.ToString("F3") +
            " / Spacing Z: " + spacingZ.ToString("F3")
        );
    }


    // ========================================
    // 2. ALINEAR TABLERO
    // ========================================

    [ContextMenu("2. Alinear tablero")]
    public void AlignBoard()
    {
        if (Application.isPlaying)
            return;

        if (!ValidateBoard() || !ValidateFloors())
            return;

        // Evitar que las habitaciones
        // se superpongan por falta de espacio

        foreach (Renderer floor in roomFloors)
        {
            Vector3 size = floor.bounds.size;

            if (spacingX + 0.02f < size.x ||
                spacingZ + 0.02f < size.z)
            {
                Debug.LogError(
                    "La separacion es inferior al " +
                    "tamano del suelo. Aumenta Spacing."
                );

                return;
            }
        }

        Vector3 origin = boardOrigin != null
            ? boardOrigin.position
            : dungeonPath.rooms[0].transform.position;

        float directionX =
            invertColumns ? -1f : 1f;

        float directionZ =
            invertRows ? 1f : -1f;

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName("Alinear tablero");

        int movedRooms = 0;

        for (int i = 0;
             i < dungeonPath.rooms.Length;
             i++)
        {
            RoomTile room = dungeonPath.rooms[i];

            int column = i % dungeonPath.columns;
            int row = i / dungeonPath.columns;

            Vector3 position = origin + new Vector3(
                column * spacingX * directionX,
                0f,
                row * spacingZ * directionZ
            );

            Undo.RecordObject(
                room.transform,
                "Alinear habitacion"
            );

            if (Vector3.Distance(
                room.transform.position,
                position) > 0.001f)
            {
                movedRooms++;
            }

            room.transform.position = position;

            RecordPrefabChanges(room.transform);
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "Tablero alineado correctamente. " +
            "Habitaciones desplazadas: " + movedRooms +
            " de " + dungeonPath.rooms.Length
        );
    }


    // ========================================
    // 3. COLOCAR ENEMIGOS
    // ========================================

    [ContextMenu("3. Colocar enemigos")]
    public void PlaceEnemies()
    {
        if (Application.isPlaying)
            return;

        if (!ValidateBoard() || !ValidateFloors())
            return;

        if (enemyPrefab == null)
        {
            Debug.LogWarning(
                "Asigna el prefab del enemigo."
            );

            return;
        }

        if (!PrefabUtility.IsPartOfPrefabAsset(
            enemyPrefab))
        {
            Debug.LogError(
                "Enemy Prefab debe ser un prefab " +
                "de la carpeta Project."
            );

            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName("Colocar enemigos");

        int placedEnemies = 0;

        for (int i = 0;
             i < dungeonPath.rooms.Length;
             i++)
        {
            RoomTile room = dungeonPath.rooms[i];

            bool isEnemy =
                room.roomType == RoomTile.RoomType.Enemy;

            bool isElite =
                room.roomType == RoomTile.RoomType.Elite;

            if (!isEnemy && !isElite)
                continue;

            Transform enemy = null;

            // Buscar enemigos que ya existen

            foreach (Transform child in room.transform)
            {
                if (child.name == "EnemyToken" ||
                    child.name.StartsWith("EnemyToken ("))
                {
                    enemy = child;
                    break;
                }
            }

            // Crear un enemigo si no existe

            if (enemy == null)
            {
                GameObject instance =
                    PrefabUtility.InstantiatePrefab(
                        enemyPrefab,
                        room.transform
                    ) as GameObject;

                if (instance == null)
                    continue;

                instance.name = "EnemyToken";

                Undo.RegisterCreatedObjectUndo(
                    instance,
                    "Crear enemigo"
                );

                enemy = instance.transform;
            }

            Undo.RecordObject(
                enemy, "Ajustar enemigo"
            );

            Undo.RecordObject(
                enemy.gameObject,
                "Renombrar enemigo"
            );

            enemy.name = "EnemyToken";

            // Colocar el enemigo en el centro
            // y sobre la superficie del suelo

            Bounds floorBounds = roomFloors[i].bounds;

            // 1. Colocar primero el enemigo en el centro del suelo
            Vector3 position = floorBounds.center;
            enemy.position = position;
            enemy.rotation = Quaternion.identity;

            float size = isElite
                ? eliteScale
                : enemyScale;

            // 2. Compensar la escala del padre
            Vector3 parentScale = room.transform.lossyScale;

            Vector3 targetScale =
                enemyPrefab.transform.localScale * size;

            enemy.localScale = new Vector3(
                targetScale.x /
                    Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                targetScale.y /
                    Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                targetScale.z /
                    Mathf.Max(0.0001f, Mathf.Abs(parentScale.z))
            );

            // 3. Calcular los bounds reales del enemigo
            Renderer[] renderers =
                enemy.GetComponentsInChildren<Renderer>(true);

            if (renderers.Length > 0)
            {
                Bounds enemyBounds = renderers[0].bounds;

                for (int r = 1; r < renderers.Length; r++)
                {
                    enemyBounds.Encapsulate(renderers[r].bounds);
                }

                // 4. Subir o bajar el enemigo para que su base toque el suelo
                float deltaY = floorBounds.max.y - enemyBounds.min.y;

                enemy.position += new Vector3(
                    enemyOffset.x,
                    deltaY + enemyOffset.y,
                    enemyOffset.z
                );
            }
            else
            {
                // Fallback por si no encuentra renderers
                enemy.position = new Vector3(
                    floorBounds.center.x + enemyOffset.x,
                    floorBounds.max.y + enemyOffset.y,
                    floorBounds.center.z + enemyOffset.z
                );
            }

            RecordPrefabChanges(enemy);
            RecordPrefabChanges(enemy.gameObject);

            placedEnemies++;
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "Enemigos colocados correctamente: " +
            placedEnemies
        );
    }


    // ========================================
    // 4. CENTRAR BORDES BRILLANTES
    // ========================================

    [ContextMenu("4. Centrar bordes brillantes")]
    public void AlignIndicators()
    {
        if (Application.isPlaying)
            return;

        if (!ValidateBoard() || !ValidateFloors())
            return;

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName("Centrar bordes");

        int alignedIndicators = 0;

        for (int i = 0;
             i < dungeonPath.rooms.Length;
             i++)
        {
            RoomTile room = dungeonPath.rooms[i];

            Vector3 center = roomFloors[i].bounds.center;

            // Borde amarillo

            if (room.selectionIndicator != null)
            {
                if (CenterIndicator(
                    room.selectionIndicator.transform,
                    center))
                {
                    alignedIndicators++;
                }
            }

            // Borde rojo

            if (room.lockIndicator != null)
            {
                if (CenterIndicator(
                    room.lockIndicator.transform,
                    center))
                {
                    alignedIndicators++;
                }
            }

            // Borde azul

            Transform movementIndicator =
                room.transform.Find("MovementIndicator");

            if (movementIndicator != null)
            {
                if (CenterIndicator(
                    movementIndicator,
                    center))
                {
                    alignedIndicators++;
                }
            }
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log(
            "Bordes centrados correctamente: " +
            alignedIndicators
        );
    }


    bool CenterIndicator(
        Transform indicator,
        Vector3 targetCenter)
    {
        // Obtener todas las mallas del borde,
        // incluso si estan desactivadas

        MeshFilter[] meshes =
            indicator.GetComponentsInChildren<MeshFilter>(true);

        Bounds combinedBounds = new Bounds();

        bool hasBounds = false;

        foreach (MeshFilter mesh in meshes)
        {
            if (mesh.sharedMesh == null)
                continue;

            Bounds localBounds = mesh.sharedMesh.bounds;

            Vector3 min = localBounds.min;
            Vector3 max = localBounds.max;

            // Convertir los limites de la malla
            // a coordenadas globales

            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 corner = new Vector3(
                            x == 0 ? min.x : max.x,
                            y == 0 ? min.y : max.y,
                            z == 0 ? min.z : max.z
                        );

                        Vector3 worldCorner =
                            mesh.transform.TransformPoint(corner);

                        if (!hasBounds)
                        {
                            combinedBounds =
                                new Bounds(
                                    worldCorner,
                                    Vector3.zero
                                );

                            hasBounds = true;
                        }
                        else
                        {
                            combinedBounds.Encapsulate(
                                worldCorner
                            );
                        }
                    }
                }
            }
        }

        if (!hasBounds)
        {
            Debug.LogWarning(
                "No se encontraron mallas en " +
                indicator.name
            );

            return false;
        }

        // Calcular el desplazamiento necesario

        Vector3 offset =
            targetCenter - combinedBounds.center;

        // Mantener la altura original del borde

        offset.y = 0f;

        Undo.RecordObject(
            indicator, "Centrar indicador"
        );

        indicator.position += offset;

        RecordPrefabChanges(indicator);

        return true;
    }


    // ========================================
    // VALIDAR TABLERO
    // ========================================

    bool ValidateBoard()
    {
        if (dungeonPath == null)
        {
            Debug.LogError("Falta DungeonPath.");
            return false;
        }

        int expectedRooms =
            dungeonPath.columns * dungeonPath.rows;

        if (dungeonPath.columns <= 0 ||
            dungeonPath.rows <= 0 ||
            dungeonPath.rooms == null ||
            dungeonPath.rooms.Length != expectedRooms)
        {
            Debug.LogError(
                "La cantidad de habitaciones no coincide " +
                "con las filas y columnas."
            );

            return false;
        }

        HashSet<RoomTile> checkedRooms =
            new HashSet<RoomTile>();

        foreach (RoomTile room in dungeonPath.rooms)
        {
            if (room == null ||
                !checkedRooms.Add(room))
            {
                Debug.LogError(
                    "Hay habitaciones vacias o repetidas."
                );

                return false;
            }
        }

        return true;
    }


    // ========================================
    // VALIDAR SUELOS
    // ========================================

    bool ValidateFloors()
    {
        if (roomFloors == null ||
            roomFloors.Length != dungeonPath.rooms.Length)
        {
            Debug.LogError(
                "Asigna un suelo por habitacion."
            );

            return false;
        }

        for (int i = 0;
             i < dungeonPath.rooms.Length;
             i++)
        {
            Transform room =
                dungeonPath.rooms[i].transform;

            if (roomFloors[i] == null ||
                roomFloors[i].transform == room ||
                !roomFloors[i].transform.IsChildOf(room))
            {
                Debug.LogError(
                    "Revisa el suelo asignado a " +
                    room.name + " en Element " + i
                );

                return false;
            }
        }

        return true;
    }


    // ========================================
    // GUARDAR CAMBIOS EN PREFABS
    // ========================================

    void RecordPrefabChanges(UnityEngine.Object target)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(target))
        {
            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    target
                );
        }
    }

#endif
}

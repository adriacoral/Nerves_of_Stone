
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HeroMovement : MonoBehaviour
{
    [Header("Referencias")]
    public Transform hero;
    public Transform routeAnchor;
    public Transform[] heroes = new Transform[3];

    public DungeonPath dungeonPath;
    public RoomManager roomManager;
    public Button advanceButton;
    public ExpeditionStats expeditionStats;
    public StressBarFeedback stressBarFeedback;
    public GoldFeedback goldFeedback;

    [Header("Movimiento general")]
    public float heroHeight = 0f;
    public float roomWaitTime = 0.15f;
    public float preparationTime = 0.5f;

    [Header("Salto individual")]
    public float jumpDuration = 0.35f;
    public float jumpHeight = 0.5f;
    public float heroDelay = 0.08f;
    public float tiltAngle = 6f;

    public bool IsMoving { get; private set; }
    private Vector3 originalPosition;

    void Awake()
    {
        if (hero != null)
        {
            originalPosition = hero.position;
        }
    }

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

        if (heroes == null || heroes.Length == 0)
            return;

        foreach (Transform piece in heroes)
        {
            if (piece == null ||
                piece.parent != hero ||
                piece == routeAnchor)
            {
                Debug.LogWarning("Revisa los heroes asignados");
                return;
            }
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

        if (expeditionStats == null)
        {
            Debug.LogWarning("Falta ExpeditionStats");
            return;
        }

        expeditionStats.ResetExpedition();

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

        Vector3[] points = new Vector3[line.positionCount];

        line.GetPositions(points);

        Vector3 pivotOffset =
            hero.position - routeAnchor.position;
        // Regresar a la posicion original de la mesa
        hero.position = originalPosition;

        // Esperar a que el contador de oro se reinicie

        if (goldFeedback != null &&
            goldFeedback.isActiveAndEnabled)
        {
            yield return new WaitUntil(() =>
                goldFeedback == null ||
                !goldFeedback.isActiveAndEnabled ||
                goldFeedback.IsSettled);
        }

        // Colocar el grupo en la entrada


        // Esperar a que la barra de estres se reinicie

        if (stressBarFeedback != null &&
            stressBarFeedback.isActiveAndEnabled)
        {
            yield return new WaitUntil(() =>
                stressBarFeedback == null ||
                !stressBarFeedback.isActiveAndEnabled ||
                stressBarFeedback.IsSettled);
        }


        // Preparar a los heroes en la mesa

        yield return new WaitForSeconds(preparationTime);

        // Calcular la posicion de la entrada

        Vector3 entrancePosition = points[0] +
            pivotOffset + Vector3.up * heroHeight;

        // Saltar desde la mesa hasta la entrada

        yield return JumpGroup(entrancePosition);

        // Pequena pausa al aterrizar

        yield return new WaitForSeconds(roomWaitTime);

        Debug.Log("Expedicion iniciada");



        // Recorrer las habitaciones

        for (int i = 1; i < points.Length; i++)
        {
            Vector3 target = points[i] +
                pivotOffset + Vector3.up * heroHeight;

            yield return JumpGroup(target);

            // Aplicar el efecto de la habitacion
            bool survived = expeditionStats.VisitRoom(path[i]);

            // Detener la expedicion si mueren
            if (!survived)
            {
                break;
            }

            if (i < points.Length - 1)
            {
                yield return new WaitForSeconds(
                    roomWaitTime
                );
            }
        }

        Debug.Log("Los heroes han llegado a la salida");
        expeditionStats.FinishExpedition();

        IsMoving = false;
        roomManager.SetRoomsLocked(false);

        if (advanceButton != null)
            advanceButton.interactable = true;
    }

    IEnumerator JumpGroup(Vector3 target)
    {
        Vector3 groupStart = hero.position;
        Vector3 displacement = target - groupStart;

        int count = heroes.Length;

        Vector3[] localPositions = new Vector3[count];
        Quaternion[] localRotations = new Quaternion[count];

        Vector3[] worldPositions = new Vector3[count];
        Quaternion[] worldRotations = new Quaternion[count];

        // Guardar la formacion original

        for (int i = 0; i < count; i++)
        {
            localPositions[i] = heroes[i].localPosition;
            localRotations[i] = heroes[i].localRotation;

            worldPositions[i] = heroes[i].position;
            worldRotations[i] = heroes[i].rotation;
        }

        float duration = Mathf.Max(0.01f, jumpDuration);
        float delay = Mathf.Max(0f, heroDelay);

        float totalDuration =
            duration + delay * (count - 1);

        Vector3 direction = displacement;
        direction.y = 0f;

        Vector3 tiltAxis = Vector3.Cross(
            Vector3.up, direction.normalized
        );

        float elapsed = 0f;

        while (elapsed < totalDuration)
        {
            // Mover el centro del grupo

            hero.position = Vector3.Lerp(
                groupStart,
                target,
                elapsed / totalDuration
            );

            // Animar cada heroe individualmente

            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Clamp01(
                    (elapsed - i * delay) / duration
                );

                float horizontal =
                    Mathf.SmoothStep(0f, 1f, t);

                // Subida suave y caida mas rapida

                float arc;

                if (t < 0.6f)
                {
                    arc = Mathf.Sin(
                        (t / 0.6f) * Mathf.PI * 0.5f
                    );
                }
                else
                {
                    arc = Mathf.Cos(
                        ((t - 0.6f) / 0.4f) *
                        Mathf.PI * 0.5f
                    );
                }

                float height = arc * jumpHeight;

                heroes[i].position =
                    worldPositions[i] +
                    displacement * horizontal +
                    Vector3.up * height;

                // Pequena inclinacion durante el salto

                float tilt = Mathf.Sin(
                    t * Mathf.PI * 2f
                ) * tiltAngle;

                if (tiltAxis.sqrMagnitude > 0.001f)
                {
                    heroes[i].rotation =
                        Quaternion.AngleAxis(tilt, tiltAxis) *
                        worldRotations[i];
                }
            }

            elapsed += Time.deltaTime;

            yield return null;
        }

        // Recuperar la formacion exacta al aterrizar

        hero.position = target;

        for (int i = 0; i < count; i++)
        {
            heroes[i].localPosition = localPositions[i];
            heroes[i].localRotation = localRotations[i];
        }
    }
}

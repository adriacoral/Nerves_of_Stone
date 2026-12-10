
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
    public HeroDeathFeedback deathFeedback;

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
    private bool expeditionActive = false;
    public bool ExpeditionActive => expeditionActive;
    public RandomMovementFeedback randomMovementFeedback;
    void Awake()
    {
        if (hero != null)
        {
            originalPosition = hero.position;
        }
    }

    public void InitializeAtEntrance()
    {
        // Reiniciar la expedicion

        dungeonPath.ResetTraversal();
        expeditionStats.ResetExpedition();

        if (deathFeedback != null)
        {
            deathFeedback.ResetHeroes();
        }

        RoomTile entrance = dungeonPath.CurrentRoom;

        if (entrance == null)
            return;

        // Calcular la posicion de los heroes

        Vector3 pivotOffset =
            hero.position - routeAnchor.position;

        Vector3 targetPosition =
            entrance.transform.position +
            Vector3.up * dungeonPath.pathHeight +
            Vector3.up * heroHeight +
            pivotOffset;

        // Colocar directamente a los heroes

        hero.position = targetPosition;

        // Iniciar la expedicion

        dungeonPath.SetCurrentRoom(entrance);

        expeditionActive = true;

        roomManager.SetTurnSwapLimit(true);
    }
    public void StartExpedition()
    {
        if (TutorialManager.BlockGameplay)
            return;

        if (PauseMenu.IsPaused)
            return;

        if (IsMoving)
            return;

        if (hero == null ||
            routeAnchor == null ||
            dungeonPath == null ||
            roomManager == null ||
            expeditionStats == null)
        {
            return;
        }

        if (roomManager.IsSwapping)
            return;

        if (heroes == null || heroes.Length == 0)
            return;

        foreach (Transform individualHero in heroes)
        {
            if (individualHero == null ||
                individualHero.parent != hero ||
                individualHero == routeAnchor)
            {
                return;
            }
        }

        // Comprobar si existe una siguiente habitacion

        if (expeditionActive &&
            dungeonPath.PossibleRooms.Count == 0)
        {
            return;
        }

        StartCoroutine(FollowPath());
    }



    IEnumerator FollowPath()
    {
        IsMoving = true;

        roomManager.SetRoomsLocked(true);

        if (advanceButton != null)
        {
            advanceButton.interactable = false;
        }

        // INICIO DE UNA NUEVA EXPEDICION

        if (!expeditionActive)
        {
            hero.position = originalPosition;

            if (deathFeedback != null)
            {
                deathFeedback.ResetHeroes();
            }

            dungeonPath.ResetTraversal();

            expeditionStats.ResetExpedition();

            // Esperar al reinicio de la interfaz

            yield return new WaitUntil(() =>
                stressBarFeedback == null ||
                !stressBarFeedback.isActiveAndEnabled ||
                stressBarFeedback.IsSettled
            );

            yield return new WaitUntil(() =>
                goldFeedback == null ||
                !goldFeedback.isActiveAndEnabled ||
                goldFeedback.IsSettled
            );

            yield return new WaitForSeconds(
                preparationTime
            );

            RoomTile entrance =
                dungeonPath.CurrentRoom;

            if (entrance != null)
            {
                Vector3 pivotOffset =
                    hero.position - routeAnchor.position;

                Vector3 entrancePosition =
                    entrance.transform.position +
                    Vector3.up * dungeonPath.pathHeight +
                    Vector3.up * heroHeight +
                    pivotOffset;

                yield return JumpGroup(
                    entrancePosition
                );

                dungeonPath.SetCurrentRoom(entrance);

                expeditionActive =
                    !expeditionStats.IsDead;

                yield return new WaitForSeconds(
                    roomWaitTime
                );
            }
        }

        // AVANZAR UNA HABITACION

        else if (dungeonPath.PossibleRooms.Count > 0)
        {

            // Elegir una habitacion aleatoria

            int randomIndex = UnityEngine.Random.Range(
                0,
                dungeonPath.PossibleRooms.Count
            );

            RoomTile nextRoom =
                dungeonPath.PossibleRooms[randomIndex];
            if (randomMovementFeedback != null)
            {
                yield return randomMovementFeedback.PlayRoulette(
                    nextRoom
                );
            }

            Debug.Log(
                "Destino aleatorio: " +
                nextRoom.roomType
            );


            Vector3 pivotOffset =
                hero.position - routeAnchor.position;

            Vector3 target =
                nextRoom.transform.position +
                Vector3.up * dungeonPath.pathHeight +
                Vector3.up * heroHeight +
                pivotOffset;

            // Saltar a la siguiente habitacion

            yield return JumpGroup(target);
            if (randomMovementFeedback != null)
            {
                randomMovementFeedback.HideAll();
            }

            // Aplicar locura y oro

            bool survived =
                expeditionStats.VisitRoom(nextRoom);

            // Bloquear la habitacion y actualizar ruta

            dungeonPath.SetCurrentRoom(nextRoom);
            // Animacion de muerte

            if (!survived && deathFeedback != null)
            {
                yield return deathFeedback.PlayDeath();
            }

            yield return new WaitForSeconds(
                roomWaitTime
            );

            // Comprobar el final de la expedicion

            if (!survived ||
                nextRoom.roomType ==
                RoomTile.RoomType.Exit)
            {
                expeditionStats.FinishExpedition();

                expeditionActive = false;
            }
        }

        // Preparar los intercambios del siguiente turno

        roomManager.SetTurnSwapLimit(expeditionActive);

        // Devolver el control al jugador

        IsMoving = false;

        roomManager.SetRoomsLocked(false);

        if (advanceButton != null)
        {
            advanceButton.interactable = true;
        }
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
    void LateUpdate()
    {
        if (advanceButton == null ||
            roomManager == null ||
            dungeonPath == null)
        {
            return;
        }

        bool hasValidPath =
            !expeditionActive ||
            dungeonPath.PossibleRooms.Count > 0;

        advanceButton.interactable =
            !TutorialManager.BlockGameplay &&
            !PauseMenu.IsPaused &&
            !IsMoving &&
            !roomManager.IsSwapping &&
            hasValidPath;
    }
}


using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TutorialManager : MonoBehaviour
{
    [Header("Interfaz")]
    public GameObject tutorialPanel;
    public TMP_Text tutorialTitle;
    public TMP_Text tutorialDescription;

    [Header("Referencias")]
    public HeroMovement heroMovement;
    public DungeonPath dungeonPath;
    public ExpeditionStats expeditionStats;

    private bool messageOpen;
    private bool expeditionStarted;

    private readonly HashSet<string> shownMessages =
        new HashSet<string>();

    private readonly Queue<(string title, string body)>
        pendingMessages =
        new Queue<(string title, string body)>();

    [Header("Tutorial guiado")]
    public TutorialSpotlight spotlight;
    public GameObject continueButton;

    private bool firstMoveTutorial = true;
    private bool tutorialReady = false;
    public static bool BlockGameplay { get; private set; }

    public GameObject tutorialDimmer;
    private bool swapTutorialActive;
    private int swapsBeforeTutorial;

    [Header("Elementos del HUD")]
public RectTransform goldHUD;
public RectTransform madnessHUD;


    IEnumerator Start()
    {
        tutorialPanel.SetActive(false);
        spotlight.gameObject.SetActive(false);

        // Bloquear la seleccion de habitaciones
        heroMovement.roomManager.SetRoomsLocked(true);

        yield return null;

        // Colocar los heroes en la entrada
        heroMovement.InitializeAtEntrance();

        expeditionStarted = heroMovement.ExpeditionActive;

        shownMessages.Add("intro");
        shownMessages.Add("movement");

        // Ocultar el boton Entendido
        continueButton.SetActive(false);

        // Mostrar el tutorial guiado
        tutorialPanel.SetActive(true);
        spotlight.gameObject.SetActive(true);

        tutorialReady = true;
    }



    void LateUpdate()
    {
        if (tutorialDimmer != null)
        {
            tutorialDimmer.SetActive(false);
        }

        if (!tutorialReady)
            return;

        if (PauseMenu.IsPaused)
        {
            tutorialPanel.SetActive(false);
            spotlight.gameObject.SetActive(false);

            return;
        }

        if (firstMoveTutorial)
        {
            HandleFirstMoveTutorial();
            return;
        }
        if (swapTutorialActive)
        {
            tutorialPanel.SetActive(true);

            spotlight.gameObject.SetActive(true);

            HandleSwapTutorial();

            return;
        }

        // Detectar si la expedicion ha comenzado

        if (heroMovement.ExpeditionActive)
        {
            expeditionStarted = true;
        }

        // Ocultar al terminar la expedicion

        if (expeditionStarted &&
            !heroMovement.ExpeditionActive)
        {
            messageOpen = false;
            BlockGameplay = false;

            pendingMessages.Clear();

            tutorialPanel.SetActive(false);
            spotlight.gameObject.SetActive(false);

            return;
        }

        tutorialPanel.SetActive(messageOpen);
        spotlight.gameObject.SetActive(messageOpen);

        // Detectar nuevas situaciones

        if (heroMovement.ExpeditionActive &&
            !heroMovement.IsMoving)
        {
            CheckTutorialEvents();
        }

        // Mostrar el siguiente mensaje

        if (!messageOpen &&
            !heroMovement.IsMoving)
        {
            ShowNextMessage();
        }
    }

    void HandleFirstMoveTutorial()
    {
        // Ocultar el tutorial durante el salto
        if (heroMovement.IsMoving)
        {
            spotlight.gameObject.SetActive(false);
            tutorialPanel.SetActive(false);

            return;
        }

        // Comprobar si los heroes han avanzado
        bool hasMoved =
            dungeonPath.CurrentRoom != null &&
            dungeonPath.CurrentRoom.roomType !=
            RoomTile.RoomType.Entrance;

        if (hasMoved)
        {
            firstMoveTutorial = false;

            spotlight.gameObject.SetActive(false);
            tutorialPanel.SetActive(false);

            continueButton.SetActive(true);

            messageOpen = false;

            // Devolver el control al jugador
            heroMovement.roomManager.SetRoomsLocked(false);

            return;
        }

        // Mantener bloqueadas las habitaciones
        heroMovement.roomManager.SetRoomsLocked(true);

        spotlight.gameObject.SetActive(true);
        tutorialPanel.SetActive(true);
    }

    void CheckTutorialEvents()
    {
        AddMessage(
            "movement",
            "Un destino incierto",
            "No puedes controlar directamente a tus héroes. " +
            "Al pulsar Avanzar, caerán aleatoriamente en " +
            "una habitación adyacente disponible."
        );

        AddMessage(
            "swap",
            "Manipula tu suerte",
            "Selecciona dos habitaciones para intercambiarlas. " +
            "Puedes realizar un intercambio por turno para " +
            "reducir el peligro o acercarte a las riquezas."
        );

        // Detectar enemigos accesibles

        if (HasPossibleRoom(RoomTile.RoomType.Enemy) ||
            HasPossibleRoom(RoomTile.RoomType.Elite))
        {
            AddMessage(
                "danger",
                "El peligro acecha",
                "Las calaveras indican posibles encuentros " +
                "con enemigos. Las rojas representan élites: " +
                "ofrecen más oro, pero también aumentan " +
                "más tu locura."
            );
        }

        // Detectar hogueras accesibles

        if (HasPossibleRoom(RoomTile.RoomType.Campfire))
        {
            AddMessage(
                "campfire",
                "Un momento de descanso",
                "Las hogueras reducen la locura de tus héroes. " +
                "Intenta colocarlas cerca de ellos cuando " +
                "la situación empiece a complicarse."
            );
        }

        // Explicar las habitaciones bloqueadas

        if (dungeonPath.CurrentRoom != null &&
            dungeonPath.CurrentRoom.roomType !=
            RoomTile.RoomType.Entrance)
        {
            AddMessage(
                "visited",
                "No hay vuelta atrás",
                "Las habitaciones visitadas quedan bloqueadas. " +
                "No podrás volver a entrar en ellas " +
                "ni intercambiarlas."
            );
        }

        // Explicar la salida

        if (HasPossibleRoom(RoomTile.RoomType.Exit) &&
            expeditionStats.CurrentGold <
            expeditionStats.goldObjective)
        {
            AddMessage(
                "exit",
                "La salida",
                "Puedes intercambiar la salida como cualquier " +
                "otra habitación disponible. Pero cuidado: " +
                "escapar sin suficiente oro también " +
                "supone una derrota."
            );
        }

        // Explicar la avaricia

        if (expeditionStats.CurrentGold >=
            expeditionStats.goldObjective)
        {
            AddMessage(
                "greed",
                "¿Cuánto es suficiente?",
                "Ya tienes suficiente oro para ganar. " +
                "Puedes intentar escapar o seguir buscando " +
                "riquezas. Si la locura llega al máximo, " +
                "lo perderás todo."
            );
        }
    }

    bool HasPossibleRoom(RoomTile.RoomType type)
    {
        foreach (RoomTile room in dungeonPath.PossibleRooms)
        {
            if (room != null && room.roomType == type)
            {
                return true;
            }
        }

        return false;
    }

    void AddMessage(
        string id,
        string title,
        string body)
    {
        // Evitar mensajes repetidos

        if (!shownMessages.Add(id))
            return;

        pendingMessages.Enqueue((title, body));
    }


    void ConfigureTutorialHighlight(string title)
    {
        // Activar el modo personalizado

        spotlight.customHighlight = true;

        spotlight.highlightMovableRooms = false;
        spotlight.highlightAdvanceButton = false;
        spotlight.highlightCurrentRoom = false;

        // Limpiar las iluminaciones anteriores

        spotlight.highlightedRooms.Clear();
        spotlight.highlightedUI.Clear();

        switch (title)
        {
            case "El peligro acecha":

                foreach (RoomTile room in
                    dungeonPath.PossibleRooms)
                {
                    if (room != null &&
                        (room.roomType == RoomTile.RoomType.Enemy ||
                         room.roomType == RoomTile.RoomType.Elite))
                    {
                        spotlight.highlightedRooms.Add(room);
                    }
                }

                break;

            case "Un momento de descanso":

                foreach (RoomTile room in
                    dungeonPath.PossibleRooms)
                {
                    if (room != null &&
                        room.roomType == RoomTile.RoomType.Campfire)
                    {
                        spotlight.highlightedRooms.Add(room);
                    }
                }

                if (madnessHUD != null)
                    spotlight.highlightedUI.Add(madnessHUD);

                break;

            case "No hay vuelta atrás":

                foreach (RoomTile room in dungeonPath.rooms)
                {
                    if (room != null && room.IsVisited)
                    {
                        spotlight.highlightedRooms.Add(room);
                    }
                }

                break;

            case "La salida":

                foreach (RoomTile room in dungeonPath.rooms)
                {
                    if (room != null &&
                        room.roomType == RoomTile.RoomType.Exit)
                    {
                        spotlight.highlightedRooms.Add(room);
                    }
                }

                if (goldHUD != null)
                    spotlight.highlightedUI.Add(goldHUD);

                break;

            case "¿Cuánto es suficiente?":

                if (goldHUD != null)
                    spotlight.highlightedUI.Add(goldHUD);

                if (madnessHUD != null)
                    spotlight.highlightedUI.Add(madnessHUD);

                break;
        }

        spotlight.gameObject.SetActive(true);
    }


    void ShowNextMessage()
    {
        if (pendingMessages.Count == 0)
            return;

        var message = pendingMessages.Dequeue();

        tutorialTitle.text = message.title;
        tutorialDescription.text = message.body;

        messageOpen = true;
        BlockGameplay = true;

        if (message.title == "Manipula tu suerte")
        {
            swapTutorialActive = true;

            swapsBeforeTutorial =
                heroMovement.roomManager.CompletedSwaps;

            heroMovement.roomManager.SetRoomsLocked(false);

            continueButton.SetActive(false);

            spotlight.customHighlight = false;

            spotlight.highlightMovableRooms = true;
            spotlight.highlightAdvanceButton = false;
            spotlight.highlightCurrentRoom = false;

            spotlight.gameObject.SetActive(true);
        }
        else
        {
            heroMovement.roomManager.SetRoomsLocked(true);

            continueButton.SetActive(true);

            ConfigureTutorialHighlight(message.title);
        }

        tutorialPanel.SetActive(true);
    }

    public void CloseMessage()
    {
        if (firstMoveTutorial || swapTutorialActive)
            return;

        messageOpen = false;
        BlockGameplay = false;

        heroMovement.roomManager.SetRoomsLocked(false);

        tutorialPanel.SetActive(false);

        spotlight.gameObject.SetActive(false);

        spotlight.customHighlight = false;
        spotlight.highlightedRooms.Clear();
        spotlight.highlightedUI.Clear();

        spotlight.highlightMovableRooms = false;
        spotlight.highlightAdvanceButton = true;
        spotlight.highlightCurrentRoom = true;
    }

    void OnDisable()
    {
        BlockGameplay = false;
    }

    void HandleSwapTutorial()
    {
        RoomManager roomManager =
            heroMovement.roomManager;

        // Esperar a que termine el intercambio

        if (roomManager.IsSwapping)
            return;

        // Comprobar si se ha realizado un intercambio

        if (roomManager.CompletedSwaps >
            swapsBeforeTutorial)
        {
            swapTutorialActive = false;
            spotlight.gameObject.SetActive(false);

            spotlight.highlightMovableRooms = false;
            spotlight.highlightAdvanceButton = true;
            spotlight.highlightCurrentRoom = true;

            continueButton.SetActive(true);

            CloseMessage();
        }
    }

}


using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExpeditionStats : MonoBehaviour
{
    [Header("Configuracion del nivel")]
    public int initialStress = 30;
    public int maxStress = 100;
    public int goldObjective = 50;

    [Header("Pasillo")]
    public int corridorStress = 3;

    [Header("Esbirro")]
    public int enemyStress = 15;
    public int enemyGold = 10;

    [Header("Elite")]
    public int eliteStress = 30;
    public int eliteGold = 30;

    [Header("Hoguera")]
    public int campfireRecovery = 20;

    [Header("Interfaz")]
    public Slider stressBar;
    public TMP_Text stressText;
    public TMP_Text goldText;
    public TMP_Text resultText;
    [Header("Feedback audiovisual")]
    public RoomFeedback roomFeedback;

    public int CurrentStress { get; private set; }
    public int CurrentGold { get; private set; }

    public bool IsDead { get; private set; }

    void Start()
    {
        ResetExpedition();
    }

    public void ResetExpedition()
    {
        if (roomFeedback != null &&
    roomFeedback.goldCoinVFX != null)
        {
            roomFeedback.goldCoinVFX.ClearCoins();
        }
        CurrentStress = Mathf.Clamp(
            initialStress, 0, maxStress
        );

        CurrentGold = 0;
        IsDead = CurrentStress >= maxStress;

        if (resultText != null)
            resultText.text = "";

        UpdateUI();
    }

    public bool VisitRoom(RoomTile room)
    {
        if (IsDead)
            return false;

        int previousStress = CurrentStress;
        int previousGold = CurrentGold;

        switch (room.roomType)
        {
            case RoomTile.RoomType.Corridor:
                CurrentStress += corridorStress;
                break;

            case RoomTile.RoomType.Enemy:
                CurrentStress += enemyStress;
                CurrentGold += enemyGold;
                break;

            case RoomTile.RoomType.Elite:
                CurrentStress += eliteStress;
                CurrentGold += eliteGold;
                break;

            case RoomTile.RoomType.Campfire:
                CurrentStress -= campfireRecovery;
                break;
        }

        CurrentStress = Mathf.Clamp(
            CurrentStress, 0, maxStress
        );

        if (CurrentStress >= maxStress)
        {
            IsDead = true;
            CurrentGold = 0;

            if (roomFeedback != null &&
                roomFeedback.goldCoinVFX != null)
            {
                roomFeedback.goldCoinVFX.ClearCoins();
            }

            ShowResult("Derrota: estrés máximo");
        }


        UpdateUI();

        // Calcular los cambios reales

        int stressChange = CurrentStress - previousStress;
        int goldChange = CurrentGold - previousGold;

        // Mostrar los numeros flotantes

        if (roomFeedback != null)
        {
            roomFeedback.ShowFeedback(
                room,
                stressChange,
                goldChange
            );
        }

        Debug.Log(
            "Sala: " + room.roomType +
            " | Estres: " + CurrentStress +
            " | Oro: " + CurrentGold
        );


        return !IsDead;
    }

    public void FinishExpedition()
    {
        if (IsDead)
            return;

        if (CurrentGold >= goldObjective)
        {
            ShowResult("¡Nivel superado!");
        }
        else
        {
            ShowResult("Derrota: oro insuficiente");
        }
    }

    void ShowResult(string message)
    {
        Debug.Log(message);

        if (resultText != null)
            resultText.text = message;
    }

    void UpdateUI()
    {
        if (stressBar != null)
        {
            stressBar.maxValue = maxStress;
            stressBar.value = CurrentStress;
        }

        if (stressText != null)
        {
            stressText.text =
                CurrentStress + " / " + maxStress;
        }

        if (goldText != null)
        {
            goldText.text =
                CurrentGold + " / " + goldObjective;
        }
    }
}

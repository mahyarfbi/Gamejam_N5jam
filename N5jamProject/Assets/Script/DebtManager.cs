using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class DebtManager : MonoBehaviourPunCallbacks
{
    public static DebtManager Instance { get; private set; }

    [Header("Debt")]
    public int startingDebt = 100;
    public int currentDebt;   // بدهی خودت
    public int rivalDebt;     // بدهی رقیب

    [Header("Rewards")]
    public int marinaraReward = 8;
    public int margheritaReward = 10;
    public int pepperoniReward = 14;
    public int funghiReward = 14;
    public int pepperoniMushroomReward = 20;
    public int vegetarianaReward = 22;
    public int seafoodReward = 28;
    public int sheetPenalty = 5;

    [Header("Game State")]
    public bool gameEnded = false;
    public bool iWon = false;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        currentDebt = startingDebt;
        rivalDebt = startingDebt;
    }

    public void OnPizzaSold(PizzaType type)
    {
        if (gameEnded) return;

        int reward = type switch
        {
            PizzaType.Marinara => marinaraReward,
            PizzaType.Margherita => margheritaReward,
            PizzaType.Pepperoni => pepperoniReward,
            PizzaType.Funghi => funghiReward,
            PizzaType.PepperoniMushroom => pepperoniMushroomReward,
            PizzaType.Vegetariana => vegetarianaReward,
            PizzaType.Seafood => seafoodReward,
            _ => 0
        };

        ApplyDebtChange(-reward, $"Sold {type} -> -{reward}");
    }

    public void OnSheetSold()
    {
        if (gameEnded) return;
        ApplyDebtChange(sheetPenalty, $"Sheet penalty -> +{sheetPenalty}");
    }

    void ApplyDebtChange(int delta, string log)
    {
        currentDebt += delta;
        if (currentDebt < 0) currentDebt = 0;

        Debug.Log($"[Debt] {log} | Your Debt: {currentDebt}");

        // ارسال بدهی جدید به رقیب
        if (PhotonNetwork.InRoom && photonView != null)
        {
            photonView.RPC(nameof(RPC_UpdateRivalDebt), RpcTarget.Others, currentDebt);
        }

        if (currentDebt <= 0 && !gameEnded)
        {
            if (PhotonNetwork.InRoom && photonView != null)
            {
                photonView.RPC(nameof(RPC_DeclareWinner), RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber);
            }
            else
            {
                DeclareWinnerLocally(true);
            }
        }
    }

    [PunRPC]
    void RPC_UpdateRivalDebt(int newDebt)
    {
        rivalDebt = newDebt;
        Debug.Log($"[Debt] Rival Debt = {rivalDebt}");
    }

    [PunRPC]
    void RPC_DeclareWinner(int winnerActorNumber)
    {
        bool localWon = PhotonNetwork.LocalPlayer.ActorNumber == winnerActorNumber;
        DeclareWinnerLocally(localWon);
    }

    void DeclareWinnerLocally(bool localPlayerWon)
    {
        if (gameEnded) return;
        gameEnded = true;
        iWon = localPlayerWon;

        Debug.Log(iWon ? "🏆 YOU WIN!" : "💀 YOU LOSE!");
    }

    public int GetMyDebt() => currentDebt;
    public int GetRivalDebt() => rivalDebt;
    public bool IsDebtPaid => currentDebt <= 0;
}
using UnityEngine;

public class DebtManager : MonoBehaviour
{
    public static DebtManager Instance { get; private set; }

    [Header("Debt")]
    public int startingDebt = 100;
    public int currentDebt;

    [Header("Rewards")]
    public int margheritaReward = 10;
    public int pepperoniReward = 15;
    public int meatLoversReward = 25;
    public int sheetPenalty = 5;

    public bool IsDebtPaid => currentDebt <= 0;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        currentDebt = startingDebt;
    }

    public void OnPizzaSold(PizzaType type)
    {
        int reward = type switch
        {
            PizzaType.Margherita => margheritaReward,
            PizzaType.Pepperoni => pepperoniReward,
            //PizzaType.MeatLovers => meatLoversReward,
            _ => 0
        };

        currentDebt -= reward;
        if (currentDebt < 0) currentDebt = 0;

        Debug.Log($"[Debt] Sold {type} → -{reward} → {currentDebt}");

        if (IsDebtPaid)
        {
            Debug.Log("🏆 DEBT PAID! (local)");
            // 🆕 بعداً: اینجا RPC بفرست به رقیب
        }
    }

    public void OnSheetSold()
    {
        currentDebt += sheetPenalty;
        Debug.Log($"[Debt] Sheet → +{sheetPenalty} → {currentDebt}");
    }
}
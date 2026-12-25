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
            PizzaType.Marinara => 8,
            PizzaType.Margherita => 10,
            PizzaType.Pepperoni => 14,
            PizzaType.Funghi => 14,
            PizzaType.PepperoniMushroom => 20,
            PizzaType.Vegetariana => 22,
            PizzaType.Seafood => 28,
            _ => 0
        };

        currentDebt -= reward;
        if (currentDebt < 0) currentDebt = 0;

        Debug.Log($"[Debt] Sold {type} → -{reward} → {currentDebt}");
    }

    public void OnSheetSold()
    {
        currentDebt += sheetPenalty;
        Debug.Log($"[Debt] Sheet → +{sheetPenalty} → {currentDebt}");
    }
}
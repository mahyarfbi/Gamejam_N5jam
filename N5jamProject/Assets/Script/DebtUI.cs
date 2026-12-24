using TMPro;
using UnityEngine;

public class DebtUI : MonoBehaviour
{
    public TMP_Text debtText;

    void Update()
    {
        if (DebtManager.Instance == null || debtText == null) return;

        int debt = DebtManager.Instance.currentDebt;
        int start = DebtManager.Instance.startingDebt;

        debtText.text = $"Debt: {debt} / {start}";

        if (debt <= 0)
            debtText.text = "DEBT PAID!";
    }
}
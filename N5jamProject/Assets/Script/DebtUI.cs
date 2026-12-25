using TMPro;
using UnityEngine;

public class DebtUI : MonoBehaviour
{
    public TMP_Text myDebtText;

    void Update()
    {
        if (DebtManager.Instance == null || myDebtText == null) return;

        int debt = DebtManager.Instance.currentDebt;
        int start = DebtManager.Instance.startingDebt;

        if (debt <= 0)
            myDebtText.text = "DEBT PAID!";
        else
            myDebtText.text = $"YOUR DEBT: {debt} / {start}";
    }
}
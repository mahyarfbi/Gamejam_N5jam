using System.Collections.Generic;
using UnityEngine;

public class PizzaTray : MonoBehaviour
{
    public Transform putPoint;

    public bool HasDough => putPoint.childCount > 0;

    public GameObject Dough => HasDough ? putPoint.GetChild(0).gameObject : null;

    public bool CanPlace(AllItem item)
    {
        // خمیر فقط وقتی سینی خالیه
        if (item.ingredientType == IngredientType.Dough)
            return !HasDough;

        // ماده روی خمیر: خمیر باید باشه
        if (!HasDough) return false;

        // زیرآبجکت همنام با enum رو نگاه کن
        Transform visual = Dough.transform.Find(item.ingredientType.ToString());
        if (visual == null) return false;

        // اگه هنوز خاموشه یعنی جا داره؛ اگه روشنه یعنی قبلاً گذاشته شده
        return !visual.gameObject.activeSelf;
    }
}


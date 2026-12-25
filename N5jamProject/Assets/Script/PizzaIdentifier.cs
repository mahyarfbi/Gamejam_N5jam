using UnityEngine;

public static class PizzaIdentifier
{
    public static PizzaType? Identify(GameObject pizzaRoot)
    {
        if (pizzaRoot == null) return null;

        bool hasSauce = IsActiveAny(pizzaRoot, "Sauce", "sauce");
        bool hasCheese = IsActiveAny(pizzaRoot, "Cheese", "cheese");
        bool hasPepperoni = IsActiveAny(pizzaRoot, "Pepperoni", "pepperoni");
        bool hasHerbs = IsActiveAny(pizzaRoot, "Herbs", "herbs", "Herb");
        bool hasMushroom = IsActiveAny(pizzaRoot, "Mushroom", "mushroom");
        bool hasShrimp = IsActiveAny(pizzaRoot, "Shrimp", "shrimp");
        bool hasTomato = IsActiveAny(pizzaRoot, "Tomato", "tomato");
        bool hasBellPepper = IsActiveAny(pizzaRoot, "BellPepper", "Bellpepper", "Bell Pepper");

        Debug.Log($"[PizzaIdentify] Sauce={hasSauce} Cheese={hasCheese} Pepp={hasPepperoni} Herbs={hasHerbs} Mush={hasMushroom} Shrimp={hasShrimp} Tom={hasTomato} Bell={hasBellPepper}");

        // 1. Marinara (بدون پنیر)
        if (hasSauce && !hasCheese && hasTomato && hasHerbs &&
            !hasPepperoni && !hasMushroom && !hasShrimp && !hasBellPepper)
            return PizzaType.Marinara;

        // بقیه حتماً سس و پنیر دارن
        if (!hasSauce || !hasCheese) return null;

        // 2. Margherita
        if (hasTomato && hasHerbs &&
            !hasPepperoni && !hasMushroom && !hasShrimp && !hasBellPepper)
            return PizzaType.Margherita;

        // 3. Pepperoni
        if (hasPepperoni && !hasMushroom && !hasTomato && !hasShrimp && !hasHerbs && !hasBellPepper)
            return PizzaType.Pepperoni;

        // 4. Funghi
        if (hasMushroom && !hasPepperoni && !hasTomato && !hasShrimp && !hasHerbs && !hasBellPepper)
            return PizzaType.Funghi;

        // 5. PepperoniMushroom
        if (hasPepperoni && hasMushroom && !hasTomato && !hasShrimp && !hasHerbs && !hasBellPepper)
            return PizzaType.PepperoniMushroom;

        // 6. Vegetariana: سس + پنیر + قارچ + گوجه + فلفل دلمه‌ای + سبزی
        if (hasMushroom && hasTomato && hasBellPepper && hasHerbs && !hasPepperoni && !hasShrimp)
            return PizzaType.Vegetariana;

        // 7. Seafood
        if (hasShrimp && hasTomato && hasHerbs && !hasPepperoni && !hasMushroom && !hasBellPepper)
            return PizzaType.Seafood;

        return null;
    }

    static bool IsActiveAny(GameObject root, params string[] names)
    {
        foreach (var name in names)
        {
            Transform t = FindDeep(root.transform, name);
            if (t != null && t.gameObject.activeSelf)
                return true;
        }
        return false;
    }

    static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;

        foreach (Transform child in parent)
        {
            Transform res = FindDeep(child, name);
            if (res != null) return res;
        }
        return null;
    }
}
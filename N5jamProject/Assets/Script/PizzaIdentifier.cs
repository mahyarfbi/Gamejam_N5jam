using UnityEngine;

public static class PizzaIdentifier
{
    public static PizzaType? Identify(GameObject pizzaRoot)
    {
        if (pizzaRoot == null) return null;

        bool hasSauce = IsActive(pizzaRoot, "Sauce");
        bool hasCheese = IsActive(pizzaRoot, "Cheese");
        bool hasPepperoni = IsActive(pizzaRoot, "Pepperoni");
        bool hasRoastBeef = IsActive(pizzaRoot, "RoastBeef");

        // اگه خواستی ببینی چی فعاله:
        // Debug.Log($"Sauce:{hasSauce} Cheese:{hasCheese} Pepperoni:{hasPepperoni} RoastBeef:{hasRoastBeef}");

        if (!hasSauce || !hasCheese) return null;

     //   if (hasPepperoni && hasRoastBeef) return PizzaType.MeatLovers;
        if (hasPepperoni) return PizzaType.Pepperoni;
        if (!hasRoastBeef) return PizzaType.Margherita;

        return null;
    }

    static bool IsActive(GameObject root, string childName)
    {
        Transform t = root.transform.Find(childName);
        return t != null && t.gameObject.activeSelf;
    }
}
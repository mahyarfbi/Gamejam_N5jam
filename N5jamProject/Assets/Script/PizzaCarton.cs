using UnityEngine;

public class PizzaCarton : MonoBehaviour
{
    [Header("Detection")]
    public bool acceptOnlyCooked = true;

    CookableItem content;

    public bool HasPizza => content != null;

    public bool CanReceive(CookableItem pizza)
    {
        if (HasPizza || pizza == null) return false;

        if (acceptOnlyCooked && pizza.CurrentState != PizzaState.Cooked)
        {
            Debug.Log(pizza.CurrentState == PizzaState.Raw
                ? "Pizza is RAW, cannot package"
                : "Pizza is BURNT, cannot package");
            return false;
        }

        return true;
    }

    public void ReceivePizza(CookableItem pizza)
    {
        if (!CanReceive(pizza)) return;

        content = pizza;

        // 1) فیزیک کارتن خاموش بشه
        var cartonRb = GetComponent<Rigidbody>();
        if (cartonRb != null)
        {
            cartonRb.isKinematic = true;
            cartonRb.linearVelocity = Vector3.zero;
            cartonRb.angularVelocity = Vector3.zero;
        }

        // 2) کارتن فرزند پیتزا بشه
        transform.SetParent(pizza.transform, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        // 3) بسته‌بندی شد
        pizza.SetPackaged(true);

        // 4) تشخیص و تغییر نام/مدل
        DetectAndIdentify(pizza);

        // 5) فیزیک پیتزا خاموش
        var pizzaCol = pizza.GetComponent<Collider>();
        if (pizzaCol != null) pizzaCol.enabled = false;

        var pizzaRb = pizza.GetComponent<Rigidbody>();
        if (pizzaRb != null)
        {
            pizzaRb.isKinematic = true;
            pizzaRb.linearVelocity = Vector3.zero;
            pizzaRb.angularVelocity = Vector3.zero;
        }

        // 6) Collider کارتن خاموش بشه
        var cartonCol = GetComponent<Collider>();
        if (cartonCol != null) cartonCol.enabled = false;
    }

    void DetectAndIdentify(CookableItem pizza)
    {
        PizzaType? type = PizzaIdentifier.Identify(pizza.gameObject);

        if (type.HasValue)
        {
            pizza.SetIdentifiedType(type.Value);
            pizza.gameObject.name = type.Value.ToString();
            SwitchModel(pizza, type.Value.ToString());
            Debug.Log($"IDENTIFIED: {type.Value} (state: {pizza.CurrentState})");
        }
        else
        {
            pizza.SetIdentifiedType(null);
            pizza.gameObject.name = "Sheet";
            SwitchModel(pizza, "Sheet");
            Debug.Log("IDENTIFIED: Sheet (invalid toppings or plain dough)");
        }
    }

    // 🎨 تغییر مدل: اگه زیرآبجکت‌هایی به اسم Model_Margherita / Model_Pepperoni / Model_MeatLovers / Model_Sheet داری
    void SwitchModel(CookableItem pizza, string modelKey)
    {
        string[] keys = {
        "Margherita",
        "Pepperoni",
        "Funghi",
        "Vegetariana",
        "PepperoniMushroom",
        "Seafood",
        "Marinara",
        "Sheet"
    };

        foreach (var key in keys)
        {
            Transform model = pizza.transform.Find("Model_" + key);
            if (model != null)
                model.gameObject.SetActive(key == modelKey);
        }
    }
}
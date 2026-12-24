using UnityEngine;

public enum PizzaState { Raw, Cooked, Burnt }

public class CookableItem : MonoBehaviour
{
    public PizzaState CurrentState { get; private set; } = PizzaState.Raw;

    public PizzaType? IdentifiedType { get; private set; }
    public bool IsPackaged { get; private set; }

    [Header("Tints")]
    public Color rawTint = Color.white;
    public Color cookedTint = new Color(0.85f, 0.6f, 0.3f);
    public Color burntTint = new Color(0.15f, 0.1f, 0.05f);

    Renderer[] renderers;
    Color[] originalColors;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originalColors[i] = renderers[i].material.color;
    }

    public void SetState(PizzaState state)
    {
        CurrentState = state;
        if (renderers == null || renderers.Length == 0) return;

        Color tint = state switch
        {
            PizzaState.Raw => rawTint,
            PizzaState.Cooked => cookedTint,
            PizzaState.Burnt => burntTint,
            _ => rawTint
        };

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].material.color = originalColors[i] * tint;
        }
    }

    public void SetIdentifiedType(PizzaType? type)
    {
        IdentifiedType = type;
    }

    public void SetPackaged(bool packaged)
    {
        IsPackaged = packaged;
    }
}
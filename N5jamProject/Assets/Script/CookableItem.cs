using System.Collections.Generic;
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

    [Header("Optional Filters")]
    [Tooltip("اگر خالی باشد همه‌ی رندررهای فرزند تینت می‌شوند. اگر پر شود فقط همین‌ها تینت می‌شوند.")]
    public Renderer[] targetRenderers;

    [Tooltip("اگر خالی باشد همه‌ی متریال‌های هر رندرر کپی و تینت می‌شوند.")]
    public Material[] targetMaterials;

    Material[] runtimeMaterials;
    Color[] originalColors;

    void Awake()
    {
        CacheOriginalColors();
        ApplyStateTint(CurrentState);
    }

    void CacheOriginalColors()
    {
        var mats = new List<Material>();
        var cols = new List<Color>();

        // حالت ۱: متریال‌های مشخص‌شده در Inspector
        if (targetMaterials != null && targetMaterials.Length > 0)
        {
            foreach (var src in targetMaterials)
            {
                if (src == null) continue;
                mats.Add(new Material(src));
                cols.Add(src.color);
            }

            // اعمال روی رندررهایی که این متریال‌ها را دارند (یا همه)
            if (targetRenderers == null || targetRenderers.Length == 0)
                targetRenderers = GetComponentsInChildren<Renderer>(true);

            foreach (var r in targetRenderers)
            {
                if (r == null) continue;
                r.materials = mats.ToArray();
            }

            runtimeMaterials = mats.ToArray();
            originalColors = cols.ToArray();
            return;
        }

        // حالت ۲: همه‌ی رندررها و همه‌ی اسلات‌های متریال
        if (targetRenderers == null || targetRenderers.Length == 0)
            targetRenderers = GetComponentsInChildren<Renderer>(true);

        foreach (var r in targetRenderers)
        {
            if (r == null) continue;

            Material[] srcMats = r.sharedMaterials;
            Material[] copies = new Material[srcMats.Length];

            for (int i = 0; i < srcMats.Length; i++)
            {
                if (srcMats[i] == null) continue;
                copies[i] = new Material(srcMats[i]);
                mats.Add(copies[i]);
                cols.Add(srcMats[i].color);
            }

            r.materials = copies;
        }

        runtimeMaterials = mats.ToArray();
        originalColors = cols.ToArray();
    }

    public void SetState(PizzaState state)
    {
        CurrentState = state;
        ApplyStateTint(state);
    }

    void ApplyStateTint(PizzaState state)
    {
        if (runtimeMaterials == null || runtimeMaterials.Length == 0) return;

        Color tint = state switch
        {
            PizzaState.Raw => rawTint,
            PizzaState.Cooked => cookedTint,
            PizzaState.Burnt => burntTint,
            _ => rawTint
        };

        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            if (runtimeMaterials[i] == null) continue;
            runtimeMaterials[i].color = originalColors[i] * tint;
        }
    }

    public void SetIdentifiedType(PizzaType? type) => IdentifiedType = type;
    public void SetPackaged(bool packaged) => IsPackaged = packaged;
}
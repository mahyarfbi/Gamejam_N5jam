using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Scale")]
    public float HoverScale = 1.1f;
    public float Speed = 12f;

    [Header("Motion")]
    public float BounceAmount = 0.06f;
    public float BounceSpeed = 18f;

    Vector3 targetScale;
    Vector3 defaultScale;
    bool hover;

    void Start()
    {
        defaultScale = transform.localScale;
        targetScale = defaultScale;
    }

    void Update()
    {
        if (hover)
        {
           
            Vector3 scale = Vector3.one * (HoverScale);

            transform.localScale = Vector3.Lerp(transform.localScale, scale, Time.unscaledDeltaTime * Speed);
        }
        else
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                defaultScale,
                Time.unscaledDeltaTime * Speed);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hover = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hover = false;
    }
}
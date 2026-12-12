using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

public class HoverEnlarge : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float scaleMultiplier = 1.05f;
    
    private Vector3 originalScale;
    

    void Awake() 
    {
        originalScale = transform.localScale;
        
    }
   

    public void OnPointerEnter(PointerEventData eventData)
    {
        transform.localScale = originalScale * scaleMultiplier;
        
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = originalScale;
        
    }
}

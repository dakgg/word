using Dakgg.UI;
using UnityEngine.EventSystems;

public static class UIButtonTestExtensions
{
    // Same path a real pointer click takes: ignored when the button is not interactable.
    public static void Click(this UIButton button)
    {
        ((IPointerClickHandler)button).OnPointerClick(new PointerEventData(EventSystem.current));
    }
}

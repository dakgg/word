using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private RectTransform _rect;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;

    private void OnEnable() => Refresh();

    private void OnRectTransformDimensionsChange() => Refresh();

    private void LateUpdate()
    {
        if (_lastSafeArea != Screen.safeArea || _lastScreenSize != new Vector2Int(Screen.width, Screen.height))
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        if (Screen.width == 0 || Screen.height == 0)
        {
            return;
        }

        if (_rect == null)
        {
            _rect = (RectTransform)transform;
        }

        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        _rect.anchorMin = new Vector2(_lastSafeArea.xMin / Screen.width, _lastSafeArea.yMin / Screen.height);
        _rect.anchorMax = new Vector2(_lastSafeArea.xMax / Screen.width, _lastSafeArea.yMax / Screen.height);
        _rect.offsetMin = _rect.offsetMax = Vector2.zero;
    }
}

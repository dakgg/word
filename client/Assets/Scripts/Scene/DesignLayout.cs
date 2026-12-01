using UnityEngine;

public class DesignLayout : MonoBehaviour
{
    [SerializeField]
    private RectTransform _safeArea;
    [SerializeField]
    private RectTransform _layout;

    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;

    private void OnEnable() => RefreshLayout();

    private void OnRectTransformDimensionsChange() => RefreshLayout();

    private void LateUpdate()
    {
        if (_lastSafeArea != Screen.safeArea || _lastScreenSize != new Vector2Int(Screen.width, Screen.height))
        {
            RefreshLayout();
        }
    }

    private void RefreshLayout()
    {
        if (_safeArea == null || _layout == null || Screen.width == 0 || Screen.height == 0)
        {
            return;
        }

        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        _safeArea.anchorMin = new Vector2(_lastSafeArea.xMin / Screen.width, _lastSafeArea.yMin / Screen.height);
        _safeArea.anchorMax = new Vector2(_lastSafeArea.xMax / Screen.width, _lastSafeArea.yMax / Screen.height);
        var scale = Mathf.Min(_safeArea.rect.width / 360f, _safeArea.rect.height / 640f);
        _layout.localScale = Vector3.one * scale;
    }
}

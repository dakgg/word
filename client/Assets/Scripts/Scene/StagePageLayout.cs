using UnityEngine;
using UnityEngine.UI;

public class StagePageLayout : MonoBehaviour
{
    [SerializeField]
    private RectTransform _layoutRoot;
    [SerializeField]
    private StageScroller _scroller;

    private Vector2 _lastSize;
    private bool _hasCanvas;

    private void LateUpdate()
    {
        if (!_hasCanvas)
        {
            var canvas = GetComponentInParent<Canvas>();
            var scaler = canvas == null ? null : canvas.rootCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                return;
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390f, 844f);
            scaler.matchWidthOrHeight = 0f;
            _hasCanvas = true;
        }

        var size = ((RectTransform)transform).rect.size;
        if (_layoutRoot == null || size.x <= 0f || size == _lastSize)
        {
            return;
        }

        _lastSize = size;
        _layoutRoot.localScale = Vector3.one;
        _layoutRoot.sizeDelta = size;
        if (Application.isPlaying && _scroller != null && _scroller.ScrollRect != null)
        {
            _scroller.RefreshLayout();
        }
    }
}

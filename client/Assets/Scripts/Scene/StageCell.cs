using Dakgg.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StageCell : ReuseCell<StageListItem>
{
    [SerializeField]
    private TMP_Text _numberText;
    [SerializeField]
    private TMP_Text _titleText;
    [SerializeField]
    private TMP_Text _stateText;
    [SerializeField]
    private TMP_Text _arrowText;
    [SerializeField]
    private Image _border;

    private StageListItem _item;
    private static readonly Color s_primary = new Color32(37, 99, 235, 255);
    private static readonly Color s_muted = new Color32(99, 99, 102, 255);
    private static readonly Color s_border = new Color32(198, 198, 200, 255);

    public StageListItem Item => _item;

    public override void UpdateContent(StageListItem data)
    {
        _item = data;
        _numberText.text = data.Id.ToString("00");
        _titleText.text = data.Title;
        switch (data.State)
        {
            case StageState.Completed:
                _stateText.text = "완료 · 다시 풀기";
                break;
            case StageState.InProgress:
                _stateText.text = "진행 중 · 이어서 풀기";
                break;
            default:
                _stateText.text = "시작 전 · 선택 가능";
                break;
        }
        OnSelectionUpdate(false);
    }

    public override void OnSelectionUpdate(bool selected)
    {
        var highlighted = selected || _item?.State == StageState.InProgress;
        _numberText.color = highlighted ? s_primary : s_muted;
        _arrowText.color = _numberText.color;
        _border.color = highlighted ? s_primary : s_border;
    }
}

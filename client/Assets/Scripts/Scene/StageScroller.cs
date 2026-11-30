using System;
using Dakgg.UI;

public class StageScroller : ReuseScroller<StageListItem, StageCell>, ICellClickHandler
{
    private StageListItem _selectedItem;

    public event Action<StageListItem> StageSelected;

    protected override bool IsSelected(StageListItem cellData) => cellData == _selectedItem;

    public void OnClick(int dataIndex)
    {
        if (dataIndex < 0 || dataIndex >= CellData.Count)
        {
            return;
        }

        _selectedItem = CellData[dataIndex];
        UpdateSelection();
        StageSelected?.Invoke(_selectedItem);
    }
}

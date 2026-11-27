using UnityEngine;

/// <summary>历史表格按视口宽度展开，窄窗口横向滚动时同步表头；无需Update。</summary>
public sealed class RunHistoryTableLayout : MonoBehaviour
{
    private RectTransform content;
    private RectTransform header;
    private float minimumWidth;

    public void Initialize(RectTransform rows, RectTransform columnHeader, float minWidth)
    {
        content = rows;
        header = columnHeader;
        minimumWidth = minWidth;
        Refresh();
    }

    private void OnEnable() => Refresh();
    private void OnRectTransformDimensionsChange() => Refresh();

    private void Refresh()
    {
        if (content == null || header == null) return;
        float width = Mathf.Max(minimumWidth, ((RectTransform)transform).rect.width);
        bool widthChanged = !Mathf.Approximately(content.rect.width, width);
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        header.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        if (widthChanged)
            foreach (Transform row in content)
            {
                if (!row.gameObject.activeSelf) continue;
                if (row.GetComponent<RunRecordItem>() != null) RunHistoryPanel.LayoutRecordRow(row.gameObject);
                else if (row.GetComponent<StepCellItem>() != null) RunHistoryPanel.LayoutStepRow(row.gameObject);
            }
        AlignHeader();
    }

    public void AlignHeader()
    {
        if (content != null && header != null)
            header.anchoredPosition = new Vector2(content.anchoredPosition.x + header.rect.width * header.pivot.x, header.anchoredPosition.y);
    }
}

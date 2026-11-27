using UnityEngine;
using UnityEngine.UI;

// Builds management history on demand; data queries and device control stay in their existing owners.
public static class RunHistoryPanel
{
    private static TaskList list;
    private static Font font;
    private static readonly Color TextColor = new Color32(224, 242, 254, 255);
    private static readonly Color Muted = new Color32(125, 183, 211, 255);
    private static readonly Color Accent = new Color32(14, 165, 233, 255);
    private static readonly float[] RecordColumns = { 0, .09f, .24f, .40f, .82f, .91f, 1 };
    private static readonly float[] StepColumns = { 0, .055f, .26f, .36f, .46f, 1 };

    public static void Open(Project project, ProjectList source)
    {
        if (project == null || source == null) return;
        Canvas canvas = source.GetComponentInParent<Canvas>();
        if (canvas == null) { Debug.LogError("项目列表缺少Canvas，无法打开运行记录"); return; }
        Transform host = source.transform.parent != null ? source.transform.parent : canvas.transform;
        if (list == null || list.transform.parent != host) Build(canvas, source);
        if (list == null) return;
        list.gameObject.SetActive(true);
        list.transform.SetAsLastSibling();
        list.DetailPanel.gameObject.SetActive(false);
        list.SetProject(project, source.gameObject);
        source.gameObject.SetActive(false);
    }

    private static void Build(Canvas canvas, ProjectList source)
    {
        Transform host = source.transform.parent != null ? source.transform.parent : canvas.transform;
        GameObject row = Resources.Load<GameObject>("Run/History/TaskCell");
        GameObject step = Resources.Load<GameObject>("Run/History/StepCell");
        if (row == null || step == null) { Debug.LogError("运行历史prefab资源缺失"); return; }
        font = null;
        foreach (Text text in source.GetComponentsInChildren<Text>(true))
            if (text.font != null && text.font.HasCharacter('中')) { font = text.font; break; }
        if (font == null)
            foreach (Font candidate in Resources.FindObjectsOfTypeAll<Font>())
                if (candidate.HasCharacter('中')) { font = candidate; break; }
        if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans CJK SC", "Microsoft YaHei", "WenQuanYi Zen Hei" }, 18);

        GameObject root = Page("ProjectRunHistory", host);
        list = root.AddComponent<TaskList>();
        list.ItemPrefab = row;
        Text crumb = PageTitle(root.transform, "运行记录", "项目管理  /  项目列表  /  运行记录");
        list.BackBtn = Action(root.transform, "返回项目", false); Right(list.BackBtn.transform, 24, 24, 120, 36);
        list.RefreshBtn = Action(root.transform, "刷新", true); Right(list.RefreshBtn.transform, 156, 24, 96, 36);
        Image toolbar = Box("FilterBar", root.transform, "Main/Model/ButtonContainer"); Top(toolbar.transform, 24, 24, 104, 56);
        RunTypeChose filters = root.AddComponent<RunTypeChose>(); filters.taskList = list;
        filters.AllBtn = Action(toolbar.transform, "全部", false); Fixed(filters.AllBtn.transform, 12, 10, 96, 36);
        filters.SimBtn = Action(toolbar.transform, "仿真 / 离线模拟", false); Fixed(filters.SimBtn.transform, 116, 10, 174, 36);
        filters.RealBtn = Action(toolbar.transform, "真实运行", false); Fixed(filters.RealBtn.transform, 298, 10, 120, 36);
        foreach (Button button in new[] { filters.AllBtn, filters.SimBtn, filters.RealBtn })
        { button.image.sprite = null; button.image.color = Accent; }
        Text hint = Label(toolbar.transform, "每页 50 条", 14, "PageSize"); Right(hint.transform, 16, 10, 144, 36); hint.alignment = TextAnchor.MiddleRight; hint.color = Muted;
        list.TableContent = Table(root.transform, 174, 88, 1640, RecordColumns,
            new[] { "运行类型", "运行时间", "结果 / 原因", "运行摘要", "耗时", "操作" }, out Text empty);
        Transform footer = Footer(root.transform);
        list.StatusText = Label(footer, "", 15, "RecordCount"); Top(list.StatusText.transform, 16, 280, 4, 42);
        list.PreviousPageBtn = Action(footer, "‹", false); Right(list.PreviousPageBtn.transform, 140, 9, 32, 32);
        Text page = Label(footer, "1 / 1", 15, "PageNumber"); Right(page.transform, 52, 9, 80, 32); page.alignment = TextAnchor.MiddleCenter;
        list.NextPageBtn = Action(footer, "›", false); Right(list.NextPageBtn.transform, 12, 9, 32, 32);
        list.ConfigureView(crumb, page, empty);

        GameObject detailRoot = Page("ProjectRunStepDetails", host);
        StepDetailPanel detail = detailRoot.AddComponent<StepDetailPanel>();
        detail.StepItemPrefab = step;
        PageTitle(detailRoot.transform, "运行详情", "项目管理  /  运行记录  /  记录详情");
        detail.BackBtn = Action(detailRoot.transform, "返回记录", false); Right(detail.BackBtn.transform, 24, 24, 120, 36);
        Image metadata = Box("RecordOverview", detailRoot.transform, "Main/Model/ButtonContainer"); Top(metadata.transform, 24, 24, 104, 92);
        detail.TimeText = Label(metadata.transform, "", 20, "RunTime"); Top(detail.TimeText.transform, 16, 368, 12, 28);
        detail.SpanText = Label(metadata.transform, "", 15, "RunSummary"); Top(detail.SpanText.transform, 16, 368, 44, 36); detail.SpanText.color = Muted;
        detail.OpenDataBtn = Action(metadata.transform, "打开数据目录", false); Right(detail.OpenDataBtn.transform, 184, 28, 152, 36);
        detail.ExportDataBtn = Action(metadata.transform, "导出数据 ZIP", true); Right(detail.ExportDataBtn.transform, 16, 28, 152, 36);
        Image status = Box("DataStatusBar", detailRoot.transform, null); Top(status.transform, 24, 24, 208, 50); status.color = new Color32(15, 35, 57, 255);
        detail.DataStatusText = Label(status.transform, "", 15, "DataStatus"); Top(detail.DataStatusText.transform, 16, 16, 2, 46); detail.DataStatusText.color = Muted;
        detail.TableContent = Table(detailRoot.transform, 272, 88, 1280, StepColumns,
            new[] { "序号", "目标 / 阶段", "力矩 (Nm)", "角度 (°)", "结果及说明" }, out Text detailEmpty);
        detailEmpty.gameObject.SetActive(false);
        Text stepCount = Label(Footer(detailRoot.transform), "", 15, "StepCount"); Top(stepCount.transform, 16, 16, 4, 42);
        detail.ConfigureView(stepCount);
        list.DetailPanel = detail;
    }

    private static GameObject Page(string name, Transform parent)
    {
        Image panel = Box(name, parent, null); Place(panel.rectTransform, Vector2.zero, Vector2.one);
        panel.color = new Color32(11, 23, 40, 255); panel.gameObject.SetActive(false);
        return panel.gameObject;
    }
    private static Text PageTitle(Transform root, string title, string breadcrumb)
    {
        Text crumb = Label(root, breadcrumb, 14, "Breadcrumb"); Top(crumb.transform, 24, 300, 16, 24); crumb.color = Muted;
        Image marker = Box("TitleMarker", root, null); marker.color = Accent; Fixed(marker.transform, 24, 54, 5, 24);
        Text label = Label(root, title, 28, "PageTitle"); Top(label.transform, 46, 300, 45, 42);
        return crumb;
    }
    private static Transform Footer(Transform root)
    {
        Image footer = Box("Footer", root, "Main/Model/Bottom");
        var rect = footer.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.right;
        rect.offsetMin = new Vector2(24, 16); rect.offsetMax = new Vector2(-24, 66);
        return footer.transform;
    }
    private static Image Box(string name, Transform parent, string sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>(); image.raycastTarget = false;
        image.sprite = sprite == null ? null : Resources.Load<Sprite>(sprite); image.type = Image.Type.Sliced;
        image.color = image.sprite != null ? Color.white : new Color32(14, 29, 48, 255);
        return image;
    }
    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
    private static void Fixed(Transform target, float left, float top, float width, float height)
    {
        var r = (RectTransform)target; r.anchorMin = r.anchorMax = Vector2.up;
        r.offsetMin = new Vector2(left, -top - height); r.offsetMax = new Vector2(left + width, -top);
    }
    private static void Right(Transform target, float right, float top, float width, float height)
    {
        var r = (RectTransform)target; r.anchorMin = r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(-right - width, -top - height); r.offsetMax = new Vector2(-right, -top);
    }
    private static void Top(Transform target, float left, float right, float top, float height)
    {
        var r = (RectTransform)target; r.anchorMin = Vector2.up; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, -top - height); r.offsetMax = new Vector2(-right, -top);
    }
    private static Text Label(Transform parent, string value, int size, string name = "Label")
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>(); text.font = font; text.fontSize = size; text.text = value;
        text.color = TextColor; text.alignment = TextAnchor.MiddleLeft; text.supportRichText = false;
        text.raycastTarget = false; text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }
    private static Button Action(Transform parent, string value, bool primary)
    {
        Image image = Box(value, parent, primary ? null : "Main/Model/ButtonContainer");
        image.raycastTarget = true; if (primary) image.color = Accent;
        Button button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        Text label = Label(image.transform, value, 16); Place(label.rectTransform, Vector2.zero, Vector2.one);
        label.alignment = TextAnchor.MiddleCenter; label.color = primary ? Color.white : new Color32(125, 211, 252, 255);
        ColorBlock colors = button.colors; colors.highlightedColor = new Color(.8f, .94f, 1f); colors.pressedColor = new Color(.6f, .82f, 1f); button.colors = colors;
        return button;
    }
    private static Transform Table(Transform root, float top, float bottom, float minWidth, float[] columns, string[] labels, out Text empty)
    {
        Image table = Box("HistoryTable", root, "Main/Model/List"); Place(table.rectTransform, Vector2.zero, Vector2.one);
        table.rectTransform.offsetMin = new Vector2(24, bottom); table.rectTransform.offsetMax = new Vector2(-24, -top);
        var headerClip = new GameObject("HeaderViewport", typeof(RectTransform), typeof(RectMask2D)); headerClip.transform.SetParent(table.transform, false);
        Top(headerClip.transform, 0, 12, 0, 48);
        Image header = Box("Header", headerClip.transform, "Main/Model/Table Header"); Fixed(header.transform, 0, 0, minWidth, 48);
        for (int i = 0; i < labels.Length; i++)
        {
            Text label = Label(header.transform, labels[i], 14, "Column" + i); Place(label.rectTransform, new Vector2(columns[i], 0), new Vector2(columns[i + 1], 1));
            label.rectTransform.offsetMin = new Vector2(16, 0); label.rectTransform.offsetMax = new Vector2(-12, 0); label.color = Muted;
        }
        var scrollObject = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect)); scrollObject.transform.SetParent(table.transform, false);
        Place(scrollObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one); scrollObject.GetComponent<RectTransform>().offsetMax = new Vector2(0, -48);
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)); viewport.transform.SetParent(scrollObject.transform, false);
        Place(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        viewport.GetComponent<RectTransform>().offsetMin = new Vector2(0, 12); viewport.GetComponent<RectTransform>().offsetMax = new Vector2(-12, 0);
        var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)); content.transform.SetParent(viewport.transform, false);
        RectTransform rect = content.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = Vector2.up; rect.pivot = Vector2.up; rect.sizeDelta = new Vector2(minWidth, 0);
        var layout = content.GetComponent<VerticalLayoutGroup>(); layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll = scrollObject.GetComponent<ScrollRect>(); scroll.viewport = viewport.GetComponent<RectTransform>(); scroll.content = rect;
        scroll.horizontal = true; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
        scroll.verticalScrollbar = Scrollbar(scrollObject.transform, true);
        scroll.horizontalScrollbar = Scrollbar(scrollObject.transform, false);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        var sizing = viewport.AddComponent<RunHistoryTableLayout>(); sizing.Initialize(rect, header.rectTransform, minWidth);
        scroll.onValueChanged.AddListener(_ => sizing.AlignHeader());
        empty = Label(scrollObject.transform, "暂无运行记录\n\n当前筛选下没有记录，可切换类型或刷新", 18, "EmptyState");
        Place(empty.rectTransform, new Vector2(.08f, .35f), new Vector2(.92f, .65f)); empty.alignment = TextAnchor.MiddleCenter; empty.color = Muted;
        empty.gameObject.SetActive(false);
        return rect;
    }
    private static Scrollbar Scrollbar(Transform parent, bool vertical)
    {
        Image bar = Box(vertical ? "VerticalScrollbar" : "HorizontalScrollbar", parent, null); bar.color = new Color32(18, 37, 58, 255);
        if (vertical) { Place(bar.rectTransform, new Vector2(1, 0), Vector2.one); bar.rectTransform.offsetMin = new Vector2(-8, 12); }
        else { Place(bar.rectTransform, Vector2.zero, Vector2.right); bar.rectTransform.offsetMax = new Vector2(-12, 8); }
        Image handle = Box("Handle", bar.transform, null); Place(handle.rectTransform, Vector2.zero, Vector2.one); handle.color = new Color32(50, 99, 138, 255); handle.raycastTarget = true;
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>(); scrollbar.handleRect = handle.rectTransform; scrollbar.targetGraphic = handle;
        scrollbar.direction = vertical ? UnityEngine.UI.Scrollbar.Direction.BottomToTop : UnityEngine.UI.Scrollbar.Direction.LeftToRight;
        return scrollbar;
    }
    private static LayoutElement PrepareRow(GameObject item)
    {
        var layout = item.GetComponent<HorizontalLayoutGroup>(); if (layout != null) layout.enabled = false;
        var size = item.GetComponent<LayoutElement>() ?? item.AddComponent<LayoutElement>();
        Image background = item.GetComponent<Image>(); if (background != null) { background.sprite = Resources.Load<Sprite>("Main/Model/Table Row"); background.type = Image.Type.Sliced; background.color = Color.white; }
        foreach (Text text in item.GetComponentsInChildren<Text>(true))
        {
            if (font != null) text.font = font;
            text.fontSize = 16; text.resizeTextForBestFit = false; text.raycastTarget = false; text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = TextAnchor.MiddleLeft;
        }
        return size;
    }
    private static void Cell(Text text, float left, float right)
    {
        if (text == null) return;
        var cell = (RectTransform)text.transform.parent; Place(cell, new Vector2(left, 0), new Vector2(right, 1));
        Image background = cell.GetComponent<Image>(); if (background != null) background.color = Color.clear;
        Place(text.rectTransform, Vector2.zero, Vector2.one); text.rectTransform.offsetMin = new Vector2(16, 12); text.rectTransform.offsetMax = new Vector2(-12, -12);
    }
    private static float TextHeight(Text text, float width)
    {
        if (text == null || !text.gameObject.activeSelf || string.IsNullOrEmpty(text.text)) return 0;
        var settings = text.GetGenerationSettings(new Vector2(Mathf.Max(80, width), 0));
        return text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit;
    }
    public static void LayoutRecordRow(GameObject item)
    {
        LayoutElement size = PrepareRow(item);
        var row = item.GetComponent<RunRecordItem>(); if (row == null) return;
        Cell(row.TaskTypeCell, RecordColumns[0], RecordColumns[1]); Cell(row.TimeCell, RecordColumns[1], RecordColumns[2]); Cell(row.ResultCell, RecordColumns[2], RecordColumns[3]);
        Cell(row.SummaryCell, RecordColumns[3], RecordColumns[4]); Cell(row.SpendCell, RecordColumns[4], RecordColumns[5]);
        float width = Mathf.Max(1640, ((RectTransform)item.transform.parent).rect.width);
        size.minHeight = size.preferredHeight = Mathf.Max(84, TextHeight(row.SummaryCell, width * .42f - 28) + 24, TextHeight(row.WhyCell, width * .16f - 28) + 54);
        if (row.ResultCell != null) Top(row.ResultCell.transform, 16, 12, 10, 26);
        if (row.WhyCell != null) { Place(row.WhyCell.rectTransform, Vector2.zero, Vector2.one); row.WhyCell.rectTransform.offsetMin = new Vector2(16, 10); row.WhyCell.rectTransform.offsetMax = new Vector2(-12, -38); row.WhyCell.fontSize = 14; row.WhyCell.color = Muted; }
        if (row.TaskTypeCell != null) row.TaskTypeCell.rectTransform.offsetMin = new Vector2(42, 12);
        foreach (Image icon in new[] { row.SimulationIcon, row.RealIcon }) if (icon != null) { Place(icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f)); icon.rectTransform.sizeDelta = new Vector2(20, 20); icon.rectTransform.anchoredPosition = new Vector2(22, 0); }
        foreach (Image icon in new[] { row.SuccessIcon, row.CollideIcon, row.StopIcon }) if (icon != null) icon.gameObject.SetActive(false);
        if (row.DetailBtn != null)
        {
            Place((RectTransform)row.DetailBtn.transform.parent, new Vector2(RecordColumns[5], 0), Vector2.one);
            var rect = (RectTransform)row.DetailBtn.transform; Place(rect, new Vector2(0, .5f), new Vector2(1, .5f)); rect.offsetMin = new Vector2(12, -18); rect.offsetMax = new Vector2(-12, 18);
            if (row.DetailBtn.image != null) { row.DetailBtn.image.sprite = Resources.Load<Sprite>("Main/Model/ButtonContainer"); row.DetailBtn.image.type = Image.Type.Sliced; row.DetailBtn.image.color = Color.white; }
            Text label = row.DetailBtn.GetComponentInChildren<Text>(true);
            if (label != null) { label.text = "查看详情"; label.color = new Color32(125, 211, 252, 255); label.alignment = TextAnchor.MiddleCenter; }
        }
    }
    public static void LayoutStepRow(GameObject item)
    {
        LayoutElement size = PrepareRow(item);
        var row = item.GetComponent<StepCellItem>(); if (row == null) return;
        Cell(row.NumCell, StepColumns[0], StepColumns[1]); Cell(row.NameCell, StepColumns[1], StepColumns[2]); Cell(row.TorqueCell, StepColumns[2], StepColumns[3]);
        Cell(row.AngleCell, StepColumns[3], StepColumns[4]); Cell(row.ResultCell, StepColumns[4], StepColumns[5]);
        float width = Mathf.Max(1280, ((RectTransform)item.transform.parent).rect.width);
        size.minHeight = size.preferredHeight = Mathf.Max(76, TextHeight(row.ResultCell, width * .54f - 28) + 28, TextHeight(row.NameCell, width * .205f - 28) + 28);
    }
}

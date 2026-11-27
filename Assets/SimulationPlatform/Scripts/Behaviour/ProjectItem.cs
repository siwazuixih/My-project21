using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 项目列表单行数据绑定，对应 ProjectCell 预制体。
/// </summary>
public class ProjectItem : MonoBehaviour
{
    public Text NameText;
    public Text StatusText;
    public Image StatusBadge;
    public Text SceneText;
    public Text JointText;
    public Text EditTimeText;
    public Text RunTimeText;
    public Text CommentText;

    public Button SetupBtn;
    public Button SimulateBtn;
    public Button RecordBtn;
    public Button DeleteBtn;

    public Sprite ReadySprite;
    public Sprite FinishSprite;
    public Sprite FailSprite;
    public Sprite NotConfigSprite;

    private static readonly Color ReadyColor = new Color(0.32f, 0.64f, 1f);
    private static readonly Color DoneColor = new Color(0f, 0.84f, 0.6f);
    private static readonly Color FailColor = new Color(1f, 0.4f, 0.4f);
    private static readonly Color UnsetColor = new Color(0.6f, 0.64f, 0.68f);

    private const float BadgeWidthText3 = 54f;
    private const float BadgeWidthText2 = 54f;
    private const float BadgeHeight = 21f;

    /// <summary>
    /// 填充一行项目数据。
    /// </summary>
    public void SetValue(Project project)
    {
        SceneModel scene = project?.Scene != null ? ModelManager.GetScene(project.Scene.Id) : null;
        bool configured = scene != null && ManagementUiRules.ModelFileExists(scene.Glb?.FilePath);
        RunRecord latestRun = configured ? GetLatestRun(project) : null;

        if (NameText != null)
        {
            NameText.text = project?.Name ?? "";
        }
        if (CommentText != null)
        {
            CommentText.text = project?.Comment ?? "";
        }
        if (SceneText != null)
        {
            SceneText.text = configured ? GetSceneName(project.Scene.Id) : "-";
        }
        if (JointText != null)
        {
            JointText.text = GetJointNames(project);
        }
        if (EditTimeText != null)
        {
            EditTimeText.text = GetLastEditTime(project);
        }
        if (RunTimeText != null)
        {
            RunTimeText.text = latestRun != null ? latestRun.StartTime.ToString("yyyy-MM-dd HH:mm") : "-";
        }

        SetStatus(configured, latestRun);
    }

    /// <summary>
    /// 状态由项目配置与最近一次运行结果推导：未设置 / 已就绪 / 已完成 / 失败
    /// </summary>
    private void SetStatus(bool configured, RunRecord latestRun)
    {
        string status = ManagementUiRules.ProjectStatus(configured, latestRun);
        bool succeeded = status == "仿真完成" || status == "运行完成";
        bool failed = status == "失败";
        Color color = !configured ? UnsetColor : failed ? FailColor : succeeded ? DoneColor : ReadyColor;
        Sprite badge = !configured ? NotConfigSprite : failed ? FailSprite : succeeded ? FinishSprite : ReadySprite;

        if (StatusText != null)
        {
            StatusText.text = status;
            StatusText.color = color;
        }

        if (StatusBadge != null)
        {
            if (badge != null)
            {
                StatusBadge.sprite = badge;
            }
            // 胶囊底图按文字长度收缩（失败为两字）
            float width = Mathf.Max(BadgeWidthText3, status.Length * 14f + 12f);
            StatusBadge.rectTransform.sizeDelta = new Vector2(width, BadgeHeight);
        }
    }

    private static RunRecord GetLatestRun(Project project)
    {
        if (project == null || string.IsNullOrEmpty(project.Id))
        {
            return null;
        }

        try
        {
            List<RunRecord> records = RunRecorder.GetRecords(project.Id, null, false);
            return records != null && records.Count > 0 ? records[0] : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"读取项目运行记录失败：{e.Message}");
            return null;
        }
    }

    private static string GetSceneName(string sceneId)
    {
        SceneModel scene = ModelManager.GetScene(sceneId);
        return scene != null && !string.IsNullOrEmpty(scene.Name) ? scene.Name : "-";
    }

    /// <summary>
    /// 接头列展示项目用过的全部接头（名称+型号，去重）。
    /// </summary>
    private static string GetJointNames(Project project)
    {
        if (project?.Replaces == null || project.Replaces.Count == 0)
        {
            return "-";
        }

        List<string> items = new List<string>();
        foreach (JointReplaceRecord replace in project.Replaces)
        {
            if (replace == null || string.IsNullOrEmpty(replace.JointId))
            {
                continue;
            }

            JointModel joint = ModelManager.GetJoint(replace.JointId);
            string name = joint != null && !string.IsNullOrEmpty(joint.Name) ? joint.Name : replace.JointId;
            string model = joint != null ? joint.Model : null;
            string display = string.IsNullOrEmpty(model) ? name : $"{name}（{model}）";
            if (!items.Contains(display))
            {
                items.Add(display);
            }
        }

        return items.Count == 0 ? "-" : string.Join("、", items);
    }

    /// <summary>
    /// 最后编辑时间：优先取项目保存时间，缺失时回退到最近一次参数快照时间。
    /// </summary>
    private static string GetLastEditTime(Project project)
    {
        if (project == null)
        {
            return "-";
        }

        DateTime? latest = null;
        if (DateTime.TryParse(project.Time, out DateTime savedTime))
        {
            latest = savedTime;
        }

        if (project.ProjectRecords != null && project.ProjectRecords.Count > 0)
        {
            ProjectRecord lastRecord = project.ProjectRecords[project.ProjectRecords.Count - 1];
            if (lastRecord != null && lastRecord.CreateTime > DateTime.MinValue && (latest == null || lastRecord.CreateTime > latest.Value))
            {
                latest = lastRecord.CreateTime;
            }
        }

        return latest.HasValue ? latest.Value.ToString("yyyy-MM-dd HH:mm") : "-";
    }
}

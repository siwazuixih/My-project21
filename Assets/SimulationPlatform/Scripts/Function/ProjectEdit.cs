using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class ProjectEdit : ModelImport
{
    protected override bool IsManagementPreview => true;

    public Button SaveProjectBtn;
    public InputField ProjectNameInput;
    public InputField ProjectModelInput;
    public InputField ProjectCommentInput;
    public Dropdown ProjectDropdown;
    
    /// <summary>编辑页左上角返回箭头</summary>
    public Button BackBtn;
    /// <summary>底栏取消按钮</summary>
    public Button CancelBtn;
    /// <summary>恢复 45 度视角</summary>
    public Button RefreshViewBtn;
    /// <summary>缩放到居中填满查看</summary>
    public Button FocusViewBtn;
    /// <summary>页面标题（新建/编辑项目）</summary>
    public Text TitleText;
    /// <summary>面包屑末尾标题（新建/编辑项目）</summary>
    public Text TitleCrumbText;

    public Project Project { get; set; }
    
    // 场景ID列表，用于下拉菜单选择
    private readonly List<string> sceneIdList = new List<string>();
    private string selectedSceneId;

    // Start is called before the first frame update
    void Start()
    {
        base.Start();

        if (SaveProjectBtn != null)
        {
            SaveProjectBtn.onClick.AddListener(OnSaveProjectBtnClick);
        }
        if (CancelBtn != null)
        {
            CancelBtn.onClick.AddListener(OnExitBtnClick);
        }
        if (RefreshViewBtn != null)
        {
            RefreshViewBtn.onClick.AddListener(ResetView45);
        }
        if (FocusViewBtn != null)
        {
            FocusViewBtn.onClick.AddListener(FocusModel);
        }
        if (ProjectDropdown != null)
        {
            ProjectDropdown.onValueChanged.AddListener(OnSceneDropdownValueChanged);
        }
    }
    
    // 宿主常驻激活，页面通过 ShowEditPage 打开
    private void OnEnable()
    {
        if (Project == null)
        {
            return;
        }

        InitializeInputFields();
        PopulateSceneDropdown();
    }
        
    /// <summary>
    /// 打开项目编辑页（项目列表的“新建/编辑”入口）。
    /// </summary>
    public void ShowEditPage(Project project)
    {
        if (CancelBtn != null) UIUtil.AlignFooterActions(SaveProjectBtn, CancelBtn);
        ResetEditPreview();
        Project = project;
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        if (BasePanel != null)
        {
            BasePanel.SetActive(true);
        }
        UpdateTitle();

        ClearInputFields();
        InitializeInputFields();
        PopulateSceneDropdown();
    }

    /// <summary>
    /// 更新页面标题：新建时显示“新建项目”，打开已有项目时显示“编辑项目”。
    /// </summary>
    private void UpdateTitle()
    {
        string title = Project == null ? "新建项目" : "编辑项目";

        if (TitleText != null)
        {
            TitleText.text = title;
        }
        if (TitleCrumbText != null)
        {
            TitleCrumbText.text = title;
        }
    }

    /// <summary>
    /// 预览图与其他页面共用同一张 RenderTexture，没有模型时隐藏，避免残留上一个模型。
    /// </summary>
    private void UpdatePreviewVisibility()
    {
        if (ModelDisplayImage == null)
        {
            return;
        }

        ModelDisplayImage.enabled = currentModel != null && !IsModelLoading;
    }
    
    private void InitializeInputFields()
    {
        if (Project == null)
        {
            return;
        }

        if (ProjectNameInput != null)
        {
            ProjectNameInput.text = Project.Name ?? "";
        }
        if (ProjectCommentInput != null)
        {
            ProjectCommentInput.text = Project.Comment ?? "";
        }
    }

    private void OnSaveProjectBtnClick()
    {
        Debug.Log("Save Project button clicked");
        SaveProjectValues();
    }

    protected override void OnExitBtnClick()
    {
        base.OnExitBtnClick();
        
        // 将Project置为null
        Project = null;
        
        // 清空输入框内容
        ClearInputFields();

        UpdateTitle();
        UpdatePreviewVisibility();
        
        // 退出后刷新项目列表
        RefreshProjectList();
    }
    
    /// <summary>
    /// 清空输入框内容
    /// </summary>
    private void ClearInputFields()
    {
        if (ProjectNameInput != null)
        {
            ProjectNameInput.text = "";
        }
        if (ProjectCommentInput != null)
        {
            ProjectCommentInput.text = "";
        }
    }
    
    /// <summary>
    /// 刷新项目列表
    /// </summary>
    private void RefreshProjectList()
    {
        ProjectList projectList = FindObjectOfType<ProjectList>();
        if (projectList != null)
        {
            projectList.RefreshProjectList();
            Debug.Log("项目列表已刷新");
        }
        else
        {
            Debug.LogWarning("未找到ProjectList组件，无法刷新项目列表");
        }
    }

    /// <summary>
    /// 恢复 45 度俯视视角，模型整体可见。
    /// </summary>
    private void ResetView45()
    {
        if (currentModel == null || modelCamera == null)
        {
            return;
        }

        Bounds bounds = CalculateModelBounds(currentModel);
        float distance = GetEditPreviewDistance(bounds, false);

        Quaternion rotation = Quaternion.Euler(30f, -45f, 0f);
        modelCamera.orthographic = false;
        modelCamera.transform.rotation = rotation;
        modelCamera.transform.position = bounds.center - rotation * Vector3.forward * distance;

        SyncMouseCameraDistance();
    }

    /// <summary>
    /// 保持当前朝向，缩放到模型居中且约占屏幕高度一半。
    /// </summary>
    private void FocusModel()
    {
        if (currentModel == null || modelCamera == null)
        {
            return;
        }

        Bounds bounds = CalculateModelBounds(currentModel);
        float distance = GetEditPreviewDistance(bounds, true);

        Vector3 forward = modelCamera.transform.rotation * Vector3.forward;
        modelCamera.transform.position = bounds.center - forward * distance;

        SyncMouseCameraDistance();
    }

    private void SyncMouseCameraDistance()
    {
        if (ModelDisplayImage == null)
        {
            return;
        }

        ModelMouseInteraction interaction = ModelDisplayImage.GetComponent<ModelMouseInteraction>();
        if (interaction != null)
        {
            interaction.SyncCameraDistance();
        }
    }

    protected override void OnPreviewReady()
    {
        UpdatePreviewVisibility();
        ResetView45();
    }

    private void SaveProjectValues()
    {
        if (string.IsNullOrWhiteSpace(ProjectNameInput?.text))
        {
            MessageManage.ShowMessage("请填写项目名称", 2);
            return;
        }
        SceneModel selectedScene = string.IsNullOrEmpty(selectedSceneId) ? null : ModelManager.GetScene(selectedSceneId);
        if (selectedScene == null || !ManagementUiRules.ModelFileExists(selectedScene.Glb?.FilePath))
        {
            MessageManage.ShowMessage("请选择模型文件有效的场景", 2);
            return;
        }
        if (IsModelLoading || currentModel == null)
        {
            MessageManage.ShowMessage("请等待场景模型成功加载后再保存", 2);
            return;
        }

        bool isNewProject = Project == null;

        // 快照旧值，用于生成编辑前后的字段对比日志
        string oldName = Project?.Name ?? "";
        string oldComment = Project?.Comment ?? "";
        string oldSceneName = ResolveSceneName(Project?.Scene?.Id);

        if (Project == null)
        {
            Project = new Project();
            ProjectManager.AddProject(Project);
        }
        if (ProjectNameInput != null)
        {
            Project.Name = ProjectNameInput.text.Trim();
        }
        if (ProjectCommentInput != null)
        {
            Project.Comment = ProjectCommentInput.text;
        }

        // 生成uuid（如果还没有）
        if (string.IsNullOrEmpty(Project.Id))
        {
            Project.Id = Guid.NewGuid().ToString();
        }

        // 更新Project的Scene
        if (Project.Scene == null)
        {
            Project.Scene = new Scene();
        }
        Project.Scene.Id = selectedSceneId;

        // 记录最后编辑时间，项目管理列表用于展示
        Project.Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        // 直接保存到xml
        ProjectManager.Save();
        MessageManage.ShowMessage("保存成功", 1);
        Debug.Log(isNewProject ? "新Project已保存" : "Project已更新并保存");

        // 保存后留在编辑页，标题切换为“编辑项目”
        UpdateTitle();

        if (isNewProject)
        {
            string detail = $"创建项目 - 名称：{Project.Name}";
            if (!string.IsNullOrEmpty(Project.Comment))
            {
                detail += $"，备注：{Project.Comment}";
            }
            string sceneName = ResolveSceneName(Project.Scene?.Id);
            if (!string.IsNullOrEmpty(sceneName))
            {
                detail += $"，场景：{sceneName}";
            }
            OperationLogTool.RecordLog(OperationType.项目管理, detail);
        }
        else
        {
            // 编辑：只记录实际变化的字段
            List<string> changes = new List<string>();
            AddChangedField(changes, "名称", oldName, Project.Name);
            AddChangedField(changes, "备注", oldComment, Project.Comment);
            string newSceneName = ResolveSceneName(Project.Scene?.Id);
            if (!string.Equals(oldSceneName, newSceneName, StringComparison.Ordinal))
            {
                changes.Add($"场景：{(string.IsNullOrEmpty(oldSceneName) ? "空" : oldSceneName)}→{newSceneName}");
            }

            string editDetail = changes.Count > 0
                ? $"编辑项目 - {string.Join("，", changes)}"
                : $"编辑项目 - 名称：{Project.Name}";
            OperationLogTool.RecordLog(OperationType.项目管理, editDetail);
        }
    }

    /// <summary>
    /// 比较字段新旧值，有变化时加入变更列表。
    /// </summary>
    private static void AddChangedField(List<string> changes, string fieldName, string oldValue, string newValue)
    {
        if (!string.Equals(oldValue ?? "", newValue ?? "", StringComparison.Ordinal))
        {
            string old = string.IsNullOrEmpty(oldValue) ? "空" : oldValue;
            changes.Add($"{fieldName}：{old}→{newValue}");
        }
    }

    /// <summary>
    /// 根据场景ID反查场景名称，用于日志展示。
    /// </summary>
    private string ResolveSceneName(string sceneId)
    {
        if (string.IsNullOrEmpty(sceneId))
        {
            return "";
        }
        var sceneModel = ModelManager.GetScene(sceneId);
        return sceneModel?.Name ?? "";
    }

    /// <summary>
    /// 填充场景下拉菜单
    /// </summary>
    private void PopulateSceneDropdown()
    {
        if (ProjectDropdown == null)
        {
            Debug.LogWarning("ProjectDropdown未赋值");
            return;
        }
        
        ProjectDropdown.SetValueWithoutNotify(0);
        ProjectDropdown.options.Clear();
        sceneIdList.Clear();
        
        var scenes = ModelManager.XmlModel != null ? ModelManager.XmlModel.Scenes : null;
        if (scenes == null || scenes.Count == 0)
        {
            Debug.LogWarning("没有可用的场景");
            selectedSceneId = null;
            ProjectDropdown.RefreshShownValue();
            ResetEditPreview();
            UpdatePreviewVisibility();
            return;
        }

        selectedSceneId = null;

        foreach (var scene in scenes)
        {
            if (!string.IsNullOrEmpty(scene.Name))
            {
                Dropdown.OptionData option = new Dropdown.OptionData();
                option.text = scene.Name;
                ProjectDropdown.options.Add(option);
                sceneIdList.Add(scene.Id);
                if (selectedSceneId == null)
                {
                    selectedSceneId = scene.Id;
                }
            }
        }
        
        // 如果Project有Scene，设置默认选中项
        if (Project != null && Project.Scene != null && !string.IsNullOrEmpty(Project.Scene.Id))
        {
            int index = sceneIdList.IndexOf(Project.Scene.Id);
            if (index >= 0)
            {
                ProjectDropdown.SetValueWithoutNotify(index);
                selectedSceneId = Project.Scene.Id;
            }
            else
            {
                ProjectDropdown.options.Insert(0, new Dropdown.OptionData("原场景已不存在，请重新选择"));
                sceneIdList.Insert(0, null);
                ProjectDropdown.SetValueWithoutNotify(0);
                selectedSceneId = null;
            }
        }

        ProjectDropdown.RefreshShownValue();
        LoadModelFromProject(selectedSceneId);

        Debug.Log("场景下拉菜单填充完成，共" + ProjectDropdown.options.Count + "个场景");
    }
    
    /// <summary>
    /// 处理场景下拉菜单选择事件
    /// </summary>
    private void OnSceneDropdownValueChanged(int value)
    {
        if (value >= 0 && value < sceneIdList.Count)
        {
            selectedSceneId = sceneIdList[value];
            Debug.Log("选择了场景ID: " + selectedSceneId);
            LoadModelFromProject(selectedSceneId);
        }
    }
    
    /// <summary>
    /// 从场景的 glb.FilePath 加载模型用于预览
    /// </summary>
    private void LoadModelFromProject(string sceneId)
    {
        ResetEditPreview();
        if (!string.IsNullOrEmpty(sceneId))
        {
            var sceneModel = ModelManager.GetScene(sceneId);
            if (sceneModel != null && sceneModel.Glb != null && !string.IsNullOrEmpty(sceneModel.Glb.FilePath))
            {
                LoadModelFromFile(sceneModel.Glb.FilePath);
                return;
            }
        }

        // 没有可用场景模型时清掉预览，避免残留上一个模型
        ResetEditPreview();
        UpdatePreviewVisibility();
        Debug.Log("Scene或模型路径为空，无法加载模型");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

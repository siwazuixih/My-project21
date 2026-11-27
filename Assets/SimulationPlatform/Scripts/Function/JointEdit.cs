using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class JointEdit : ModelImport
{
    protected override bool IsManagementPreview => true;

    public Button SaveJointBtn;
    public InputField JointNameInput;
    public InputField JointModelInput;
    public InputField JointCommentInput;
    public InputField LeadInput;
    public InputField PictchDiameterInput;
    public InputField TorqueInput;
    public InputField ThresholdInput;
    public InputField AngleInput;
    public InputField TravelInput;

    /// <summary>编辑页左上角返回箭头</summary>
    public Button BackBtn;
    /// <summary>底栏取消按钮</summary>
    public Button CancelBtn;
    /// <summary>恢复 45 度视角</summary>
    public Button RefreshViewBtn;
    /// <summary>缩放到居中填满查看</summary>
    public Button FocusViewBtn;
    /// <summary>页面标题（新建/编辑接头模型）</summary>
    public Text TitleText;
    /// <summary>面包屑末尾标题（新建/编辑接头模型）</summary>
    public Text TitleCrumbText;
    /// <summary>已选择模型文件名</summary>
    public Text SelectedFileText;
    /// <summary>未上传模型时的占位提示</summary>
    public GameObject EmptyHint;

    /// <summary>接头只允许导入 glb（当前加载器基于 glTFast，仅支持 glTF/GLB）</summary>
    protected override string ModelFileFilter =>
        "glb模型(*.glb)\0*.glb\0所有文件(*.*)\0*.*\0\0";

    /// <summary>接头模型仅支持 glb，不限文件大小</summary>
    protected override bool ValidateImportFile(string filePath, out string error)
    {
        string extension = Path.GetExtension(filePath);
        if (!string.Equals(extension, ".glb", StringComparison.OrdinalIgnoreCase))
        {
            error = "接头模型仅支持 glb 格式";
            return false;
        }

        error = null;
        return true;
    }

    public JointModel Joint { get; set; }
    
    // Start is called before the first frame update
    void Start()
    {
        base.Start();

        if (SaveJointBtn != null)
        {
            SaveJointBtn.onClick.AddListener(OnSaveJointBtnClick);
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

        // 初始化输入框值
        InitializeInputFields();
    }
    
    // 当GameObject激活时调用（宿主常驻激活，页面通过 ShowEditPage 打开）
    private void OnEnable()
    {
        if (Joint == null)
        {
            UpdateModelStateUI();
            return;
        }

        InitializeInputFields();
        LoadModelFromJoint();
    }
        
    /// <summary>
    /// 打开接头编辑页（接头列表的“新建/编辑”入口）。
    /// </summary>
    public void ShowEditPage(JointModel joint)
    {
        if (CancelBtn != null) UIUtil.AlignFooterActions(SaveJointBtn, CancelBtn);
        ResetEditPreview();
        Joint = joint;
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        if (BasePanel != null)
        {
            BasePanel.SetActive(true);
        }
        UpdateTitle();

        ClearInputFields();
        if (Joint != null)
        {
            InitializeInputFields();
            LoadModelFromJoint();
        }
        UpdateModelStateUI();
    }

    /// <summary>
    /// 更新页面标题：新建时显示“新建接头模型”，打开已有接头时显示“编辑接头模型”。
    /// </summary>
    private void UpdateTitle()
    {
        string title = Joint == null ? "新建接头模型" : "编辑接头模型";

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
    /// 更新“已选择文件”与空状态提示。
    /// </summary>
    private void UpdateModelStateUI()
    {
        UpdateTitle();

        string savedPath = Joint?.Glb != null ? Joint.Glb.FilePath : null;
        bool hasModel =
            !string.IsNullOrEmpty(modelFilePath) ||
            !string.IsNullOrEmpty(savedPath);

        if (EmptyHint != null)
        {
            EmptyHint.SetActive(!hasModel);
        }

        // 预览图与其他页面共用同一张 RenderTexture，没有模型时隐藏，
        // 避免新建页面上残留上一次加载的模型画面。
        if (ModelDisplayImage != null)
        {
            ModelDisplayImage.enabled = currentModel != null && !IsModelLoading;
        }

        if (SelectedFileText == null)
        {
            return;
        }

        string fileName = null;
        if (!string.IsNullOrEmpty(modelFilePath) && !IsSameFile(modelFilePath, savedPath))
        {
            // 刚选择的本地文件，名字本身就是原始名
            fileName = Path.GetFileName(modelFilePath);
        }
        else if (Joint?.Glb != null)
        {
            // 已保存的模型：优先原始文件名，老数据去掉时间戳
            fileName = PathTool.GetDisplayModelFileName(Joint.Glb.FileName, Joint.Glb.FilePath);
        }

        SelectedFileText.text = string.IsNullOrEmpty(fileName) ? "" : "已选择：" + fileName;
    }

    private static bool IsSameFile(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
        {
            return false;
        }

        try
        {
            string pa = PathTool.ResolvePhysicalPath(a);
            string pb = PathTool.ResolvePhysicalPath(b);
            return string.Equals(pa, pb, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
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

    /// <summary>
    /// 相机被刷新视角/聚焦移动后，同步鼠标交互脚本的缩放目标距离。
    /// </summary>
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
        UpdateModelStateUI();
        ResetView45();
    }
    
    private void InitializeInputFields()
    {
        if (Joint == null)
        {
            return;
        }

        if (JointNameInput != null)
        {
            JointNameInput.text = Joint.Name ?? "";
        }
        if (JointModelInput != null)
        {
            JointModelInput.text = Joint.Model ?? "";
        }
        if (JointCommentInput != null)
        {
            JointCommentInput.text = Joint.Comment ?? "";
        }
        if (Joint.Param != null)
        {
            if (LeadInput != null)
            {
                LeadInput.text = Joint.Param.Lead ?? "";
            }    
            if (PictchDiameterInput != null)
            {
                PictchDiameterInput.text = Joint.Param.PitchDiameter ?? "";
            }
        }
        if (Joint.Craft != null)
        {
            if (TorqueInput != null)
            {
                TorqueInput.text = Joint.Craft.Torque ?? "";
            }
            if (ThresholdInput != null)
            {
                ThresholdInput.text = Joint.Craft.Threshold ?? "";
            }
            if (AngleInput != null)
            {
                AngleInput.text = Joint.Craft.Angle ?? "";
            }
            if (TravelInput != null)
            {
                TravelInput.text = Joint.Craft.Travel ?? "";
            }
        }
    }

    private void OnSaveJointBtnClick()
    {
        Debug.Log("Save Joint button clicked");
        SaveJointValues();
    }

    protected override void OnExitBtnClick()
    {
        base.OnExitBtnClick();
        
        // 将joint置为null
        Joint = null;
        
        // 清空输入框内容
        ClearInputFields();

        UpdateModelStateUI();
        
        // 退出后刷新关节列表
        RefreshJointList();
    }
    
    /// <summary>
    /// 清空输入框内容
    /// </summary>
    private void ClearInputFields()
    {
        if (JointNameInput != null)
        {
            JointNameInput.text = "";
        }
        if (JointModelInput != null)
        {
            JointModelInput.text = "";
        }
        if (JointCommentInput != null)
        {
            JointCommentInput.text = "";
        }
        if (ModelPathInput != null)
        {
            ModelPathInput.text = "";
        }
        if (LeadInput != null)
        {
            LeadInput.text = "";
        }
        if (PictchDiameterInput != null)
        {
            PictchDiameterInput.text = "";
        }
        if (TorqueInput != null)
        {
            TorqueInput.text = "";
        }
        if (ThresholdInput != null)
        {
            ThresholdInput.text = "";
        }
        if (AngleInput != null)
        {
            AngleInput.text = "";
        }
        if (TravelInput != null)
        {
            TravelInput.text = "";
        }

        // 清除当前加载的模型路径，避免退出后仍显示“已选择”
        modelFilePath = null;
    }
    
    /// <summary>
    /// 刷新关节列表
    /// </summary>
    private void RefreshJointList()
    {
        // 查找JointList组件
        JointList jointList = FindObjectOfType<JointList>();
        if (jointList != null)
        {
            jointList.RefreshJointList();
            Debug.Log("关节列表已刷新");
        }
        else
        {
            Debug.LogWarning("未找到JointList组件，无法刷新关节列表");
        }
    }

    private void SaveJointValues()
    {
        string error;
        if (!ManagementUiRules.ValidateModel(JointNameInput?.text, modelFilePath ?? Joint?.Glb?.FilePath,
            currentModel != null && !IsModelLoading, out error))
        {
            MessageManage.ShowMessage(error, 2);
            return;
        }
        InputField[] numericFields = { LeadInput, PictchDiameterInput, TorqueInput, ThresholdInput, AngleInput, TravelInput };
        string[] labels = { "导程", "中径", "目标拧紧力矩", "力矩报警值", "角度", "行程" };
        for (int i = 0; i < numericFields.Length; i++)
        {
            if (numericFields[i] != null && !ManagementUiRules.ValidateNumber(numericFields[i].text, labels[i], out error))
            {
                MessageManage.ShowMessage(error, 2);
                return;
            }
        }

        bool isNewJoint = Joint == null;

        // 快照旧值，用于生成编辑前后的字段对比日志
        string oldName = Joint?.Name ?? "";
        string oldModel = Joint?.Model ?? "";
        string oldComment = Joint?.Comment ?? "";
        string oldLead = Joint?.Param?.Lead ?? "";
        string oldPitch = Joint?.Param?.PitchDiameter ?? "";
        string oldTorque = Joint?.Craft?.Torque ?? "";
        string oldThreshold = Joint?.Craft?.Threshold ?? "";
        string oldAngle = Joint?.Craft?.Angle ?? "";
        string oldTravel = Joint?.Craft?.Travel ?? "";
        string oldModelFile = Joint?.Glb?.FilePath ?? "";

        if (Joint == null)
        {
            Joint = new JointModel();
            ModelManager.AddJoint(Joint);
        }

        if (Joint.Param == null)
        {
            Joint.Param = new ModelParam();
        }
        if (Joint.Craft == null)
        {
            Joint.Craft = new CraftParam();
        }

        if (JointNameInput != null)
        {
            Joint.Name = JointNameInput.text.Trim();
        }
        // 原型暂未展示“型号”，有输入框时才写回，避免覆盖已有数据
        if (JointModelInput != null)
        {
            Joint.Model = JointModelInput.text;
        }
        if (JointCommentInput != null)
        {
            Joint.Comment = JointCommentInput.text;
        }
        if (LeadInput != null)
        {
            Joint.Param.Lead = LeadInput.text;
        }
        if (PictchDiameterInput != null)
        {
            Joint.Param.PitchDiameter = PictchDiameterInput.text;
        }
        if (TorqueInput != null)
        {
            Joint.Craft.Torque = TorqueInput.text;
        }
        if (ThresholdInput != null)
        {
            Joint.Craft.Threshold = ThresholdInput.text;
        }
        if (AngleInput != null)
        {
            Joint.Craft.Angle = AngleInput.text;
        }
        if (TravelInput != null)
        {
            Joint.Craft.Travel = TravelInput.text;
        }
        Joint.Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        // 生成uuid（如果还没有）
        if (string.IsNullOrEmpty(Joint.Id))
        {
            Joint.Id = Guid.NewGuid().ToString();
        }

        // 复制文件到uuid命名的文件夹下
        string physicalModelPath = PathTool.ResolvePhysicalPath(modelFilePath);
        bool needCopy = false;
        
        if (!string.IsNullOrEmpty(physicalModelPath) && System.IO.File.Exists(physicalModelPath))
        {
            if (Joint.Glb == null || string.IsNullOrEmpty(Joint.Glb.FilePath))
            {
                needCopy = true;
            }
            else
            {
                string existingFilePath = PathTool.ResolvePhysicalPath(Joint.Glb.FilePath);
                needCopy = !System.IO.File.Exists(existingFilePath)
                    || !string.Equals(existingFilePath, physicalModelPath, StringComparison.OrdinalIgnoreCase);
            }
        }

        if (needCopy && !string.IsNullOrEmpty(physicalModelPath) && System.IO.File.Exists(physicalModelPath))
        {
            string folderName = Joint.Id;
            string targetPath = FileManager.CopyFileToProjectFiles(folderName, physicalModelPath);

            if (!string.IsNullOrEmpty(targetPath))
            {
                if (Joint.Glb == null)
                {
                    Joint.Glb = new GlbModel();
                }

                string relativePath = PathTool.GetRelativePathFromExecutableDir(targetPath);
                Joint.Glb.FilePath = relativePath;
                // 记录导入时的原始文件名（不含复制时追加的时间戳）
                Joint.Glb.FileName = System.IO.Path.GetFileName(physicalModelPath);

                // 同步当前模型路径，避免下一次保存重复复制
                modelFilePath = targetPath;
                if (ModelPathInput != null)
                {
                    ModelPathInput.text = targetPath;
                }
                Debug.Log($"设置Joint.Glb.FilePath为相对路径: {relativePath}");
                Debug.Log($"原始完整路径: {targetPath}");
            }
        }

        // 直接保存到xml
        ModelManager.Save();
        MessageManage.ShowMessage("保存成功", 1);
        Debug.Log(isNewJoint ? "新Joint已保存" : "Joint已更新并保存");

        // 保存后留在编辑页，标题随 Joint 切换为“编辑接头模型”，便于继续操作
        UpdateModelStateUI();

        if (isNewJoint)
        {
            // 新增：记录已填写的字段
            string detail = $"添加接头模型 - 名称：{Joint.Name}";
            if (!string.IsNullOrEmpty(Joint.Model)) detail += $"，模型：{Joint.Model}";
            if (!string.IsNullOrEmpty(Joint.Comment)) detail += $"，备注：{Joint.Comment}";
            if (!string.IsNullOrEmpty(Joint.Param.Lead)) detail += $"，导程：{Joint.Param.Lead}";
            if (!string.IsNullOrEmpty(Joint.Param.PitchDiameter)) detail += $"，节圆直径：{Joint.Param.PitchDiameter}";
            if (!string.IsNullOrEmpty(Joint.Craft.Torque)) detail += $"，转矩：{Joint.Craft.Torque}";
            if (!string.IsNullOrEmpty(Joint.Craft.Threshold)) detail += $"，阈值：{Joint.Craft.Threshold}";
            if (!string.IsNullOrEmpty(Joint.Craft.Angle)) detail += $"，角度：{Joint.Craft.Angle}";
            if (!string.IsNullOrEmpty(Joint.Craft.Travel)) detail += $"，行程：{Joint.Craft.Travel}";
            string fileInfo = OperationLogTool.FormatModelFileInfo(Joint.Glb?.FilePath);
            if (!string.IsNullOrEmpty(fileInfo)) detail += $"，模型文件：{fileInfo}";
            OperationLogTool.RecordLog(OperationType.模型管理, detail);
        }
        else
        {
            // 编辑：只记录实际变化的字段（Time 为内部修改时间，不参与对比）
            List<string> changes = new List<string>();
            AddChangedField(changes, "名称", oldName, Joint.Name);
            AddChangedField(changes, "模型", oldModel, Joint.Model);
            AddChangedField(changes, "备注", oldComment, Joint.Comment);
            AddChangedField(changes, "导程", oldLead, Joint.Param.Lead);
            AddChangedField(changes, "节圆直径", oldPitch, Joint.Param.PitchDiameter);
            AddChangedField(changes, "转矩", oldTorque, Joint.Craft.Torque);
            AddChangedField(changes, "阈值", oldThreshold, Joint.Craft.Threshold);
            AddChangedField(changes, "角度", oldAngle, Joint.Craft.Angle);
            AddChangedField(changes, "行程", oldTravel, Joint.Craft.Travel);

            string oldModelFileName = string.IsNullOrEmpty(oldModelFile)
                ? ""
                : Path.GetFileName(oldModelFile.Replace('\\', '/'));
            string newModelFileName = Joint.Glb != null && !string.IsNullOrEmpty(Joint.Glb.FilePath)
                ? Path.GetFileName(Joint.Glb.FilePath.Replace('\\', '/'))
                : "";
            if (!string.Equals(oldModelFileName, newModelFileName, StringComparison.Ordinal))
            {
                string changedFileInfo = OperationLogTool.FormatModelFileInfo(Joint.Glb?.FilePath);
                if (!string.IsNullOrEmpty(changedFileInfo))
                {
                    changes.Add($"模型文件：{changedFileInfo}");
                }
            }

            string editDetail = changes.Count > 0
                ? $"编辑接头模型 - {string.Join("，", changes)}"
                : $"编辑接头模型 - 名称：{Joint.Name}";
            OperationLogTool.RecordLog(OperationType.模型管理, editDetail);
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
    /// 从Joint的glb.FilePath加载模型
    /// </summary>
    private void LoadModelFromJoint()
    {
        if (Joint != null && Joint.Glb != null && !string.IsNullOrEmpty(Joint.Glb.FilePath))
        {
            string path = LoadModelFromFile(Joint.Glb.FilePath);
            if (ModelPathInput != null)
            {
                ModelPathInput.text = path;
            }
        }
        else
        {
            Debug.Log("Joint或模型路径为空，无法加载模型");
        }
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}

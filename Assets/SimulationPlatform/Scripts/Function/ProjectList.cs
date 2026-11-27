using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ProjectList : MonoBehaviour
{
    public Transform ProjectTableContent;
    public GameObject ProjectItemPrefab;
    public Button RefreshBtn;
    
    /// <summary>新建项目按钮（打开编辑页）</summary>
    public Button AddButton;
    /// <summary>项目编辑页</summary>
    public ProjectEdit projectEdit;

    /// <summary>按项目名称搜索的输入框</summary>
    public InputField SearchInputField;
    /// <summary>搜索按钮（点击放大镜图标触发查询）</summary>
    public Button SearchBtn;
    public Button PrevButton;
    public Button NextButton;
    public Text TotalCountText;
    public Text CurrentPageText;


    private const int PageSize = 10;

    private int _currentPage = 1;
    private int _totalCount;

    // Start is called before the first frame update
    void Awake()
    {
        if (projectEdit == null) projectEdit = FindObjectOfType<ProjectEdit>(true);
        if (RefreshBtn != null)
        {
            RefreshBtn.onClick.AddListener(OnSearchClick);
        }
        if (SearchBtn != null)
        {
            SearchBtn.onClick.AddListener(OnSearchClick);
        }
        if (SearchInputField != null)
        {
            // 输入框回车时执行查询
            SearchInputField.onEndEdit.AddListener(OnSearchInputEndEdit);
        }
        if (PrevButton != null)
        {
            PrevButton.onClick.AddListener(OnPrevClick);
        }
        if (NextButton != null)
        {
            NextButton.onClick.AddListener(OnNextClick);
        }
        if (AddButton != null)
        {
            AddButton.onClick.AddListener(OnAddClick);
        }
    }

    /// <summary>
    /// 新建项目：切换到编辑页
    /// </summary>
    private void OnAddClick()
    {
        if (projectEdit != null)
        {
            projectEdit.ShowEditPage(null);
        }
        else
        {
            Debug.LogError("ProjectList 未绑定 ProjectEdit，请检查");
        }
    }

    private void OnEnable()
    {
        _currentPage = 1;
        RefreshProjectList();
    }

    // Start is called before the first frame update
    void Start()
    {
        // 面板首次显示时配置可能还没加载完，这里再刷新一次
        RefreshProjectList();
    }
    
    private void OnSearchInputEndEdit(string value)
    {
        OnSearchClick();
    }

    /// <summary>
    /// 刷新项目列表（按搜索条件过滤并按页展示）
    /// </summary>
    public void RefreshProjectList()
    {
        ClearProjectList();
        
        List<Project> projects = GetFilteredProjects();
        _totalCount = projects.Count;

        int totalPages = GetTotalPages();
        if (_currentPage > totalPages)
        {
            _currentPage = totalPages;
        }

        int start = (_currentPage - 1) * PageSize;
        for (int i = start; i < projects.Count && i < start + PageSize; i++)
        {
            AddProjectItem(projects[i], i + 1);
        }

        UpdatePaginationUI();
    }

    /// <summary>
    /// 按名称关键字过滤项目
    /// </summary>
    private List<Project> GetFilteredProjects()
    {
        List<Project> result = new List<Project>();
        if (ProjectManager.XmlProject == null)
        {
            Debug.LogWarning("XmlProject为空，请确保ProjectManager已加载");
            return result;
        }

        string keyword = SearchInputField != null ? SearchInputField.text.Trim() : "";
        foreach (Project project in ProjectManager.XmlProject.Projects)
        {
            if (project == null)
            {
                continue;
            }

            if (string.IsNullOrEmpty(keyword) ||
                (!string.IsNullOrEmpty(project.Name) &&
                 project.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                result.Add(project);
            }
        }

        return result;
    }
    
    /// <summary>
    /// 清空项目列表
    /// </summary>
    private void ClearProjectList()
    {
        if (ProjectTableContent != null)
        {
            foreach (Transform child in ProjectTableContent)
            {
                Destroy(child.gameObject);
            }
        }
    }

    /// <summary>
    /// 添加项目项到表格
    /// </summary>
    /// <param name="project">项目模型</param>
    /// <param name="index">序号（从1开始，用于提示日志）</param>
    private void AddProjectItem(Project project, int index)
    {
        if (ProjectItemPrefab == null || ProjectTableContent == null)
        {
            Debug.LogError("ProjectItemPrefab或ProjectTableContent未设置");
            return;
        }
        
        GameObject projectItem = Instantiate(ProjectItemPrefab, ProjectTableContent);
        
        ProjectItem item = projectItem.GetComponent<ProjectItem>();
        if (item == null)
        {
            item = projectItem.AddComponent<ProjectItem>();
        }
        item.SetValue(project);

        if (item.SetupBtn != null)
        {
            item.SetupBtn.onClick.AddListener(() => OnProjectItemClick(project));
        }
        if (item.SimulateBtn != null)
        {
            item.SimulateBtn.onClick.AddListener(() => OnSimulateProjectClick(project));
        }
        if (item.RecordBtn != null)
        {
            item.RecordBtn.onClick.AddListener(() => OnRecordProjectClick(project));
        }
        if (item.DeleteBtn != null)
        {
            item.DeleteBtn.onClick.AddListener(() => DeleteProject(project));
        }
    }

    private void OnSearchClick()
    {
        _currentPage = 1;
        RefreshProjectList();
    }

    private int GetTotalPages()
    {
        if (_totalCount <= 0)
        {
            return 1;
        }
        return Mathf.CeilToInt((float)_totalCount / PageSize);
    }

    private void UpdatePaginationUI()
    {
        if (TotalCountText != null)
        {
            TotalCountText.text = $"{_totalCount}";
        }
        
        int totalPages = GetTotalPages();
        if (CurrentPageText != null)
        {
            CurrentPageText.text = $"{_currentPage}/{totalPages}";
        }

        if (PrevButton != null)
        {
            PrevButton.interactable = _currentPage > 1;
        }

        if (NextButton != null)
        {
            NextButton.interactable = _currentPage < totalPages;
        }
    }

    private void OnPrevClick()
    {
        if (_currentPage > 1)
        {
            _currentPage--;
            RefreshProjectList();
        }
    }

    private void OnNextClick()
    {
        if (_currentPage < GetTotalPages())
        {
            _currentPage++;
            RefreshProjectList();
        }
    }
    
    /// <summary>
    /// 项目项点击事件
    /// </summary>
    /// <param name="project">被点击的项目模型</param>
    private void OnProjectItemClick(Project project)
    {
        Debug.Log($"点击了项目: {project.Name} (ID: {project.Id})");
        
        if (projectEdit != null)
        {
            projectEdit.ShowEditPage(project);
        }
        else
        {
            Debug.LogError("ProjectList 未绑定 ProjectEdit，请检查");
        }
    }

    /// <summary>
    /// 项目仿真点击事件
    /// </summary>
    /// <param name="project">要仿真的项目模型</param>
    private void OnSimulateProjectClick(Project project)
    {
        Debug.Log($"点击了项目仿真: {project.Name} (ID: {project.Id})");
        RunManager.Project = project;
        RunManager.RunStatus = RunStatus.IDLE;
        RunManager.RunType = RunType.SIMULATION;
        GameObject.Find("SimulationPlatform").SetActive(false);

        OperationLogTool.RecordLog(OperationType.项目管理, $"进入项目仿真 - 名称：{project.Name}");

        SceneManager.LoadScene("RunScene");
    }

    /// <summary>
    /// 项目记录点击事件
    /// </summary>
    /// <param name="project">要删除的项目模型</param>
    private void OnRecordProjectClick(Project project)
    {
        Debug.Log($"点击了项目记录: {project.Name} (ID: {project.Id})");
        OperationLogTool.RecordLog(OperationType.项目管理, $"查看项目运行记录 - 名称：{project.Name}");
        RunHistoryPanel.Open(project, this);
    }

    /// <summary>
    /// 删除项目点击事件
    /// </summary>
    /// <param name="project">要删除的项目模型</param>
    private void OnDeleteProjectClick(Project project)
    {
        DeleteProject(project);
    }

    public void DeleteProject(Project project)
    {
        Debug.Log($"点击了删除项目: {project.Name} (ID: {project.Id})");
        
        // 调用PopupManager弹出删除提示
        PopupManager.Instance.ShowConfirmCancelPopup($"确定要删除项目 '{project.Name}' 及其运行历史吗？", (result) => {
            if (result)
            {
                // 用户确认删除
                Debug.Log($"删除项目: {project.Name} (ID: {project.Id})");
                
                // 从ProjectManager中删除项目
                ProjectManager.RemoveProject(project.Id);
                // 保存更改
                ProjectManager.Save();
                RunRecorder.DeleteProjectRecords(project.Id);
                // 刷新项目列表
                RefreshProjectList();
                Debug.Log($"项目 {project.Name} 删除成功");

                OperationLogTool.RecordLog(OperationType.项目管理, $"删除项目 - 名称：{project.Name}");
            }
            else
            {
                // 用户取消删除
                Debug.Log("用户取消删除项目");
            }
        });
    }
}

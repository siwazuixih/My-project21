using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SceneList : MonoBehaviour
{
    public Transform SceneTableContent;
    public GameObject SceneItemPrefab;
    public Button RefreshBtn;
    
    /// <summary>新建场景模型按钮（打开编辑页）</summary>
    public Button AddButton;
    /// <summary>场景编辑页</summary>
    public SceneEdit sceneEdit;

    /// <summary>按场景名称搜索的输入框</summary>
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
        if (sceneEdit == null) sceneEdit = FindObjectOfType<SceneEdit>(true);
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
    /// 新建场景模型：切换到编辑页
    /// </summary>
    private void OnAddClick()
    {
        if (sceneEdit != null)
        {
            sceneEdit.ShowEditPage(null);
        }
        else
        {
            Debug.LogError("SceneList 未绑定 SceneEdit，请检查");
        }
    }

    private void OnEnable()
    {
        _currentPage = 1;
        RefreshSceneList();
    }

    void Start()
    {
        // 面板首次显示时配置可能还没加载完，这里再刷新一次
        RefreshSceneList();
    }

    private void OnSearchInputEndEdit(string value)
    {
        OnSearchClick();
    }

    /// <summary>
    /// 刷新场景列表（按搜索条件过滤并按页展示）
    /// </summary>
    public void RefreshSceneList()
    {
        ClearSceneList();

        List<SceneModel> scenes = GetFilteredScenes();
        _totalCount = scenes.Count;

        int totalPages = GetTotalPages();
        if (_currentPage > totalPages)
        {
            _currentPage = totalPages;
        }

        int start = (_currentPage - 1) * PageSize;
        for (int i = start; i < scenes.Count && i < start + PageSize; i++)
        {
            AddSceneItem(scenes[i], i + 1);
        }

        UpdatePaginationUI();
    }

    /// <summary>
    /// 按名称关键字过滤场景
    /// </summary>
    private List<SceneModel> GetFilteredScenes()
    {
        List<SceneModel> result = new List<SceneModel>();
        if (ModelManager.XmlModel == null)
        {
            Debug.LogWarning("XmlModel为空，请确保ModelManager已加载");
            return result;
        }

        string keyword = SearchInputField != null ? SearchInputField.text.Trim() : "";
        foreach (SceneModel scene in ModelManager.XmlModel.Scenes)
        {
            if (scene == null)
            {
                continue;
            }

            if (string.IsNullOrEmpty(keyword) ||
                (!string.IsNullOrEmpty(scene.Name) &&
                 scene.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                result.Add(scene);
            }
        }

        return result;
    }

    /// <summary>
    /// 清空场景列表
    /// </summary>
    private void ClearSceneList()
    {
        if (SceneTableContent != null)
        {
            foreach (Transform child in SceneTableContent)
            {
                Destroy(child.gameObject);
            }
        }
    }

    /// <summary>
    /// 添加场景项到表格
    /// </summary>
    /// <param name="scene">场景模型</param>
    /// <param name="index">序号（从1开始，用于提示日志）</param>
    private void AddSceneItem(SceneModel scene, int index)
    {
        if (SceneItemPrefab == null || SceneTableContent == null)
        {
            Debug.LogError("SceneItemPrefab或SceneTableContent未设置");
            return;
        }
        
        GameObject sceneItem = Instantiate(SceneItemPrefab, SceneTableContent);
        
        SceneItem item = sceneItem.GetComponent<SceneItem>();
        if (item == null)
        {
            item = sceneItem.AddComponent<SceneItem>();
        }
        item.SetValue(scene);

        if (item.EditBtn != null)
        {
            item.EditBtn.onClick.AddListener(() => OnSceneItemClick(scene));
        }
        if (item.DeleteBtn != null)
        {
            item.DeleteBtn.onClick.AddListener(() => DeleteScene(scene));
        }
    }

    private void OnSearchClick()
    {
        _currentPage = 1;
        RefreshSceneList();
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
            RefreshSceneList();
        }
    }

    private void OnNextClick()
    {
        if (_currentPage < GetTotalPages())
        {
            _currentPage++;
            RefreshSceneList();
        }
    }
    
    /// <summary>
    /// 场景项点击事件
    /// </summary>
    /// <param name="scene">被点击的场景模型</param>
    private void OnSceneItemClick(SceneModel scene)
    {
        Debug.Log($"点击了场景: {scene.Name} (ID: {scene.Id})");
        
        if (sceneEdit != null)
        {
            sceneEdit.ShowEditPage(scene);
        }
        else
        {
            Debug.LogError("SceneList 未绑定 SceneEdit，请检查");
        }
    }
    
    /// <summary>
    /// 删除场景点击事件
    /// </summary>
    /// <param name="scene">要删除的场景模型</param>
    public void DeleteScene(SceneModel scene)
    {
        Debug.Log($"点击了删除场景: {scene.Name} (ID: {scene.Id})");
        
        // 调用PopupManager弹出删除提示
        PopupManager.Instance.ShowConfirmCancelPopup($"确定要删除场景 '{scene.Name}' 吗？", (result) => {
            if (result)
            {
                // 用户确认删除
                Debug.Log($"删除场景: {scene.Name} (ID: {scene.Id})");
                
                // 从ModelManager中删除场景
                ModelManager.RemoveScene(scene.Id);
                // 保存更改
                ModelManager.Save();
                // 刷新场景列表
                RefreshSceneList();
                Debug.Log($"场景 {scene.Name} 删除成功");

                string deleteDetail = $"删除场景模型 - 名称：{scene.Name}";
                if (!string.IsNullOrEmpty(scene.Comment))
                {
                    deleteDetail += $"，备注：{scene.Comment}";
                }
                string deleteFileInfo = OperationLogTool.FormatModelFileInfo(scene.Glb?.FilePath);
                if (!string.IsNullOrEmpty(deleteFileInfo))
                {
                    deleteDetail += $"，模型文件：{deleteFileInfo}";
                }
                OperationLogTool.RecordLog(OperationType.模型管理, deleteDetail);
            }
            else
            {
                // 用户取消删除
                Debug.Log("用户取消删除场景");
            }
        });
    }
}

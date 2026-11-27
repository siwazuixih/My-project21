using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class JointList : MonoBehaviour
{
    public Transform JointTableContent;
    public GameObject JointItemPrefab;
    public Button RefreshBtn;
    
    /// <summary>新建接头模型按钮（打开编辑页）</summary>
    public Button AddButton;
    /// <summary>接头编辑页</summary>
    public JointEdit jointEdit;

    public Button PrevButton;
    public Button NextButton;
    public Text TotalCountText;
    public Text CurrentPageText;

    private const int PageSize = 10;

    private int _currentPage = 1;
    private int _totalCount;

    // Start is called before the first frame update
    void Start()
    {
        if (jointEdit == null) jointEdit = FindObjectOfType<JointEdit>(true);
        if (RefreshBtn != null)
        {
            RefreshBtn.onClick.AddListener(RefreshJointList);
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
        
        // 初始化时刷新列表
        RefreshJointList();
    }
    
    /// <summary>
    /// 新建接头模型：切换到编辑页
    /// </summary>
    private void OnAddClick()
    {
        if (jointEdit != null)
        {
            jointEdit.ShowEditPage(null);
        }
        else
        {
            Debug.LogError("JointList 未绑定 JointEdit，请检查");
        }
    }

    /// <summary>
    /// 刷新关节列表（按页展示）
    /// </summary>
    public void RefreshJointList()
    {
        // 清空现有列表
        ClearJointList();
        
        // 从ModelManager获取Joints
        if (ModelManager.XmlModel != null)
        {
            List<JointModel> joints = ModelManager.XmlModel.Joints;
            _totalCount = joints.Count;

            int totalPages = GetTotalPages();
            if (_currentPage > totalPages)
            {
                _currentPage = totalPages;
            }

            int start = (_currentPage - 1) * PageSize;
            for (int i = start; i < joints.Count && i < start + PageSize; i++)
            {
                JointModel joint = joints[i];
                AddJointItem(joint, i + 1);
            }
        }
        else
        {
            Debug.LogError("XmlModel为空，请确保ModelManager已加载");
        }

        UpdatePaginationUI();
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
            RefreshJointList();
        }
    }

    private void OnNextClick()
    {
        if (_currentPage < GetTotalPages())
        {
            _currentPage++;
            RefreshJointList();
        }
    }
    
    /// <summary>
    /// 清空关节列表
    /// </summary>
    private void ClearJointList()
    {
        if (JointTableContent != null)
        {
            foreach (Transform child in JointTableContent)
            {
                Destroy(child.gameObject);
            }
        }
    }

    /// <summary>
    /// 添加关节项到表格
    /// </summary>
    /// <param name="joint">关节模型</param>
    /// <param name="index"></param>
    private void AddJointItem(JointModel joint, int index)
    {
        if (JointItemPrefab == null || JointTableContent == null)
        {
            Debug.LogError("JointItemPrefab或JointTableContent未设置");
            return;
        }
        
        // 实例化关节项
        GameObject jointItem = Instantiate(JointItemPrefab, JointTableContent);
        
        // 设置关节项的文本内容
        Text[] texts = jointItem.GetComponentsInChildren<Text>();
        if (texts.Length >= 10)
        {
            texts[0].text = joint.Name ?? "";
            texts[1].text = joint.Param?.Lead ?? "";
            texts[2].text = joint.Param?.PitchDiameter ?? "";
            texts[3].text = joint.Craft?.Torque ?? "";
            texts[4].text = joint.Craft?.Threshold ?? "";
            texts[5].text = joint.Craft?.Angle ?? "";
            texts[6].text = joint.Craft?.Travel ?? "";
            texts[7].text = joint.Craft?.StartPoint ?? "";
            texts[8].text = joint.Time ?? "";
            texts[9].text = joint.Comment ?? "";
        }
        
        // 添加点击事件
        Button[] buttons = jointItem.GetComponentsInChildren<Button>();
        if (buttons.Length > 0)
        {
            // 第一个按钮：编辑关节
            buttons[0].onClick.AddListener(() => OnJointItemClick(joint));
        }
        if (buttons.Length > 1)
        {
            // 第二个按钮：删除关节
            buttons[1].onClick.AddListener(() => OnDeleteJointClick(joint));
        }
    }
    
    /// <summary>
    /// 关节项点击事件
    /// </summary>
    /// <param name="joint">被点击的关节模型</param>
    private void OnJointItemClick(JointModel joint)
    {
        Debug.Log($"点击了关节: {joint.Name} (ID: {joint.Id})");
        
        if (jointEdit != null)
        {
            jointEdit.ShowEditPage(joint);
        }
        else
        {
            Debug.LogError("JointList 未绑定 JointEdit，请检查");
        }
    }
    
    /// <summary>
    /// 删除关节点击事件
    /// </summary>
    /// <param name="joint">要删除的关节模型</param>
    private void OnDeleteJointClick(JointModel joint)
    {
        Debug.Log($"点击了删除关节: {joint.Name} (ID: {joint.Id})");
        
        // 调用PopupManager弹出删除提示
        PopupManager.Instance.ShowConfirmCancelPopup($"确定要删除关节 '{joint.Name}' 吗？", (result) => {
            if (result)
            {
                // 用户确认删除
                Debug.Log($"删除关节: {joint.Name} (ID: {joint.Id})");
                
                // 从ModelManager中删除关节
                ModelManager.RemoveJoint(joint.Id);
                // 保存更改
                ModelManager.Save();
                // 刷新关节列表
                RefreshJointList();
                Debug.Log($"关节 {joint.Name} 删除成功");

                string deleteDetail = $"删除接头模型 - 名称：{joint.Name}";
                if (!string.IsNullOrEmpty(joint.Comment))
                {
                    deleteDetail += $"，备注：{joint.Comment}";
                }
                string deleteFileInfo = OperationLogTool.FormatModelFileInfo(joint.Glb?.FilePath);
                if (!string.IsNullOrEmpty(deleteFileInfo))
                {
                    deleteDetail += $"，模型文件：{deleteFileInfo}";
                }
                OperationLogTool.RecordLog(OperationType.模型管理, deleteDetail);
            }
            else
            {
                // 用户取消删除
                Debug.Log("用户取消删除关节");
            }
        });
    }
}

using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 场景列表单行数据绑定，对应 SceneCell 预制体。
/// </summary>
public class SceneItem : MonoBehaviour
{
    public Text NameText;
    public Text CommentText;
    public Text ModelFileText;
    public Text CreateTimeText;

    public Button EditBtn;
    public Button DeleteBtn;

    /// <summary>
    /// 填充一行场景数据。
    /// </summary>
    public void SetValue(SceneModel scene)
    {
        if (NameText != null)
        {
            NameText.text = scene?.Name ?? "";
        }
        if (CommentText != null)
        {
            CommentText.text = scene?.Comment ?? "";
        }
        if (ModelFileText != null)
        {
            ModelFileText.text = GetModelFileName(scene);
        }
        if (CreateTimeText != null)
        {
            CreateTimeText.text = GetCreateTime(scene);
        }
    }

    /// <summary>
    /// 保存时间：优先取场景保存时间，老数据没有记录时回退到模型文件时间。
    /// </summary>
    private static string GetCreateTime(SceneModel scene)
    {
        if (scene == null)
        {
            return "-";
        }
        if (!string.IsNullOrEmpty(scene.Time))
        {
            return scene.Time;
        }
        if (scene.Glb != null && !string.IsNullOrEmpty(scene.Glb.FilePath))
        {
            try
            {
                string path = PathTool.ResolvePhysicalPath(scene.Glb.FilePath);
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    return File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"读取场景模型文件时间失败：{e.Message}");
            }
        }
        return "-";
    }

    /// <summary>
    /// 模型文件列：优先展示导入时的原始文件名，老数据去掉时间戳后展示。
    /// </summary>
    private static string GetModelFileName(SceneModel scene)
    {
        if (scene?.Glb == null)
        {
            return "-";
        }

        string name = PathTool.GetDisplayModelFileName(scene.Glb.FileName, scene.Glb.FilePath);
        return string.IsNullOrEmpty(name) ? "-" : name;
    }
}

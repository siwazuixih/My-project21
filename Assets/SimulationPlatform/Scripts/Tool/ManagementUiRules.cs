using System;
using System.Globalization;
using System.IO;

/// <summary>管理页输入和状态展示规则，不写数据库或控制设备。</summary>
public static class ManagementUiRules
{
    public static bool CanChangePage()
    {
        foreach (ModelImport edit in UnityEngine.Object.FindObjectsOfType<ModelImport>())
        {
            if ((edit is ProjectEdit || edit is JointEdit || edit is SceneEdit)
                && edit.BasePanel != null && edit.BasePanel.activeInHierarchy)
            {
                MessageManage.ShowMessage("请先保存或取消当前编辑，再返回列表切换", 1);
                return false;
            }
        }
        return true;
    }

    public static bool ModelFileExists(string path)
    {
        try { return !string.IsNullOrWhiteSpace(path) && File.Exists(PathTool.ResolvePhysicalPath(path)); }
        catch (Exception) { return false; }
    }

    public static bool ValidateModel(string name, string path, bool modelReady, out string error)
    {
        if (string.IsNullOrWhiteSpace(name)) error = "请填写名称";
        else if (!ModelFileExists(path)) error = "请选择存在的模型文件";
        else if (!modelReady) error = "请等待模型成功加载后再保存";
        else { error = null; return true; }
        return false;
    }

    public static bool ValidateNumber(string value, string label, out string error)
    {
        double number;
        bool parsed = double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out number)
            || double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        if (!parsed || double.IsNaN(number) || double.IsInfinity(number))
        {
            error = "请填写有效的" + label;
            return false;
        }
        error = null;
        return true;
    }

    public static string ProjectStatus(bool configured, RunRecord record)
    {
        if (!configured) return "未设置";
        if (record == null) return "已配置";
        if (record.Result == RunRecordResult.Running.ToString()) return record.Completed ? "结果待确认" : "运行中";
        if (record.Result == RunRecordResult.Dispatched.ToString()) return "已下发";
        if (record.Result == RunRecordResult.Interrupted.ToString()) return "已中断";
        if (record.Result == RunRecordResult.Success.ToString())
        {
            if (record.Simulated || record.Mode == RunType.SIMULATION) return "仿真完成";
            // 老版本没有 Completed 字段，保留其历史结果，不冒充当前到位确认。
            return record.Completed ? "运行完成" : "历史成功";
        }
        if (record.Result == RunRecordResult.EmergencyStop.ToString()) return "已停止";
        if (record.Result == RunRecordResult.Collision.ToString() || record.Result == RunRecordResult.Failed.ToString()) return "失败";
        return "结果待确认";
    }
}

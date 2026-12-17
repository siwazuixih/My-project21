using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>只准备CAD导入文件，Windows不沿用Linux的二进制依赖。</summary>
public sealed class CadImportBuildPostprocessor : IPostprocessBuildWithReport
{
    public int callbackOrder => 110;

    public void OnPostprocessBuild(BuildReport report)
    {
        PrepareRuntime(Directory.GetParent(Application.dataPath).FullName,
            Path.GetDirectoryName(report.summary.outputPath), report.summary.platform);
    }

    public static void PrepareRuntime(string projectRoot, string buildRoot, BuildTarget platform)
    {
        if (platform != BuildTarget.StandaloneLinux64 && platform != BuildTarget.StandaloneWindows64) return;
        bool windows = platform == BuildTarget.StandaloneWindows64;
        string source = Path.Combine(projectRoot, "ExternalCode", "CadImport");
        if (!Directory.Exists(source))
        {
            if (windows) throw new BuildFailedException("[CAD] 缺少 ExternalCode/CadImport，无法打包 Windows STP 导入。");
            Debug.LogWarning("[CAD] 未找到STP转换组件，当前构建不准备STP导入依赖。");
            return;
        }
        if (windows && !File.Exists(Path.Combine(source, "step_to_glb.py")))
            throw new BuildFailedException("[CAD] 缺少 ExternalCode/CadImport/step_to_glb.py。");

        string runtime = windows ? "windows-x86_64" : "linux-x86_64";
        string dependencies = Path.Combine(source, ".runtime", runtime);
        if (windows)
        {
            string bundle = Path.Combine(dependencies, "bundle");
            if (!File.Exists(Path.Combine(bundle, "python.exe"))
                || !File.Exists(Path.Combine(bundle, "python311.dll"))
                || !File.Exists(Path.Combine(bundle, "python311.zip"))
                || !File.Exists(Path.Combine(bundle, "python311._pth"))
                || !File.Exists(Path.Combine(bundle, "packages", "OCP.cp311-win_amd64.pyd"))
                || Directory.GetFiles(Path.Combine(bundle, "packages"), "TKSTEP-*.dll").Length == 0)
            {
                throw new BuildFailedException("[CAD] Windows x64 STP 转换包不完整。请在工程目录运行 "
                    + "python ExternalCode/CadImport/setup_runtime.py --bundle-windows 后重新构建。");
            }
        }

        string destination = Path.Combine(buildRoot, "ExternalCode", "CadImport");
        Directory.CreateDirectory(destination);
        foreach (string name in new[] { "step_to_glb.py", "setup_runtime.py", "README.md" })
        {
            string file = Path.Combine(source, name);
            if (File.Exists(file)) File.Copy(file, Path.Combine(destination, name), true);
        }
        if (!Directory.Exists(dependencies))
        {
            Debug.LogWarning("[CAD] 尚未准备 " + runtime + " 的STP转换依赖；在目标机运行CadImport/setup_runtime.py后可用。");
            return;
        }
        string runtimeDestination = Path.Combine(destination, ".runtime", runtime);
        if (windows)
            CopyDirectory(Path.Combine(dependencies, "bundle"), Path.Combine(runtimeDestination, "bundle"));
        else
            CopyDirectory(dependencies, runtimeDestination);
        Debug.Log("[CAD] 已复制STP转换组件及 " + runtime + " 依赖。");
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (string folder in Directory.GetDirectories(source))
        {
            if (Path.GetFileName(folder) == "__pycache__") continue;
            CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
        }
    }
}

using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public sealed class ExternalRuntimeBuildPostprocessor :
    IPostprocessBuildWithReport
{
    public int callbackOrder => 100;

    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.StandaloneLinux64)
        {
            Debug.LogWarning(
                "[Build] External Python runtime files are only prepared "
                + "for Linux standalone builds."
            );
            return;
        }

        string projectRoot =
            Directory.GetParent(Application.dataPath)?.FullName;
        string buildRoot =
            Path.GetDirectoryName(report.summary.outputPath);
        if (
            string.IsNullOrEmpty(projectRoot)
            || string.IsNullOrEmpty(buildRoot)
        )
        {
            throw new BuildFailedException(
                "无法确定 Unity 项目目录或软件输出目录。"
            );
        }

        string sourceExternalDirectory =
            Path.Combine(projectRoot, "ExternalCode");
        string targetExternalDirectory =
            Path.Combine(buildRoot, "ExternalCode");
        if (!Directory.Exists(sourceExternalDirectory))
        {
            throw new BuildFailedException(
                "缺少 ExternalCode，无法打包相机和拧紧程序。"
            );
        }

        Directory.CreateDirectory(targetExternalDirectory);
        string[] pythonFiles =
            Directory.GetFiles(sourceExternalDirectory, "*.py");
        if (pythonFiles.Length == 0)
        {
            throw new BuildFailedException(
                "ExternalCode 中没有可打包的 Python 程序。"
            );
        }

        foreach (string sourceFile in pythonFiles)
        {
            string targetFile = Path.Combine(
                targetExternalDirectory,
                Path.GetFileName(sourceFile)
            );
            File.Copy(sourceFile, targetFile, true);
        }

        // V4 profile is required by the runtime algorithm, not an optional model asset.
        string contactProfile = Path.Combine(sourceExternalDirectory, "compliance_config.json");
        if (!File.Exists(contactProfile)) throw new BuildFailedException("缺少V4 compliance_config.json");
        File.Copy(contactProfile, Path.Combine(targetExternalDirectory, "compliance_config.json"), true);

        int copiedModelCount = CopyOptionalVisionModels(
            sourceExternalDirectory,
            targetExternalDirectory
        );

        string fieldGuide = Path.Combine(projectRoot, ".codex", "FIELD_COMMISSIONING_2026-09-16.md");
        if (File.Exists(fieldGuide)) File.Copy(fieldGuide, Path.Combine(buildRoot, "FIELD_COMMISSIONING.md"), true);
        string dataGuide = Path.Combine(projectRoot, ".codex", "RUN_DATA_STORAGE_2026-10-28.md");
        if (File.Exists(dataGuide)) File.Copy(dataGuide, Path.Combine(buildRoot, "RUN_DATA_STORAGE.md"), true);
        string tighteningGuide = Path.Combine(projectRoot, ".codex", "TIGHTENING_ADAPTATION_2026-10-28.md");
        if (File.Exists(tighteningGuide)) File.Copy(tighteningGuide, Path.Combine(buildRoot, "TIGHTENING_ADAPTATION.md"), true);
        string v2Guide = Path.Combine(projectRoot, ".codex", "TIGHTENING_V2_MIGRATION_2026-10-30.md");
        if (File.Exists(v2Guide)) File.Copy(v2Guide, Path.Combine(buildRoot, "TIGHTENING_V2_MIGRATION_2026-10-30.md"), true);
        string v4Guide = Path.Combine(projectRoot, ".codex", "TIGHTENING_V4_MIGRATION_2026-11-12.md");
        if (File.Exists(v4Guide)) File.Copy(v4Guide, Path.Combine(buildRoot, "TIGHTENING_V4_MIGRATION_2026-11-12.md"), true);
        string latencyGuide = Path.Combine(projectRoot, ".codex", "COMMUNICATION_LATENCY_2026-10-08.md");
        if (File.Exists(latencyGuide)) File.Copy(latencyGuide, Path.Combine(buildRoot, "COMMUNICATION_LATENCY.md"), true);

        string sourceFont =
            Path.Combine(projectRoot, "Assets", "微软雅黑.ttf");
        if (!File.Exists(sourceFont))
        {
            throw new BuildFailedException(
                "缺少 Assets/微软雅黑.ttf，无法打包中文曲线字体。"
            );
        }

        string targetFontDirectory =
            Path.Combine(buildRoot, "Assets");
        Directory.CreateDirectory(targetFontDirectory);
        File.Copy(
            sourceFont,
            Path.Combine(targetFontDirectory, "微软雅黑.ttf"),
            true
        );

        Debug.Log(
            "[Build] 已复制 ExternalCode Python 程序、"
            + copiedModelCount
            + " 个视觉模型文件和中文曲线字体到: "
            + buildRoot
        );
    }

    private static int CopyOptionalVisionModels(
        string sourceExternalDirectory,
        string targetExternalDirectory
    )
    {
        string sourceModelDirectory =
            Path.Combine(sourceExternalDirectory, "models");
        if (!Directory.Exists(sourceModelDirectory))
        {
            Debug.LogWarning(
                "[Build] ExternalCode/models 不存在；视觉服务将以原图降级模式运行。"
            );
            return 0;
        }

        string targetModelDirectory =
            Path.Combine(targetExternalDirectory, "models");
        string[] modelFiles = Directory.GetFiles(
            sourceModelDirectory,
            "*.pt",
            SearchOption.AllDirectories
        );
        foreach (string sourceFile in modelFiles)
        {
            string relativePath = sourceFile
                .Substring(sourceModelDirectory.Length)
                .TrimStart(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar
                );
            string targetFile = Path.Combine(
                targetModelDirectory,
                relativePath
            );
            string targetDirectory = Path.GetDirectoryName(targetFile);
            if (!string.IsNullOrEmpty(targetDirectory))
            {
                Directory.CreateDirectory(targetDirectory);
            }
            File.Copy(sourceFile, targetFile, true);
        }

        if (modelFiles.Length == 0)
        {
            Debug.LogWarning(
                "[Build] ExternalCode/models 中没有 .pt 文件；"
                + "视觉服务将以原图降级模式运行。"
            );
        }
        return modelFiles.Length;
    }
}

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
        if (report.summary.platform == BuildTarget.StandaloneWindows64)
        {
            CopyMechEyeReplay(Directory.GetParent(Application.dataPath).FullName,
                Path.GetDirectoryName(report.summary.outputPath));
        }
        if (report.summary.platform != BuildTarget.StandaloneLinux64)
        {
            Debug.LogWarning(
                "[Build] RealSense and tightening runtime files are only prepared "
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

        Debug.Log("[Build] Linux 现场版复用已有梅卡曼德资源，新视觉适配脚本已复制。");
        string visionGuide = Path.Combine(projectRoot, "梅卡曼德现场联调操作.md");
        if (File.Exists(visionGuide))
            File.Copy(visionGuide, Path.Combine(buildRoot, Path.GetFileName(visionGuide)), true);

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

    private static void CopyMechEyeReplay(string project, string build)
    {
        string external = Path.Combine(project, "ExternalCode");
        string output = Path.Combine(build, "ExternalCode");
        string relative = Path.Combine("TCP-IP-Python-V4-feature-v4-optimization", "梅卡曼德");
        string source = Path.Combine(external, relative);
        if (!Directory.Exists(source))
        {
            Debug.LogWarning("[Build] 缺少梅卡曼德交付目录，离线回放资源未打包。");
            return;
        }
        string destination = Path.Combine(output, relative);
        Directory.CreateDirectory(destination);
        CopyReplayFile(Path.Combine(external, "mecheye_replay_server.py"),
            Path.Combine(output, "mecheye_replay_server.py"));
        CopyReplayFile(Path.Combine(external, "mecheye_live_measurement.py"),
            Path.Combine(output, "mecheye_live_measurement.py"));
        foreach (string name in new[] { "handeye_mecheye_camera_to_flange_m.json", "mecheye_camera.py", "object_detector.py",
            "detect_object_pose_mecheye_live_standalone.py", "best.pt" })
            CopyReplayFile(Path.Combine(source, name), Path.Combine(destination, name));
        for (int sample = 1; sample <= 5; sample++)
        {
            string group = Path.Combine("1", sample.ToString());
            string sampleOutput = Path.Combine(destination, group);
            Directory.CreateDirectory(sampleOutput);
            foreach (string file in Directory.GetFiles(Path.Combine(source, group)))
            {
                string name = Path.GetFileName(file);
                if (name.StartsWith("rgb_image_right_")) continue;
                if (name.StartsWith("rgb_image_") || name.StartsWith("depth_image_") || name.StartsWith("point_cloud_"))
                    CopyReplayFile(file, Path.Combine(sampleOutput, name));
            }
        }
    }

    private static void CopyReplayFile(string source, string destination)
    {
        // The supplied model is read-only. A subsequent build must be able to replace its staged copy.
        if (File.Exists(destination))
        {
            var attributes = File.GetAttributes(destination);
            if ((attributes & FileAttributes.ReadOnly) != 0)
                File.SetAttributes(destination, attributes & ~FileAttributes.ReadOnly);
        }
        File.Copy(source, destination, true);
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

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

// Resource staging validation, not a Player build or Windows execution test.
public static class CadBuildRuntimeValidation
{
    private static Task<CadModelConverter.Result> conversion;
    private static string evidence;
    private static DateTime deadline;

    public static void Run()
    {
        if (!Application.isBatchMode || !Application.dataPath.StartsWith(Path.GetTempPath(), StringComparison.Ordinal))
            throw new InvalidOperationException("Only an isolated /tmp project is allowed");
        string[] args = Environment.GetCommandLineArgs();
        string root = args[Array.IndexOf(args, "-cadSourceProject") + 1];
        string fixture = args[Array.IndexOf(args, "-cadFixture") + 1];
        evidence = Directory.GetParent(Application.dataPath).Parent.FullName;
        string linux = Path.Combine(evidence, "linux-staging");
        string windows = Path.Combine(evidence, "windows-staging");
        CadImportBuildPostprocessor.PrepareRuntime(root, linux, BuildTarget.StandaloneLinux64);
        CadImportBuildPostprocessor.PrepareRuntime(root, windows, BuildTarget.StandaloneWindows64);
        if (!File.Exists(Path.Combine(linux, "ExternalCode/CadImport/step_to_glb.py"))
            || !Directory.Exists(Path.Combine(linux, "ExternalCode/CadImport/.runtime/linux-x86_64/packages"))
            || !File.Exists(Path.Combine(windows, "ExternalCode/CadImport/.runtime/windows-x86_64/bundle/python.exe"))
            || !File.Exists(Path.Combine(windows, "ExternalCode/CadImport/.runtime/windows-x86_64/bundle/packages/OCP.cp311-win_amd64.pyd"))
            || Directory.Exists(Path.Combine(windows, "ExternalCode/CadImport/.runtime/linux-x86_64")))
            throw new InvalidOperationException("Incorrect platform runtime staging");
        deadline = DateTime.UtcNow.AddSeconds(60);
        conversion = CadModelConverter.ConvertStepAsync(fixture, linux, Path.Combine(evidence, "staged-cache"), CancellationToken.None);
        EditorApplication.update += Poll;
    }

    private static void Poll()
    {
        if (!conversion.IsCompleted && DateTime.UtcNow < deadline) return;
        EditorApplication.update -= Poll;
        bool passed = conversion.IsCompleted && !conversion.IsFaulted && !conversion.IsCanceled
            && File.Exists(conversion.Result.FilePath) && new FileInfo(conversion.Result.FilePath).Length == 906232;
        File.WriteAllText(Path.Combine(evidence, "build-runtime-result.json"),
            "{\"status\":\"" + (passed ? "PASS" : "FAIL") + "\",\"scope\":\"Linux worker ran; Windows Python and OCP staged; staging check does not execute Windows binaries\"}");
        if (passed) Debug.Log("CAD_BUILD_RUNTIME_PASS");
        else Debug.LogError("CAD_BUILD_RUNTIME_FAIL " + conversion.Exception);
        EditorApplication.Exit(passed ? 0 : 1);
    }
}

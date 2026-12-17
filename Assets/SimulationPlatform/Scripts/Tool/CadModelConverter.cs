using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

/// <summary>按需启动独立STEP转换进程；不依赖设备连接或拧紧Python环境。</summary>
public static class CadModelConverter
{
    public const string ManagementFileFilter =
        "模型(*.glb;*.stp;*.step)\0*.glb;*.stp;*.step;*.GLB;*.STP;*.STEP\0所有文件(*.*)\0*.*\0\0";

    public sealed class Result
    {
        public string FilePath { get; }
        public string Warning { get; }
        internal Result(string path, string warning) { FilePath = path; Warning = warning; }
    }

    public static bool IsStepFile(string path)
    {
        string extension = Path.GetExtension(path);
        return string.Equals(extension, ".stp", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".step", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsManagementModel(string path) => IsStepFile(path)
        || string.Equals(Path.GetExtension(path), ".glb", StringComparison.OrdinalIgnoreCase);

    public static Task<Result> ConvertStepAsync(string source, string applicationRoot, string cacheRoot, CancellationToken cancellation)
    {
        return Task.Run(async () =>
        {
            cancellation.ThrowIfCancellationRequested();
            string workerRoot = Path.Combine(applicationRoot, "ExternalCode", "CadImport");
            string script = Path.Combine(workerRoot, "step_to_glb.py");
            if (!File.Exists(script)) throw new FileNotFoundException("缺少 STP 转换组件：ExternalCode/CadImport/step_to_glb.py");
            string folder = Path.Combine(cacheRoot, "CadImport", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string target = Path.Combine(folder, Path.GetFileNameWithoutExtension(source) + ".glb");
            bool succeeded = false;
            try
            {
                var start = new ProcessStartInfo
                {
                    FileName = ResolvePython(workerRoot),
                    Arguments = "-B -X utf8 " + QuoteArgument(script) + " " + QuoteArgument(source) + " " + QuoteArgument(target),
                    WorkingDirectory = workerRoot,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                start.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
                start.EnvironmentVariables["PYTHONNOUSERSITE"] = "1";
                using (var process = new Process { StartInfo = start })
                {
                    try
                    {
                        process.Start();
                        Task<string> output = process.StandardOutput.ReadToEndAsync();
                        Task<string> errors = process.StandardError.ReadToEndAsync();
                        while (!process.WaitForExit(100)) cancellation.ThrowIfCancellationRequested();
                        await Task.WhenAll(output, errors).ConfigureAwait(false);
                        cancellation.ThrowIfCancellationRequested();
                        if (process.ExitCode != 0)
                        {
                            string detail = errors.Result.Trim();
                            if (string.IsNullOrEmpty(detail)) detail = output.Result.Trim();
                            if (detail.Length > 2000) detail = detail.Substring(detail.Length - 2000);
                            throw new InvalidOperationException(string.IsNullOrEmpty(detail) ? "STP 转换失败，请检查模型文件和转换组件" : detail);
                        }
                        if (!File.Exists(target) || new FileInfo(target).Length <= 20)
                            throw new InvalidOperationException("STP 转换未生成模型文件");
                        succeeded = true;
                        return new Result(target, errors.Result.Trim());
                    }
                    finally
                    {
                        // Only stop the worker created for this request. No device
                        // processes, shared Python server, or unrelated tasks.
                        try
                        {
                            if (!process.HasExited) { process.Kill(); process.WaitForExit(2000); }
                        }
                        catch (InvalidOperationException) { }
                    }
                }
            }
            finally
            {
                if (!succeeded) DeleteCacheDirectory(folder);
            }
        }, cancellation);
    }

    private static string ResolvePython(string workerRoot)
    {
        string configured = Environment.GetEnvironmentVariable("CAD_IMPORT_PYTHON");
        if (!string.IsNullOrWhiteSpace(configured)) return configured.Trim();
        bool windows = Path.DirectorySeparatorChar == '\\';
        string runtime = Path.Combine(workerRoot, ".runtime", windows ? "windows-x86_64" : "linux-x86_64");
        if (windows)
        {
            string bundledPython = Path.Combine(runtime, "bundle", "python.exe");
            if (File.Exists(bundledPython)) return bundledPython;
        }
        string saved = Path.Combine(runtime, "python-path.txt");
        if (File.Exists(saved))
        {
            string interpreter = File.ReadAllText(saved).Trim();
            if (File.Exists(interpreter)) return interpreter;
        }
        return windows ? "python" : "python3";
    }

    // ProcessStartInfo.Arguments is parsed without a shell. Handle spaces,
    // quotes and trailing backslashes in both Windows and Mono argument parsing.
    private static string QuoteArgument(string value)
    {
        var result = new StringBuilder("\"");
        int slashes = 0;
        foreach (char character in value)
        {
            if (character == '\\') { slashes++; continue; }
            result.Append('\\', character == '"' ? slashes * 2 + 1 : slashes);
            result.Append(character);
            slashes = 0;
        }
        result.Append('\\', slashes * 2);
        return result.Append('"').ToString();
    }

    private static void DeleteCacheDirectory(string folder)
    {
        try { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

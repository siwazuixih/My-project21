using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Xml.Serialization;
using GLTFast;
using UnityEditor;
using UnityEngine;

// Isolated probe. It never enters Play mode or loads production scenes/devices.
public static class RealStepValidation
{
    private const string Evidence = "/tmp/wulaoshi-real-step-20261127";
    private static Task running;
    private static DateTime deadline;
    private static readonly List<string> Checks = new List<string>();
    private static Probe conversion;
    private static Snapshot original;

    [Serializable] private sealed class Probe
    {
        public int meshes;
        public int glb_triangles;
        public float[] glb_size_m;
    }
    [Serializable] private sealed class Snapshot
    {
        public int meshFilters;
        public int vertices;
        public int triangles;
        public float[] sizeM;
        public string[] paths;
    }
    [Serializable] private sealed class Result
    {
        public string status;
        public int count;
        public string[] checks;
        public Snapshot loaded;
    }

    public static void Run()
    {
        GltfImport.SetDefaultDeferAgent(new UninterruptedDeferAgent());
        deadline = DateTime.UtcNow.AddSeconds(90);
        EditorApplication.update += Poll;
        running = ValidateAsync();
    }

    private static void Poll()
    {
        if (running == null || (!running.IsCompleted && DateTime.UtcNow < deadline)) return;
        EditorApplication.update -= Poll;
        bool passed = running.IsCompleted && !running.IsFaulted && !running.IsCanceled;
        var result = new Result { status = passed ? "PASS" : "FAIL", count = Checks.Count,
            checks = Checks.ToArray(), loaded = original };
        File.WriteAllText(Path.Combine(Evidence, "unity-result.json"), JsonUtility.ToJson(result, true));
        if (passed) Debug.Log("REAL_STEP_VALIDATION_PASS " + Checks.Count);
        else Debug.LogError("REAL_STEP_VALIDATION_FAIL " + (running.Exception?.ToString() ?? "timeout/cancel"));
        EditorApplication.Exit(passed ? 0 : 1);
    }

    private static void Check(bool value, string description)
    {
        if (!value) throw new InvalidOperationException(description);
        Checks.Add(description);
    }

    private static string Digest(string path)
    {
        using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    private static string ChildPath(Transform item, Transform root)
    {
        var names = new List<string>();
        while (item != root) { names.Add(item.name); item = item.parent; }
        names.Reverse();
        return string.Join("/", names);
    }

    private static async Task<Snapshot> InspectAsync(string path, string label)
    {
        var importer = new GltfImport();
        var root = new GameObject("RealStepProbe");
        var interactionHost = new GameObject("PreviewResetProbe", typeof(RectTransform));
        try
        {
            Check(await importer.Load(PathTool.ToFileUri(path)), label + " actual glTFast load");
            Check(importer.SceneCount == 1, label + " one scene");
            Check(await importer.InstantiateMainSceneAsync(root.transform), label + " instantiate");
            Check(root.transform.childCount == 1 && root.transform.GetChild(0).name == "CadImportRoot", label + " identity wrapper");
            var interaction = interactionHost.AddComponent<ModelMouseInteraction>();
            interaction.modelTransform = root.transform.GetChild(root.transform.childCount - 1);
            interaction.ResetModelTransform();
            Check(interaction.modelTransform.localRotation == Quaternion.identity, label + " production preview reset");
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            Check(filters.Length == conversion.meshes, label + " expected mesh count");
            var allPoints = new List<Vector3>();
            int vertices = 0, triangles = 0;
            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                Check(mesh != null && mesh.vertexCount > 0 && mesh.triangles.Length > 0, label + " nonempty mesh " + filter.name);
                Vector3[] points = mesh.vertices.Select(p => filter.transform.TransformPoint(p)).ToArray();
                Check(points.All(p => !float.IsNaN(p.x) && !float.IsInfinity(p.x)
                    && !float.IsNaN(p.y) && !float.IsInfinity(p.y)
                    && !float.IsNaN(p.z) && !float.IsInfinity(p.z)), label + " finite vertices " + filter.name);
                allPoints.AddRange(points);
                vertices += mesh.vertexCount;
                triangles += mesh.triangles.Length / 3;
                var renderer = filter.GetComponent<MeshRenderer>();
                Check(renderer != null && renderer.enabled && renderer.sharedMaterials.All(m => m != null), label + " renderer/materials " + filter.name);
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                Check(collider.sharedMesh == mesh && collider.bounds.size.sqrMagnitude > 0, label + " mesh collider " + filter.name);
            }
            Check(triangles == conversion.glb_triangles, label + " triangle count preserved");
            Vector3 min = allPoints.Aggregate(Vector3.positiveInfinity, Vector3.Min);
            Vector3 max = allPoints.Aggregate(Vector3.negativeInfinity, Vector3.Max);
            Vector3 size = max - min;
            var expected = new Vector3(conversion.glb_size_m[0], conversion.glb_size_m[1], conversion.glb_size_m[2]);
            Check((size - expected).sqrMagnitude < 1e-10f, label + " metric size and axes after preview reset");
            return new Snapshot { meshFilters = filters.Length, vertices = vertices, triangles = triangles,
                sizeM = new[] { size.x, size.y, size.z },
                paths = filters.Select(f => ChildPath(f.transform, root.transform)).OrderBy(p => p).ToArray() };
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(interactionHost);
            UnityEngine.Object.DestroyImmediate(root);
            importer.Dispose();
        }
    }

    private static async Task ValidateAsync()
    {
        Check(Application.unityVersion == "2022.3.62f2c1", "same Unity editor as production");
        Check(!EditorApplication.isPlaying, "non-Play isolated validation");
        conversion = JsonUtility.FromJson<Probe>(File.ReadAllText(Path.Combine(Evidence, "nist_ftc07.json")));
        string source = Path.Combine(Evidence, "nist_ftc07.glb");
        original = await InspectAsync(source, "original");
        string copied = FileManager.CopyFileToProjectFiles("real-step-probe", source);
        Check(File.Exists(copied) && copied.StartsWith(Path.Combine(PathTool.GetExecutableDirPath(), "Files")), "actual Files copy in isolated project");
        Check(Digest(source) == Digest(copied), "saved GLB bytes unchanged");
        var model = new GlbModel { FilePath = PathTool.GetRelativePathFromExecutableDir(copied), FileName = Path.GetFileName(source) };
        var serializer = new XmlSerializer(typeof(GlbModel));
        string xml = Path.Combine(Evidence, "saved-model.xml");
        using (var stream = File.Create(xml)) serializer.Serialize(stream, model);
        GlbModel reopened;
        using (var stream = File.OpenRead(xml)) reopened = (GlbModel)serializer.Deserialize(stream);
        Check(!Path.IsPathRooted(reopened.FilePath), "relative model path persisted");
        var saved = await InspectAsync(reopened.FilePath, "saved reopened");
        Check(original.paths.SequenceEqual(saved.paths), "node paths stable after save reload");
        string unicode = Path.Combine(Evidence, "含空格 STP 样例", "真实 零件.glb");
        Directory.CreateDirectory(Path.GetDirectoryName(unicode));
        File.Copy(source, unicode, true);
        await InspectAsync(unicode, "Chinese path");
    }
}

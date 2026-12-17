using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Copy to an isolated project's Assets/Editor. Never runs production scenes,
// Play mode, or device services. Pumps the actual production import coroutines.
public static class CadModelImportValidation
{
    private static readonly List<string> Checks = new List<string>();
    private static readonly Stack<IEnumerator> Routines = new Stack<IEnumerator>();
    private static CustomYieldInstruction waiting;
    private static DateTime deadline;
    private static string evidence;
    private static string fixture;
    private const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;

    [Serializable] private sealed class Result { public string status; public int count; public string[] checks; }
    private static FieldInfo Field(string name) => typeof(ModelImport).GetField(name, Flags);
    private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Flags).Invoke(target, args);
    private static GameObject Model(ModelImport edit) => (GameObject)Field("currentModel").GetValue(edit);
    private static bool Loading(ModelImport edit) => (bool)typeof(ModelImport).GetProperty("IsModelLoading", Flags).GetValue(edit);

    public static void Run()
    {
        if (!Application.isBatchMode || !Application.dataPath.StartsWith(Path.GetTempPath(), StringComparison.Ordinal))
            throw new InvalidOperationException("Only an isolated /tmp Unity project is allowed.");
        string[] args = Environment.GetCommandLineArgs();
        fixture = args[Array.IndexOf(args, "-cadFixture") + 1];
        evidence = Path.GetDirectoryName(PathTool.GetExecutableDirPath().TrimEnd(Path.DirectorySeparatorChar));
        GLTFast.GltfImport.SetDefaultDeferAgent(new GLTFast.UninterruptedDeferAgent());
        deadline = DateTime.UtcNow.AddMinutes(3);
        Routines.Push(Validate());
        EditorApplication.update += Tick;
    }

    private static void Check(bool value, string description)
    {
        if (!value) throw new InvalidOperationException(description);
        Checks.Add(description);
    }

    private static void Tick()
    {
        try
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("CAD integration validation timeout");
            if (waiting != null && waiting.keepWaiting) return;
            waiting = null;
            if (Routines.Count == 0) { Finish(true); return; }
            IEnumerator top = Routines.Peek();
            if (!top.MoveNext()) { Routines.Pop(); return; }
            if (top.Current is CustomYieldInstruction custom) waiting = custom;
            else if (top.Current is IEnumerator child) Routines.Push(child);
        }
        catch (Exception error) { Debug.LogException(error); Finish(false); }
    }

    private static void Finish(bool passed)
    {
        EditorApplication.update -= Tick;
        var result = new Result { status = passed ? "PASS" : "FAIL", count = Checks.Count, checks = Checks.ToArray() };
        File.WriteAllText(Path.Combine(evidence, "integration-result.json"), JsonUtility.ToJson(result, true));
        Debug.Log("CAD_INTEGRATION_" + result.status + " " + Checks.Count);
        EditorApplication.Exit(passed ? 0 : 1);
    }

    private static InputField Input(string name) => new GameObject(name, typeof(RectTransform), typeof(InputField)).GetComponent<InputField>();
    private static T Create<T>() where T : ModelImport
    {
        var host = new GameObject(typeof(T).Name);
        host.SetActive(false);
        T edit = host.AddComponent<T>();
        edit.BasePanel = host;
        Transform upload = host.transform;
        foreach (string part in new[] { "Panel", "FormPanel", "UploadBox" })
        {
            var child = new GameObject(part, typeof(RectTransform));
            child.transform.SetParent(upload, false); upload = child.transform;
        }
        new GameObject("UploadHint", typeof(RectTransform), typeof(Text)).transform.SetParent(upload, false);
        edit.ModelParent = new GameObject("PreviewModelParent").transform;
        edit.modelCamera = new GameObject("PreviewCamera", typeof(Camera)).GetComponent<Camera>();
        edit.modelCamera.enabled = false;
        edit.ModelDisplayImage = new GameObject("Preview", typeof(RectTransform), typeof(RawImage), typeof(ModelMouseInteraction)).GetComponent<RawImage>();
        edit.ModelDisplayImage.rectTransform.sizeDelta = new Vector2(800, 500);
        edit.ModelDisplayImage.GetComponent<ModelMouseInteraction>().modelCamera = edit.modelCamera;
        edit.ModelPathInput = Input("ModelPath");
        if (edit is SceneEdit scene)
        {
            scene.SceneNameInput = Input("SceneName"); scene.SceneNameInput.text = "STP场景验证";
            scene.SelectedFileText = new GameObject("Selected", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        }
        if (edit is JointEdit joint)
        {
            joint.JointNameInput = Input("JointName"); joint.JointNameInput.text = "STP接头验证";
            joint.SelectedFileText = new GameObject("Selected", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        }
        return edit;
    }

    private static void Clear(ModelImport edit)
    {
        if (Model(edit) != null) Object.DestroyImmediate(Model(edit));
        Field("currentModel").SetValue(edit, null);
        typeof(ModelImport).GetMethod("ResetEditPreview", Flags).Invoke(edit, null);
    }

    private static IEnumerator Load(ModelImport edit, string path)
    {
        typeof(ModelImport).GetMethod("CancelCadImport", Flags).Invoke(edit, null);
        int revision = (int)Field("modelLoadRevision").GetValue(edit) + 1;
        Field("modelLoadRevision").SetValue(edit, revision);
        typeof(ModelImport).GetProperty("IsModelLoading", Flags).GetSetMethod(true).Invoke(edit, new object[] { true });
        edit.ModelDisplayImage.enabled = false;
        return (IEnumerator)typeof(ModelImport).GetMethod("PrepareModel", Flags).Invoke(edit, new object[] { path, revision });
    }

    private static void Loaded(ModelImport edit, string label)
    {
        Check(!Loading(edit) && Model(edit) != null, label + " actual production import completed");
        var meshes = Model(edit).GetComponentsInChildren<MeshFilter>(true);
        Check(meshes.Length == 2 && meshes.Sum(x => x.sharedMesh.triangles.Length / 3) == 32215, label + " actual mesh geometry");
        Check(edit.ModelDisplayImage.enabled, label + " preview visible");
        Check(Model(edit).transform.localRotation == Quaternion.identity, label + " identity model root after preview reset");
        var points = meshes.SelectMany(m => m.sharedMesh.vertices.Select(v => m.transform.TransformPoint(v))).ToArray();
        Vector3 size = points.Aggregate(Vector3.negativeInfinity, Vector3.Max) - points.Aggregate(Vector3.positiveInfinity, Vector3.Min);
        Check((size - new Vector3(.3116059f, .25768816f, .1358900f)).sqrMagnitude < 1e-10f, label + " correct metres and axes");
    }

    private static IEnumerator Validate()
    {
        Check(!EditorApplication.isPlaying, "no Play or production scenes");
        ModelManager.Load();
        var scene = Create<SceneEdit>();
        var joint = Create<JointEdit>();
        foreach (ModelImport edit in new ModelImport[] { scene, joint })
        {
            Call(edit, "UpdateModelStateUI");
            Check(edit.BasePanel.transform.Find("Panel/FormPanel/UploadBox/UploadHint").GetComponent<Text>().text.Contains("STP"),
                edit.GetType().Name + " updates visible format hint");
            foreach (string extension in new[] { ".glb", ".stp", ".STEP", ".STP" })
            {
                object[] values = { "file" + extension, null };
                Check((bool)edit.GetType().GetMethod("ValidateImportFile", Flags).Invoke(edit, values), edit.GetType().Name + " accepts " + extension);
            }
            object[] rejected = { "file.CATPart", null };
            Check(!(bool)edit.GetType().GetMethod("ValidateImportFile", Flags).Invoke(edit, rejected), edit.GetType().Name + " does not promise unsupported native CATIA");
        }
        string source = Path.Combine(evidence, "含空格 CAD '引号' $模型.STEP");
        File.Copy(fixture, source, true);
        yield return Load(scene, source);
        Loaded(scene, "scene STP");
        Check(scene.SelectedFileText.text.Contains(Path.GetFileName(source)), "scene shows original STEP filename");
        Call(scene, "SaveSceneValues");
        Check(scene.Scene?.Glb != null && scene.Scene.Glb.FileName == Path.GetFileName(source), "scene original filename persisted");
        string saved = scene.Scene.Glb.FilePath;
        Check(!Path.IsPathRooted(saved) && saved.EndsWith(".glb") && File.Exists(PathTool.ResolvePhysicalPath(saved)), "scene saves a durable relative GLB");
        string cache = Path.GetDirectoryName((string)Field("modelFilePath").GetValue(scene));
        Check(cache.StartsWith(Path.Combine(PathTool.GetExecutableDirPath(), "Files")), "scene save leaves temporary conversion path");
        Call(scene, "SaveSceneValues");
        Check(scene.Scene.Glb.FilePath == saved, "repeat save reuses GLB");
        string id = scene.Scene.Id;
        ModelManager.Load(); scene.Scene = ModelManager.GetScene(id);
        Clear(scene);
        yield return Load(scene, PathTool.ResolvePhysicalPath(scene.Scene.Glb.FilePath));
        Loaded(scene, "saved scene reopened");
        Check(scene.SelectedFileText.text.Contains(Path.GetFileName(source)), "original STEP filename after XML reopen");

        string lower = Path.Combine(evidence, "joint.stp"); File.Copy(fixture, lower, true);
        yield return Load(joint, lower);
        Loaded(joint, "joint STP");
        Check(joint.SelectedFileText.text.Contains("joint.stp"), "joint shows STP source name");
        Call(joint, "SaveJointValues");
        Check(joint.Joint?.Glb?.FileName == "joint.stp" && joint.Joint.Glb.FilePath.EndsWith(".glb"), "joint persists source name and converted GLB");

        GameObject previous = Model(scene);
        string bad = Path.Combine(evidence, "invalid.step"); File.WriteAllText(bad, "this is not a STEP model");
        yield return Load(scene, bad);
        Check(!Loading(scene) && Model(scene) == previous && scene.ModelDisplayImage.enabled, "failed STEP preserves previous preview and unblocks editing");

        Clear(scene);
        IEnumerator cancelled = Load(scene, source);
        Check(cancelled.MoveNext(), "start actual conversion before closing");
        Clear(scene);
        yield return cancelled;
        Check(Model(scene) == null && !Loading(scene) && !scene.ModelDisplayImage.enabled, "closed page rejects late STEP result");

        // Conversion dependencies are intentionally unavailable for this import.
        // A persisted GLB still loads and reopens normally.
        Environment.SetEnvironmentVariable("CAD_IMPORT_PYTHON", Path.Combine(evidence, "missing-python"));
        yield return Load(scene, PathTool.ResolvePhysicalPath(saved));
        Loaded(scene, "GLB without CAD interpreter");
        GameObject withoutPython = Model(scene);
        yield return Load(scene, source);
        Check(!Loading(scene) && Model(scene) == withoutPython && scene.ModelDisplayImage.enabled,
            "missing CAD interpreter only fails the STEP request and keeps prior GLB");
        Environment.SetEnvironmentVariable("CAD_IMPORT_PYTHON", null);
        Clear(scene); Clear(joint);
    }
}

using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>仅隔离批处理工程：驱动实际GLB加载协程，不进入Play或调用设备。</summary>
public static class ManagementUiPreviewSmoke
{
    private static SceneEdit edit;
    private static IEnumerator routine;
    private static CustomYieldInstruction waiting;
    private static DateTime deadline;
    private static string fixture;
    private static int stage;

    public static void Run()
    {
        if (!Application.isBatchMode || !Application.dataPath.StartsWith(Path.GetTempPath(), StringComparison.Ordinal))
            throw new InvalidOperationException("GLB冒烟只允许在/tmp隔离批处理工程运行。");
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-managementUiFixture");
        if (at < 0 || at + 1 >= args.Length || !File.Exists(args[at + 1])) throw new Exception("缺少临时GLB测试模型。");
        fixture = args[at + 1];
        // The package's runtime default creates a DontDestroyOnLoad defer host.
        // This explicit no-defer agent is only for this non-Play batch fixture.
        GLTFast.GltfImport.SetDefaultDeferAgent(new GLTFast.UninterruptedDeferAgent());
        ManagementUiValidation.Run();
        var scene = EditorSceneManager.OpenScene("Assets/SimulationPlatform/Scenes/MainScene.unity", OpenSceneMode.Single);
        GameObject root = scene.GetRootGameObjects().Single(x => x.name == "SimulationPlatform");
        Transform content = root.transform.Find("Canvas/MainWindow/ContentPanel");
        content.Find("ProjectManage").gameObject.SetActive(false);
        content.Find("ModelManage").gameObject.SetActive(true);
        content.Find("ModelManage/ModelTabPanel/TabContentPanel/SceneTabContent").gameObject.SetActive(true);
        content.Find("ModelManage/ModelTabPanel/TabContentPanel/JointTabContent").gameObject.SetActive(false);
        edit = root.GetComponentInChildren<SceneEdit>(true);
        edit.Scene = new SceneModel { Id = "ui-smoke", Name = "GLB加载验证", Glb = new GlbModel { FilePath = fixture, FileName = "预览测试.glb" } };
        edit.SceneNameInput.text = edit.Scene.Name;
        edit.BasePanel.SetActive(true);
        Begin(1);
        deadline = DateTime.UtcNow.AddSeconds(60);
        EditorApplication.update += Tick;
    }

    private static FieldInfo Field(string name) => typeof(ModelImport).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
    private static GameObject Model => (GameObject)Field("currentModel").GetValue(edit);

    private static void Begin(int revision)
    {
        Field("modelLoadRevision").SetValue(edit, revision);
        Field("modelFilePath").SetValue(edit, fixture);
        typeof(ModelImport).GetProperty("IsModelLoading", BindingFlags.NonPublic | BindingFlags.Instance)
            .GetSetMethod(true).Invoke(edit, new object[] { true });
        routine = (IEnumerator)typeof(ModelImport).GetMethod("InstantiateGltfModel", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(edit, new object[] { new Uri(fixture).AbsoluteUri, fixture, revision });
        waiting = null;
    }

    private static void Tick()
    {
        try
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("实际GLB加载或取消没有在60秒内结束。");
            if (waiting != null && waiting.keepWaiting) return;
            if (routine.MoveNext()) { waiting = routine.Current as CustomYieldInstruction; return; }
            if (stage < 2)
            {
                if (Model == null || Model.GetComponentsInChildren<Renderer>().Length == 0 || !edit.ModelDisplayImage.enabled)
                    throw new Exception("GLB未完成实例化/预览显示。");
                Bounds bounds = Model.GetComponentsInChildren<Renderer>()[0].bounds;
                if (Vector3.Angle(edit.modelCamera.transform.forward, bounds.center - edit.modelCamera.transform.position) > .1f)
                    throw new Exception("实际GLB的最终相机朝向不正确。");
                if (stage == 0) SaveAndReload();
                Object.DestroyImmediate(Model);
                Field("currentModel").SetValue(edit, null);
                stage++;
                Begin(stage + 1);
                if (stage == 1) return; // Actually import the newly saved relative-path GLB again.
                // Start the asynchronous request, then close before its completion.
                routine.MoveNext();
                waiting = routine.Current as CustomYieldInstruction;
                typeof(ModelImport).GetMethod("ResetEditPreview", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(edit, null);
                return;
            }
            if (Model != null || edit.ModelParent.childCount != 0 || edit.ModelDisplayImage.enabled)
                throw new Exception("已取消请求仍写回模型或预览。");
            Debug.Log("[ManagementUiSmoke] PASS: actual GLB import/instantiation, XML save/reopen, repeated-save file reuse, final framing, late-load cancellation; no Play/hardware/production DB.");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }
    }

    private static void SaveAndReload()
    {
        edit.Scene = null;
        typeof(SceneEdit).GetMethod("SaveSceneValues", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(edit, null);
        if (edit.Scene?.Glb == null || string.IsNullOrEmpty(edit.Scene.Time)) throw new Exception("新场景未保存文件/时间。");
        string path = edit.Scene.Glb.FilePath;
        string originalName = Path.GetFileName(fixture);
        if (edit.Scene.Glb.FileName != originalName || !ManagementUiRules.ModelFileExists(path))
            throw new Exception("原始文件名或保存路径不正确。");
        typeof(SceneEdit).GetMethod("SaveSceneValues", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(edit, null);
        if (edit.Scene.Glb.FilePath != path) throw new Exception("重复保存意外再次复制了模型。");
        string id = edit.Scene.Id;
        ModelManager.Load(); // Only this isolated /tmp project's Configs/models.xml.
        edit.Scene = ModelManager.GetScene(id);
        if (edit.Scene?.Glb?.FileName != originalName || edit.Scene.Glb.FilePath != path)
            throw new Exception("从保存的XML重开场景失败。");
        fixture = PathTool.ResolvePhysicalPath(edit.Scene.Glb.FilePath);
    }

}

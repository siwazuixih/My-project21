using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>管理场景预览验证；不进入Play、不初始化项目数据库、不连接设备。</summary>
public static class ManagementUiValidation
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception("[ManagementUiCheck] " + message);
    }

    [UnityEditor.MenuItem("Tools/Validation/Management UI migration (no hardware)")]
    public static void Run()
    {
        checks = 0;
        const string scenePath = "Assets/SimulationPlatform/Scenes/MainScene.unity";
        var source = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
        bool openedForCheck = !source.IsValid() || !source.isLoaded;
        if (openedForCheck) source = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        var scene = EditorSceneManager.NewPreviewScene();
        foreach (GameObject root in source.GetRootGameObjects())
        {
            GameObject clone = Object.Instantiate(root);
            clone.name = root.name;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone, scene);
        }
        try
        {
            Component[] components = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Component>(true)).ToArray();
            GameObject[] missing = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true))
                .Where(x => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject) > 0).Select(x => x.gameObject).ToArray();
            Check(components.Count(x => x == null) == 2 && missing.Length == 2
                && missing.All(x => x.name == "TransformHandler" || x.name == "MainWindow"), "no new missing scripts beyond two pre-existing outside the migrated groups");
            ProjectList project = components.OfType<ProjectList>().Single();
            SceneList scenes = components.OfType<SceneList>().Single();
            JointList joints = components.OfType<JointList>().Single();
            Check(project.transform.parent.GetComponent<Image>() is Image projectBackground
                && Mathf.Approximately(projectBackground.color.a, 0f), "project parent background must not wash out the dark theme");
            Check(project.ProjectItemPrefab.GetComponent<ProjectItem>() != null, "new project row");
            Check(project.projectEdit != null && project.AddButton != null && project.SearchBtn != null && project.SearchInputField != null, "project entry/search bindings");
            Check(project.PrevButton != null && project.NextButton != null && project.CurrentPageText != null && project.TotalCountText != null, "project pagination");
            Check(scenes.SceneItemPrefab.GetComponent<SceneItem>() != null && scenes.sceneEdit != null && scenes.AddButton != null, "scene row/editor bindings");
            Check(scenes.SearchInputField != null && scenes.SearchBtn != null && scenes.PrevButton != null && scenes.NextButton != null, "scene search/pagination");
            Check(joints.jointEdit != null && joints.AddButton != null && joints.PrevButton != null && joints.NextButton != null, "joint entry/pagination");
            Check(!components.Any(x => x != null && (x.name == "TaskTabPanel" || x.name == "StepTaskPanel")), "legacy static history must not be imported");
            Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimulationPlatform/Prefabs/TaskCell.prefab") == null, "history row must have one GUID owner");
            Check(Resources.Load<GameObject>("Run/History/TaskCell") != null && Resources.Load<GameObject>("Run/History/StepCell") != null, "current dynamic history resources");

            ModelImport[] edits = { joints.jointEdit, scenes.sceneEdit, project.projectEdit };
            foreach (ModelImport edit in edits)
            {
                Check(edit.gameObject.activeInHierarchy && !edit.BasePanel.activeSelf, edit.name + " host/page activation");
                Check(edit.ModelParent != null && edit.ModelParent.gameObject.activeInHierarchy && edit.ModelDisplayImage != null && edit.modelCamera != null, edit.name + " preview bindings");
                Check(edit.ExitBtn != null, edit.name + " back binding");
                foreach (string field in new[] { "CancelBtn", "RefreshViewBtn", "FocusViewBtn", "TitleText", "TitleCrumbText" })
                    Check(edit.GetType().GetField(field).GetValue(edit) is Object value && value != null, edit.name + "." + field);
                Check(!edit.ModelDisplayImage.enabled, edit.name + " empty preview hidden");
                ValidateCamera(edit, scene);
            }

            string error;
            Check(!ManagementUiRules.ValidateNumber("", "数值", out error), "empty number rejected");
            Check(!ManagementUiRules.ValidateNumber("NaN", "数值", out error), "NaN rejected");
            Check(!ManagementUiRules.ValidateNumber("Infinity", "数值", out error), "infinite number rejected");
            Check(ManagementUiRules.ValidateNumber("0", "数值", out error), "no invented positive hardware threshold");
            Check(ManagementUiRules.ValidateNumber("12.5", "数值", out error), "decimal accepted");
            Check(!ManagementUiRules.ValidateModel("", "missing.glb", true, out error), "empty model name rejected");
            Check(!ManagementUiRules.ValidateModel("sample", "missing.glb", true, out error), "missing model rejected");
            var run = new RunRecord { Result = RunRecordResult.Dispatched.ToString() };
            Check(ManagementUiRules.ProjectStatus(true, run) == "已下发", "dispatch is not failed/completed");
            run.Result = RunRecordResult.Interrupted.ToString();
            Check(ManagementUiRules.ProjectStatus(true, run) == "已中断", "interruption distinct");
            run.Result = RunRecordResult.Success.ToString(); run.Mode = RunType.SIMULATION;
            Check(ManagementUiRules.ProjectStatus(true, run) == "仿真完成", "simulation distinct");
            run.Mode = RunType.REALTIME; run.Completed = false;
            Check(ManagementUiRules.ProjectStatus(true, run) == "历史成功", "legacy success unconfirmed");
            run.Completed = true;
            Check(ManagementUiRules.ProjectStatus(true, run) == "运行完成", "completed real run");
            Check(ManagementUiRules.ProjectStatus(false, run) == "未设置", "missing scene overrides historical result");

            var serializer = new XmlSerializer(typeof(Project));
            Project old;
            using (var reader = new StringReader("<Project Id=\"old\" Name=\"旧项目\"><Scene Id=\"scene-old\"/><Replaces/><ProjectRecords/></Project>"))
                old = (Project)serializer.Deserialize(reader);
            Check(old.Id == "old" && string.IsNullOrEmpty(old.Time), "old project XML without new time");
            Check(old.Scene.Id == "scene-old", "old scene association retained");
            Check(old.Replaces != null && old.ProjectRecords != null, "old project collections retained");
            var modelSerializer = new XmlSerializer(typeof(SceneModel));
            SceneModel oldScene;
            using (var reader = new StringReader("<SceneModel Id=\"scene-old\" Name=\"旧场景\"><Glb><Path>Files/old.glb</Path></Glb></SceneModel>"))
                oldScene = (SceneModel)modelSerializer.Deserialize(reader);
            Check(oldScene.Glb.FilePath == "Files/old.glb" && string.IsNullOrEmpty(oldScene.Glb.FileName) && string.IsNullOrEmpty(oldScene.Time), "old model XML without filename/time");
            Check(PathTool.GetDisplayModelFileName(null, "Files/管接头_20261112100000.glb") == "管接头.glb", "old timestamp filename fallback");
            Check(PathTool.GetDisplayModelFileName("原始.glb", "Files/其他_20261112100000.glb") == "原始.glb", "original filename preferred");

            ValidateLists(project, scenes, joints);
            WulaoshiMigrationValidation.Run();
            Debug.Log("[ManagementUiCheck] PASS " + checks + " checks: scene bindings, edit previews, legacy XML, validation, status semantics and existing history/export resources; no Play/hardware/production DB.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
            if (openedForCheck) EditorSceneManager.CloseScene(source, true);
        }
    }

    private static void Invoke(object target, string method)
    {
        target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Invoke(target, null);
    }

    private static void ClearPreviewRows(Transform content)
    {
        // Runtime clears defer destruction to the frame boundary. These edit-mode
        // checks clear temporary rows immediately before testing each next request.
        foreach (Transform row in content.Cast<Transform>().ToArray()) Object.DestroyImmediate(row.gameObject);
    }

    private static void ValidateLists(ProjectList project, SceneList scenes, JointList joints)
    {
        XmlProject previousProjects = ProjectManager.XmlProject;
        XmlModel previousModels = ModelManager.XmlModel;
        try
        {
            ProjectManager.XmlProject = new XmlProject();
            ModelManager.XmlModel = new XmlModel();
            for (int i = 0; i < 22; i++)
            {
                ProjectManager.XmlProject.Projects.Add(new Project { Id = "ui-check-" + i, Name = "项目-" + i });
                ModelManager.XmlModel.Scenes.Add(new SceneModel { Id = "ui-scene-" + i, Name = "Scene-" + i });
                ModelManager.XmlModel.Joints.Add(new JointModel { Id = "ui-joint-" + i, Name = "接头-" + i });
            }
            Invoke(project, "Awake");
            project.RefreshProjectList();
            Check(project.ProjectTableContent.childCount == 10 && project.CurrentPageText.text == "1/3", "project first page");
            Check(!project.PrevButton.interactable && project.NextButton.interactable, "project first-page buttons");
            ClearPreviewRows(project.ProjectTableContent);
            project.NextButton.onClick.Invoke();
            Check(project.ProjectTableContent.childCount == 10 && project.CurrentPageText.text == "2/3", "project next-page binding");
            ClearPreviewRows(project.ProjectTableContent);
            project.NextButton.onClick.Invoke();
            Check(project.ProjectTableContent.childCount == 2 && project.CurrentPageText.text == "3/3", "project final page");
            ProjectManager.XmlProject.Projects.RemoveRange(20, 2);
            ClearPreviewRows(project.ProjectTableContent);
            project.RefreshProjectList();
            Check(project.CurrentPageText.text == "2/2" && project.ProjectTableContent.childCount == 10, "removed final page clamps to previous page");
            ClearPreviewRows(project.ProjectTableContent);
            project.SearchInputField.text = "项目-19";
            project.SearchBtn.onClick.Invoke();
            Check(project.ProjectTableContent.childCount == 1 && project.TotalCountText.text == "1", "project search binding");
            ClearPreviewRows(project.ProjectTableContent);
            project.SearchInputField.text = "not-found";
            project.SearchInputField.onEndEdit.Invoke("not-found");
            Check(project.ProjectTableContent.childCount == 0 && project.CurrentPageText.text == "1/1" && !project.NextButton.interactable, "project empty search/end-edit binding");

            Invoke(scenes, "Awake");
            scenes.RefreshSceneList();
            Check(scenes.SceneTableContent.childCount == 10 && scenes.CurrentPageText.text == "1/3", "scene first page");
            ClearPreviewRows(scenes.SceneTableContent);
            scenes.NextButton.onClick.Invoke();
            Check(scenes.SceneTableContent.childCount == 10 && scenes.CurrentPageText.text == "2/3", "scene next-page binding");
            ClearPreviewRows(scenes.SceneTableContent);
            scenes.SearchInputField.text = "scene-21";
            scenes.SearchBtn.onClick.Invoke();
            Check(scenes.SceneTableContent.childCount == 1 && scenes.TotalCountText.text == "1", "scene case-insensitive search");

            Invoke(joints, "Start");
            Check(joints.JointTableContent.childCount == 10 && joints.CurrentPageText.text == "1/3", "joint first page");
            ClearPreviewRows(joints.JointTableContent);
            joints.NextButton.onClick.Invoke();
            ClearPreviewRows(joints.JointTableContent);
            joints.NextButton.onClick.Invoke();
            Check(joints.JointTableContent.childCount == 2 && joints.CurrentPageText.text == "3/3", "joint final-page binding");
            ModelManager.XmlModel.Joints.Clear();
            ClearPreviewRows(joints.JointTableContent);
            joints.RefreshJointList();
            Check(joints.JointTableContent.childCount == 0 && joints.CurrentPageText.text == "1/1", "joint empty list");

            project.projectEdit.Project = new Project { Scene = new Scene { Id = "deleted-scene" } };
            Invoke(project.projectEdit, "PopulateSceneDropdown");
            Check(project.projectEdit.ProjectDropdown.options[0].text.Contains("原场景已不存在")
                && project.projectEdit.GetType().GetField("selectedSceneId", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(project.projectEdit) == null,
                "deleted association does not silently select a different scene");
            project.projectEdit.Project = null;
            ModelManager.XmlModel.Scenes.Clear();
            project.projectEdit.ProjectDropdown.captionText.text = "stale";
            Invoke(project.projectEdit, "PopulateSceneDropdown");
            Check(project.projectEdit.ProjectDropdown.captionText.text == "", "empty scene list clears stale dropdown caption");
        }
        finally
        {
            ClearPreviewRows(project.ProjectTableContent);
            ClearPreviewRows(scenes.SceneTableContent);
            ClearPreviewRows(joints.JointTableContent);
            ProjectManager.XmlProject = previousProjects;
            ModelManager.XmlModel = previousModels;
        }
    }

    private static void ValidateCamera(ModelImport edit, UnityEngine.SceneManagement.Scene scene)
    {
        GameObject model = new GameObject("PreviewModelValidation");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
        model.transform.SetParent(edit.ModelParent, false);
        GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mesh.transform.SetParent(model.transform, false);
        mesh.transform.localPosition = new Vector3(2, 1, 0);
        typeof(ModelImport).GetField("currentModel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(edit, model);
        ModelMouseInteraction interaction = edit.ModelDisplayImage.GetComponent<ModelMouseInteraction>();
        interaction.modelTransform = model.transform;
        edit.GetType().GetMethod("OnPreviewReady", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(edit, null);
        Vector3 center = mesh.GetComponent<Renderer>().bounds.center;
        Check(Vector3.Angle(edit.modelCamera.transform.forward, center - edit.modelCamera.transform.position) < .1f, edit.name + " final camera aims at model bounds");
        typeof(ModelMouseInteraction).GetMethod("ApplyZoom", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interaction, new object[] { .1f });
        typeof(ModelMouseInteraction).GetMethod("ApplySmoothTransform", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interaction, null);
        Check(Vector3.Angle(edit.modelCamera.transform.forward, center - edit.modelCamera.transform.position) < .1f, edit.name + " zoom preserves off-center framing");
        model.transform.localScale = Vector3.one * .001f;
        edit.GetType().GetMethod("OnPreviewReady", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(edit, null);
        Bounds small = mesh.GetComponent<Renderer>().bounds;
        Check(edit.modelCamera.nearClipPlane < Vector3.Distance(small.center, edit.modelCamera.transform.position) - small.extents.magnitude,
            edit.name + " millimeter model not cut by legacy near clipping plane");
        // The runtime path uses deferred Destroy. In an edit-mode preview, dispose
        // the temporary model explicitly after checking invalidation of references.
        typeof(ModelImport).GetField("currentModel", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(edit, null);
        typeof(ModelImport).GetMethod("ResetEditPreview", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(edit, null);
        Check(!edit.ModelDisplayImage.enabled && interaction.modelTransform == null, edit.name + " closing invalidates preview");
        Object.DestroyImmediate(model);
    }
}

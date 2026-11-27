using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>检查正式入口UI绑定和编辑页状态；仅预览副本，无账号保存或设备动作。</summary>
public static class AllUiValidation
{
    private static int checks;
    private static void Check(bool value, string message)
    {
        checks++;
        if (!value) throw new Exception("[AllUiCheck] " + message);
    }

    [UnityEditor.MenuItem("Tools/Validation/All application UI (no hardware)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请停止Play后再运行UI预览检查。");
        checks = 0;
        Inspect("LoginScene", roots =>
        {
            Login login = roots.SelectMany(x => x.GetComponentsInChildren<Login>(true)).Single();
            Check(login.AccountTxt != null && login.PwdTxt != null && login.LoginBtn != null, "login input/button bindings");
            Check(login.ErrorMsgTxt != null && login.Alarm != null, "login error presentation");
            Check(login.PwdTxt.contentType == InputField.ContentType.Password, "login password masked");
            Check(login.TargetSceneName == "MainScene", "login enters current management scene");
        });
        Inspect("MainScene", roots =>
        {
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject clone = Object.Instantiate(roots.Single(x => x.name == "SimulationPlatform"));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone, preview);
                Menu menu = clone.GetComponentInChildren<Menu>(true);
                Check(menu.ContentPanel != null && menu.ProjectMenu != null && menu.ModelMenu != null && menu.PrivilegeMenu != null, "main navigation");
                foreach (MenuItem item in clone.GetComponentsInChildren<MenuItem>(true))
                    Check(item.menuItems.Count == item.contentPanels.Count && item.menuItems.All(x => x != null) && item.contentPanels.All(x => x != null), "sidebar menu maps to panels");
                UserList users = clone.GetComponentInChildren<UserList>(true);
                UserEdit edit = users.userEdit;
                Check(users.prefab != null && users.tablecontent != null && users.AddButton != null && edit != null, "user list bindings");
                Check(edit.AccountNameInput != null && edit.UserNameInput != null && edit.DepartmentInput != null && edit.PasswordInput != null, "user form inputs");
                Check(edit.CancelButton != null && edit.ConfirmButton != null && edit.privilegeToggleControl != null, "user actions/privileges");
                typeof(UserEdit).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(edit, null);
                Check(edit.BackButton != null, "user back arrow auto-bound");
                Check((edit.DepartmentInput.placeholder as Text)?.text == "请输入部门", "department placeholder");
                var toggles = edit.privilegeToggleControl;
                edit.ShowEditPanel(new Account { AccountName = "ui-preview", UserName = "预览", PrivilegeList = new System.Collections.Generic.List<Privilege> { Privilege.Module_Account, Privilege.Module_Project, Privilege.Module_RealRun, Privilege.Menu_Model } });
                Check(toggles.UserManageToggle.isOn && toggles.ProjectManageToggle.isOn && toggles.RealRunToggle.isOn && toggles.ModelManageToggle.isOn, "editing restores privileges");
                edit.ShowEditPanel(null);
                Check(new[] { toggles.UserManageToggle, toggles.ProjectManageToggle, toggles.RealRunToggle, toggles.ModelManageToggle, toggles.SimulationToggle, toggles.OperationLogToggle }.All(x => !x.isOn), "new user clears previous privileges");
                Check(edit.AccountNameInput.text == "" && edit.UserNameInput.text == "" && edit.DepartmentInput.text == "" && edit.PasswordInput.text == "", "new user clears previous form values");
                Check(edit.AccountNameInput.interactable && edit.ValidToggle.isOn, "new user restores editable/default state");
                edit.BackButton.onClick.Invoke();
                Check(!edit.gameObject.activeSelf && users.gameObject.activeSelf, "user back arrow returns to list");
                OperationList logs = clone.GetComponentInChildren<OperationList>(true);
                Check(logs.prefab != null && logs.tablecontent != null && logs.SearchButton != null && logs.AccountInputField != null && logs.TypeDropdown != null, "operation log search/table");
                Check(logs.PrevButton != null && logs.NextButton != null && logs.TotalCountText != null && logs.CurrentPageText != null && logs.dayChoose != null, "operation log paging/time filters");
                foreach (DayPicker picker in clone.GetComponentsInChildren<DayPicker>(true))
                    Check(picker.DateButton != null && picker.ZCalendar != null, "date picker bindings");
                foreach (ModelImport model in clone.GetComponentsInChildren<ModelImport>(true))
                {
                    Button[] actions = model is ProjectEdit project ? new[] { project.SaveProjectBtn, project.CancelBtn }
                        : model is JointEdit joint ? new[] { joint.SaveJointBtn, joint.CancelBtn }
                        : model is SceneEdit scene ? new[] { scene.SaveSceneBtn, scene.ColliderBtn, scene.CancelBtn } : null;
                    if (actions == null) continue;
                    UIUtil.AlignFooterActions(actions);
                    foreach (Button action in actions)
                    {
                        var rect = (RectTransform)action.transform;
                        Check(rect.anchorMin == new Vector2(1, .5f) && rect.pivot == new Vector2(1, .5f) && rect.anchoredPosition.x <= -24, "editor action stays inset from right edge");
                    }
                }
                var statusObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimulationPlatform/Prefabs/StatusPanel.prefab"), clone.transform);
                StatusPanel status = statusObject.GetComponentInChildren<StatusPanel>(true);
                foreach (StatusType state in new[] { StatusType.SUCCESS, StatusType.ERROR, StatusType.WARNING })
                {
                    status.StatusType = state;
                    typeof(StatusPanel).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(status, null);
                    Color color = status.Text.color;
                    Check(color.r >= 0 && color.r <= 1 && color.g >= 0 && color.g <= 1 && color.b >= 0 && color.b <= 1 && color.a == 1, "status color is normalized " + state);
                    Check(status.Image.sprite != null, "status icon " + state);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        });
        Inspect("RunScene", roots =>
        {
            Simulation run = roots.SelectMany(x => x.GetComponentsInChildren<Simulation>(true)).Single();
            Check(run.Back != null && run.PathPlanButton != null && run.ResetButton != null && run.ColliderGenButton != null, "run navigation/planning actions");
            Check(run.SimBtn != null && run.RealBtn != null && run.RightSim != null && run.RightReal != null && run.StatusSim != null && run.StatusReal != null, "run mode panels");
            Check(run.RobotIpInput != null && run.ChassisIpInput != null && run.SpeedSlider != null && run.StepRunToggle != null && run.SyncToggle != null, "run parameter controls");
            Check(run.robotConnection != null && run.boltConnection != null && run.Notice != null && run.JointReplace != null, "run status/notice/joint controls");
            RuntimeConsole console = roots.SelectMany(x => x.GetComponentsInChildren<RuntimeConsole>(true)).Single();
            Check(console.logTextDisplay != null, "runtime console text binding");
        });
        Debug.Log("[AllUiCheck] PASS " + checks + " checks: login, menus, users, permissions reset/back, logs/calendar, footer bounds, status colors and run UI bindings; no Play/account save/production DB/hardware.");
    }

    private static void Inspect(string sceneName, Action<GameObject[]> inspect)
    {
        string path = "Assets/SimulationPlatform/Scenes/" + sceneName + ".unity";
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try { inspect(scene.GetRootGameObjects()); }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}

using System;
using System.Reflection;
using System.Threading;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 只构建内存UI和配置；不运行Start/Play、服务或设备回调。
public static class V4ContactValidation
{
    private static void Set(object owner, string field, object value) => owner.GetType().GetField(field,
        BindingFlags.NonPublic | BindingFlags.Instance).SetValue(owner, value);
    private static void Require(bool valid, string reason)
    { if (!valid) throw new Exception("[V4ContactCheck] " + reason); }

    [UnityEditor.MenuItem("Tools/Validation/V4 contact UI and parameters (no hardware)")]
    public static void Run()
    {
        SemiAutomaticValidation.Run();
        var preview = EditorSceneManager.NewPreviewScene();
        var previous = FieldCommissioningPanel.Active;
        FieldCommissioningPanel panel = null;
        using (var cancel = new CancellationTokenSource())
        {
            try
            {
                var root = new GameObject("V4ContactPreview");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
                panel = root.AddComponent<FieldCommissioningPanel>();
                var servo = root.AddComponent<ServoTighteningController>();
                typeof(FieldCommissioningPanel).GetProperty("Active").GetSetMethod(true).Invoke(null, new object[] { panel });
                Set(panel, "servo", servo); Set(panel, "<Busy>k__BackingField", true); Set(panel, "cancellation", cancel);
                servo.FieldWorkflowOwned = true;
                var button = new GameObject("Continue", typeof(RectTransform), typeof(Button)); button.transform.SetParent(root.transform);
                var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)); label.transform.SetParent(button.transform);
                Set(servo, "toggleButton", button.GetComponent<Button>()); Set(servo, "toggleButtonText", label.GetComponent<TextMeshProUGUI>());
                var stop = new GameObject("Stop", typeof(RectTransform), typeof(Button)); stop.transform.SetParent(root.transform);
                Set(servo, "stopButton", stop.GetComponent<Button>());
                var update = typeof(ServoTighteningController).GetMethod("UpdateButtonState", BindingFlags.NonPublic | BindingFlags.Instance);
                var confirmationType = typeof(ServoTighteningController).GetNestedType("AssemblyConfirmation", BindingFlags.NonPublic);
                var events = new[] { "entry_prepared", "seated", "fixed_released", "axial_path_clear", "hex_disengaged", "opening_home", "tool_cleared" };
                var labels = new[] { "确认准备", "确认套接", "确认释放", "确认退出", "确认脱离", "确认开口", "确认避让" };
                foreach (bool formal in new[] { false, true })
                {
                    Set(panel, "semiAutomatic", formal);
                    for (int i = 0; i < events.Length; i++)
                    {
                        var decoded = JsonUtility.FromJson("{\"cycle_id\":1,\"confirmation_id\":\"test\",\"event\":\"" + events[i] + "\",\"text\":\"现场机械条件\"}", confirmationType);
                        Set(servo, "assemblyConfirmation", decoded);
                        update.Invoke(servo, null);
                        Require(panel.WaitingForAssemblyConfirmation && button.GetComponent<Button>().interactable, "confirmation enabled in both entries");
                        Require(label.GetComponent<TextMeshProUGUI>().text == labels[i] && servo.AssemblyConfirmationText == "现场机械条件", "Unity JSON event and toolbar label match");
                        Require(stop.GetComponent<Button>().interactable, "stop remains available while awaiting confirmation");
                        Set(servo, "assemblyConfirmRunning", true); update.Invoke(servo, null);
                        Require(!button.GetComponent<Button>().interactable, "duplicate confirmation disabled");
                        Set(servo, "assemblyConfirmRunning", false);
                    }
                }
                cancel.Cancel(); update.Invoke(servo, null);
                Require(!panel.WaitingForAssemblyConfirmation && !button.GetComponent<Button>().interactable, "cancel revokes confirmation");
                servo.FieldWorkflowOwned = false;
                Require(!servo.ConfirmAssemblyAsync().GetAwaiter().GetResult().Success, "unowned confirmation rejected before network access");
                Set(servo, "assemblyConfirmation", null);

                var settings = new FieldCommissioningSettings();
                var resolved = settings.ResolveContactBudgets(true, true);
                Require(settings.contactStageTimeoutSeconds == 0 && resolved.contactStageTimeoutSeconds == 150 && resolved.exitStageTimeoutSeconds == 111,
                    "actual Unity JSON copy and automatic budget agree with Python");
                settings.withdrawalMm = -1; settings.exitStageTimeoutSeconds = -1; settings.toolIp = ""; settings.chassisIp = "";
                Require(settings.ResolveContactBudgets(true, false).contactStageTimeoutSeconds == 150, "unused exit/device parameters do not block insertion");
                Require(ServoTighteningController.ContactApiVersion == 6 && ServoTighteningController.ContactProfile == "contact-recovery-v4-20261105", "V4 service contract");
                Debug.Log("[V4ContactCheck] PASS 61 assertions: both entry UIs, seven mechanical events, JSON labels, duplicate/cancel/ownership guards and scoped automatic budgets; no hardware/DB accessed.");
            }
            finally
            {
                if (panel != null) Set(panel, "<Busy>k__BackingField", false);
                typeof(FieldCommissioningPanel).GetProperty("Active").GetSetMethod(true).Invoke(null, new object[] { previous });
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }
    }
}

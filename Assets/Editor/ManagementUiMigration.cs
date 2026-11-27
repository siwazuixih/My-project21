using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using UnityScene = UnityEngine.SceneManagement.Scene;

/// <summary>显式批处理迁移工具：只迁管理页，在隔离工程执行后审阅生成场景。</summary>
public static class ManagementUiMigration
{
    private const string MainScene = "Assets/SimulationPlatform/Scenes/MainScene.unity";
    private const string CanvasPath = "SimulationPlatform/Canvas/";
    private const string ContentPath = CanvasPath + "MainWindow/ContentPanel/";

    public static void ApplyFromSource()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-managementUiSource");
        if (!Application.isBatchMode || index < 0 || index + 1 >= args.Length)
            throw new InvalidOperationException("管理UI迁移只允许在明确指定来源场景的隔离批处理工程中执行。");
        string sourcePath = args[index + 1];
        if (!sourcePath.StartsWith("Assets/Editor/", StringComparison.Ordinal) || !File.Exists(sourcePath))
            throw new InvalidOperationException("来源场景必须放在隔离工程Assets/Editor目录。");

        UnityScene target = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
        UnityScene source = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Additive);
        try
        {
            var donorMap = new Dictionary<Object, Object>();
            var replacements = new Dictionary<Object, Object>();
            Dictionary<string, Transform> targetPaths = Paths(target);
            foreach (var entry in Paths(source))
                if (targetPaths.TryGetValue(entry.Key, out Transform matching))
                    PairComponents(entry.Value, matching, donorMap);

            string[] groups =
            {
                ContentPath + "ProjectManage/ProjectTabPanel",
                ContentPath + "ModelManage/ModelTabPanel/TabContentPanel/SceneTabContent",
                ContentPath + "ModelManage/ModelTabPanel/TabContentPanel/JointTabContent"
            };
            var removed = new List<GameObject>();
            foreach (string path in groups)
            {
                Transform previous = Find(target, path);
                Transform incoming = Find(source, path);
                if (incoming.GetComponentsInChildren<Component>(true).Any(x => x == null))
                    throw new Exception("新管理页内部存在Missing Script：" + path);
                int sibling = previous.GetSiblingIndex();
                GameObject clone = Object.Instantiate(incoming.gameObject, previous.parent, false);
                clone.name = previous.name;
                clone.transform.SetSiblingIndex(sibling);
                clone.SetActive(previous.gameObject.activeSelf);
                PairTrees(incoming, clone.transform, donorMap);
                PairExisting(previous, clone.transform, replacements);
                removed.Add(previous.gameObject);
            }

            // This parent is outside ProjectTabPanel. Its old translucent white
            // Image would wash out the new page even when the child UI is correct.
            Find(target, ContentPath + "ProjectManage").GetComponent<Image>().color =
                Find(source, ContentPath + "ProjectManage").GetComponent<Image>().color;

            foreach (string host in new[] { "JointModelWindow", "SceneModelWindow", "ProjectModelWindow" })
            {
                ModelImport existing = Find(target, CanvasPath + host).GetComponent<ModelImport>();
                ModelImport incoming = Find(source, CanvasPath + host).GetComponent<ModelImport>();
                EditorUtility.CopySerializedManagedFieldsOnly(incoming, existing);
            }

            // Remap references before destroying old trees; never silently retain a donor-scene reference.
            foreach (GameObject root in target.GetRootGameObjects())
                foreach (Component component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || component is Transform) continue;
                    var serialized = new SerializedObject(component);
                    SerializedProperty property = serialized.GetIterator();
                    bool modified = false;
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                        // Unity owns hierarchy/component identity. Rebinding those
                        // native fields corrupts the tree; only rebind user/UI references.
                        if (property.propertyPath == "m_GameObject" || property.propertyPath == "m_Script"
                            || property.propertyPath == "m_CorrespondingSourceObject"
                            || property.propertyPath == "m_PrefabInstance" || property.propertyPath == "m_PrefabAsset") continue;
                        Object value = property.objectReferenceValue;
                        if (value == null) continue;
                        if (donorMap.TryGetValue(value, out Object mapped) || replacements.TryGetValue(value, out mapped))
                        {
                            property.objectReferenceValue = mapped;
                            modified = true;
                        }
                        else if (InScene(value, source))
                            throw new Exception("未映射的来源引用：" + component.name + "." + property.propertyPath + " -> " + value.name);
                    }
                    if (modified) serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            foreach (GameObject old in removed) Object.DestroyImmediate(old);

            foreach (ModelImport edit in target.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<ModelImport>(true)))
            {
                if (!(edit is SceneEdit) && !(edit is JointEdit) && !(edit is ProjectEdit)) continue;
                // Keep the original model-host hierarchy; remove its former modal widgets.
                StripOldWidgets(edit.transform, edit.ModelParent);
                edit.gameObject.SetActive(true);
                edit.BasePanel.SetActive(false);
                edit.ModelDisplayImage.enabled = false;
                var interaction = new SerializedObject(edit.ModelDisplayImage.GetComponent<ModelMouseInteraction>());
                interaction.FindProperty("frameModelBounds").boolValue = true;
                interaction.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform sceneTab = Find(target, groups[1]);
            foreach (Text label in sceneTab.GetComponentsInChildren<Text>(true))
                if (label.text == "创建时间") label.text = "保存时间";

            EditorSceneManager.MarkSceneDirty(target);
            if (!EditorSceneManager.SaveScene(target)) throw new Exception("管理场景保存失败。");
            AssetDatabase.SaveAssets();
            ManagementUiValidation.Run();
            Debug.Log("[ManagementUiMigration] PASS: three management groups migrated, original hosts/camera and history adapter retained.");
        }
        finally { EditorSceneManager.CloseScene(source, true); }
    }

    private static bool InScene(Object value, UnityScene scene)
    {
        if (value is GameObject go) return go.scene == scene;
        return value is Component component && component.gameObject.scene == scene;
    }

    private static void StripOldWidgets(Transform root, Transform modelRoot)
    {
        foreach (Transform child in root.Cast<Transform>().ToArray())
        {
            if (child == modelRoot) continue;
            if (modelRoot.IsChildOf(child)) StripOldWidgets(child, modelRoot);
            else Object.DestroyImmediate(child.gameObject);
        }
        foreach (Graphic graphic in root.GetComponents<Graphic>()) Object.DestroyImmediate(graphic);
        foreach (CanvasRenderer renderer in root.GetComponents<CanvasRenderer>()) Object.DestroyImmediate(renderer);
    }

    private static void PairExisting(Transform old, Transform replacement, Dictionary<Object, Object> map)
    {
        PairComponents(old, replacement, map);
        foreach (Transform child in old)
        {
            Transform match = replacement.Find(child.name);
            if (match != null) PairExisting(child, match, map);
        }
    }

    private static void PairTrees(Transform source, Transform clone, Dictionary<Object, Object> map)
    {
        PairComponents(source, clone, map);
        if (source.childCount != clone.childCount) throw new Exception("克隆层级数量不一致。");
        for (int i = 0; i < source.childCount; i++) PairTrees(source.GetChild(i), clone.GetChild(i), map);
    }

    private static void PairComponents(Transform source, Transform target, Dictionary<Object, Object> map)
    {
        map[source.gameObject] = target.gameObject;
        foreach (Component component in source.GetComponents<Component>())
        {
            if (component == null) continue;
            Component[] a = source.GetComponents(component.GetType());
            Component[] b = target.GetComponents(component.GetType());
            int index = Array.IndexOf(a, component);
            if (index < b.Length) map[component] = b[index];
        }
    }

    private static Transform Find(UnityScene scene, string path)
    {
        if (Paths(scene).TryGetValue(path, out Transform value)) return value;
        throw new Exception("场景缺少对象：" + path);
    }

    private static Dictionary<string, Transform> Paths(UnityScene scene)
    {
        var result = new Dictionary<string, Transform>();
        foreach (GameObject root in scene.GetRootGameObjects()) AddPath(root.transform, root.name, result);
        return result;
    }

    private static void AddPath(Transform root, string path, Dictionary<string, Transform> paths)
    {
        // Only named management roots/shared hosts are used for cross-tree matching.
        if (!paths.ContainsKey(path)) paths[path] = root;
        foreach (Transform child in root) AddPath(child, path + "/" + child.name, paths);
    }
}

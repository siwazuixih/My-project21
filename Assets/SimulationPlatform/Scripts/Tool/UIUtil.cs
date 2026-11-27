using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIUtil
{
    /// <summary>整页编辑的底部按钮按从右到左排列，固定在父面板内侧。</summary>
    public static void AlignFooterActions(params Button[] rightToLeft)
    {
        float rightInset = 24;
        foreach (Button button in rightToLeft)
        {
            if (button == null) continue;
            var rect = (RectTransform)button.transform;
            float width = Mathf.Max(80, rect.rect.width);
            rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
            rect.pivot = new Vector2(1, .5f);
            rect.sizeDelta = new Vector2(width, 38);
            rect.anchoredPosition = new Vector2(-rightInset, 0);
            rightInset += width + 12;
        }
    }

    public static bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;

        // 1. 鼠标正在UI上
        if (EventSystem.current.IsPointerOverGameObject())
            return true;

        // 2. 输入框正在聚焦打字（正确写法！不会报错）
        if (IsAnyInputFieldFocused())
            return true;

        return false;
    }

    /// <summary>
    /// 判断是否有任何输入框正在输入
    /// </summary>
    static bool IsAnyInputFieldFocused()
    {
        // 先获取当前选中的对象
        GameObject focused = EventSystem.current.currentSelectedGameObject;
        if (focused == null) return false;

        // 判断是否是 TMP 输入框 或 普通输入框
        return focused.GetComponent<TMP_InputField>() != null
            || focused.GetComponent<InputField>() != null;
    }
}

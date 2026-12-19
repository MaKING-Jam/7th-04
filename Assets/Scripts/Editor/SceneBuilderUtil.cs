using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>씬 자동 생성 메뉴들이 같이 쓰는 UI 도우미 (피그마 v2 색·1920×1080 기준)</summary>
public static class SceneBuilderUtil
{
    public static readonly Color Background = new Color(0.961f, 0.949f, 0.929f);
    public static readonly Color Ink = new Color(0.13f, 0.13f, 0.13f);
    public static readonly Color Muted = new Color(0.42f, 0.42f, 0.42f);
    public static readonly Color Orange = new Color(0.95f, 0.48f, 0.17f);
    public static readonly Color Green = new Color(0.18f, 0.6f, 0.33f);
    public static readonly Color Red = new Color(0.85f, 0.25f, 0.2f);
    public static readonly Color Placeholder = new Color(0.88f, 0.87f, 0.85f);
    public static readonly Color LightBlue = new Color(0.88f, 0.93f, 1f);
    public static readonly Color Blue = new Color(0.4f, 0.55f, 0.85f);

    /// <summary>저장 확인 → 덮어쓰기 확인 → 빈 씬 + 카메라 + 이벤트시스템 + 캔버스. 취소하면 null</summary>
    public static Transform BeginScene(string scenePath, string title, out Scene scene)
    {
        scene = default;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
        if (System.IO.File.Exists(scenePath)
            && !EditorUtility.DisplayDialog(title, $"{scenePath} 이(가) 이미 있습니다. 덮어쓸까요?", "덮어쓰기", "취소"))
        {
            return null;
        }

        scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Background;
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvasObject.transform;
    }

    public static void EndScene(Scene scene, string scenePath, GameObject select, string logMessage)
    {
        EditorSceneManager.SaveScene(scene, scenePath);
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == scenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        Selection.activeGameObject = select;
        Debug.Log(logMessage);
    }

    public static GameObject Panel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = color;
        return go;
    }

    /// <summary>색 상자 (outline을 주면 테두리)</summary>
    public static Image Box(Transform parent, string name, Vector2 position, Vector2 size, Color color, Color? outline = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.preserveAspect = false;
        if (outline.HasValue)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = outline.Value;
            o.effectDistance = new Vector2(3f, -3f);
        }
        return image;
    }

    public static TextMeshProUGUI MakeText(Transform parent, string name, string content, float fontSize, Vector2 position, Vector2 size,
        Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.richText = true;
        if (bold) text.fontStyle = FontStyles.Bold;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return text;
    }

    public static Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
        Color background, Color labelColor, Color? outline = null)
    {
        Image image = Box(parent, name, position, size, background, outline);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        MakeText(image.transform, "Label", label, 40f, Vector2.zero, size, labelColor, TextAlignmentOptions.Center, true);
        return button;
    }

    public static void Link(SerializedObject so, string path, Object value)
    {
        SerializedProperty property = so.FindProperty(path);
        if (property == null)
        {
            Debug.LogWarning($"[씬 생성] '{so.targetObject.GetType().Name}'에 '{path}' 필드가 없습니다.");
            return;
        }
        property.objectReferenceValue = value;
    }
}

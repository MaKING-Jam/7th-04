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

    /// <summary>디자인 에셋 폴더 (Assets/sprites/...)</summary>
    public const string SpriteFolder = "Assets/sprites/";

    /// <summary>
    /// 스프라이트 불러오기. 처음 가져온 이미지는 Sprite·밉맵 끔·무압축으로 바꿔 다시 가져온다 (도트 그림이 흐려지지 않게).
    /// 파일이 없으면 null을 돌려주고, 그 자리는 회색 자리표시로 남는다.
    /// </summary>
    public static Sprite LoadSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[씬 생성] {path} 이미지가 없어 자리표시로 둡니다.");
            return null;
        }
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
            || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>화면 전체 패널. 배경 이미지가 있으면 그걸 깔고, 없으면 단색</summary>
    public static GameObject Panel(Transform parent, string name, Color color, Sprite background)
    {
        GameObject go = Panel(parent, name, color);
        if (background != null)
        {
            var image = go.GetComponent<Image>();
            image.sprite = background;
            image.color = Color.white;
        }
        return go;
    }

    /// <summary>자리표시 상자에 실제 그림을 넣는다 (테두리와 "Placeholder" 글자는 지움). sprite가 null이면 그대로 둔다</summary>
    public static void ApplySprite(Image image, Sprite sprite, bool preserveAspect = true)
    {
        if (image == null || sprite == null) return;
        image.sprite = sprite;
        image.color = Color.white;
        image.preserveAspect = preserveAspect;
        var outline = image.GetComponent<Outline>();
        if (outline != null) Object.DestroyImmediate(outline);
        for (int i = image.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = image.transform.GetChild(i);
            if (child.name == "Placeholder") Object.DestroyImmediate(child.gameObject);
        }
    }

    /// <summary>배경 그림이 영역을 대신할 때 회색 상자를 투명하게 (위치·크기는 판정용으로 그대로 둠)</summary>
    public static void HideBox(Image image)
    {
        if (image == null) return;
        image.color = new Color(1f, 1f, 1f, 0f);
        var outline = image.GetComponent<Outline>();
        if (outline != null) Object.DestroyImmediate(outline);
    }

    public static readonly Color WoodInk = new Color(0.36f, 0.12f, 0.05f);    // 나무판 위 보조 글자
    public static readonly Color WoodAccent = new Color(0.72f, 0.12f, 0.08f); // 나무판 위 강조 글자 (주황 대신)

    /// <summary>
    /// 미니게임 나무판 배경 위로 글자 자리·색을 맞춘다.
    /// 배경 그림의 판 윗선이 화면 위에서 약 150px, 아랫선이 약 950px이라 제목·결과를 판 안쪽으로 옮기고,
    /// 주황·회색 글자는 나무색에 묻혀서 진한 갈색·빨강으로 바꾼다.
    /// </summary>
    public static void FitTextsOnWood(TMP_Text title, TMP_Text instruction, TMP_Text subText, TMP_Text result)
    {
        if (title != null) title.rectTransform.anchoredPosition = new Vector2(0f, 340f);
        if (instruction != null)
        {
            instruction.rectTransform.anchoredPosition = new Vector2(0f, 272f);
            instruction.color = WoodAccent;
        }
        if (subText != null) subText.color = WoodInk;
        if (result != null)
        {
            result.rectTransform.anchoredPosition = new Vector2(0f, -375f);
            result.color = WoodAccent;
        }
    }

    /// <summary>그림 버튼. 누르면 pressed 그림으로 바뀐다. 그림이 없으면 단색 버튼</summary>
    public static Button SpriteButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
        Sprite normal, Sprite pressed, Color fallbackBackground, Color labelColor, Color? fallbackOutline = null)
    {
        Button button = MakeButton(parent, name, label, position, size, fallbackBackground, labelColor, fallbackOutline);
        if (normal == null) return button;

        ApplySprite((Image)button.targetGraphic, normal, false);
        if (pressed != null)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = button.spriteState;
            state.pressedSprite = pressed;
            button.spriteState = state;
        }
        // 버튼 그림 아래쪽은 두께라서 글자를 윗면 가운데로 살짝 올린다
        var labelRect = (RectTransform)button.transform.Find("Label");
        if (labelRect != null) labelRect.anchoredPosition = new Vector2(0f, size.y * 0.07f);
        return button;
    }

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

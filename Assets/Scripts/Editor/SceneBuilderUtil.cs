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
    /// 제목은 화면 맨 위 가운데(판 바깥 어두운 테두리)로 올리고 흰 테두리를 입힌다.
    /// 배경 그림의 판 윗선이 화면 위에서 약 150px, 아랫선이 약 950px이라 안내·결과 글자는 판 안쪽에 두고,
    /// 주황·회색 글자는 나무색에 묻혀서 진한 갈색·빨강으로 바꾼다.
    /// </summary>
    public static void FitTextsOnWood(TMP_Text title, TMP_Text instruction, TMP_Text subText, TMP_Text result)
    {
        if (title != null)
        {
            title.rectTransform.anchoredPosition = new Vector2(0f, 470f);
            title.rectTransform.sizeDelta = new Vector2(800f, 90f); // 왼쪽 시간·점수 칸, 오른쪽 관객 팝업과 겹치지 않게
            title.fontSize = 60f;
            ApplyOutline(title, Color.white, 1f);
        }
        if (instruction != null)
        {
            instruction.rectTransform.anchoredPosition = new Vector2(0f, 320f);
            instruction.color = WoodAccent;
            ApplyOutline(instruction, Color.white, 1f); // 나무결 위에서도 읽히게 제목과 같은 흰 테두리
        }
        if (subText != null) subText.color = WoodInk;
        if (result != null)
        {
            result.rectTransform.anchoredPosition = new Vector2(0f, -375f);
            result.color = WoodAccent;
        }
    }

    /// <summary>
    /// 글자에 테두리를 입힌다. 폰트 옆에 "&lt;폰트&gt; - Outline.mat" 머티리얼을 만들어(있으면 재사용) 이 글자에만 쓴다.
    /// 머티리얼 파일로 저장해야 빌드에서도 테두리 셰이더가 빠지지 않는다.
    /// 굵은 글자는 Galmuri11-Bold 폰트 에셋이 따로 그리므로 굵은 폰트 에셋을 직접 쓰게 바꾼 뒤 입힌다.
    /// </summary>
    public static void ApplyOutline(TMP_Text text, Color color, float thickness)
    {
        TMP_FontAsset font = text.font != null ? text.font : TMP_Settings.defaultFontAsset;
        if (font == null || font.material == null) return;

        if ((text.fontStyle & FontStyles.Bold) != 0)
        {
            TMP_FontWeightPair[] weights = font.fontWeightTable;
            TMP_FontAsset bold = weights != null && weights.Length > 7 ? weights[7].regularTypeface : null;
            if (bold != null && bold.material != null)
            {
                font = bold;
                text.font = bold;
                text.fontStyle &= ~FontStyles.Bold;
            }
        }

        string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(font)).Replace('\\', '/');
        string path = $"{folder}/{font.name} - Outline.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(font.material);
            AssetDatabase.CreateAsset(material, path);
        }
        material.CopyPropertiesFromMaterial(font.material); // 폰트 아틀라스·SDF 값은 원본을 따라감
        // TMP의 Outline은 글자 안쪽까지 먹어서 갈무리처럼 획이 얇은 도트 글꼴은 글자가 뭉개진다.
        // 그래서 글자 바깥쪽에만 생기는 Underlay(그림자)를 위치 0으로 두고 부풀려 테두리로 쓴다.
        material.DisableKeyword(ShaderUtilities.Keyword_Outline);
        material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        material.SetColor(ShaderUtilities.ID_UnderlayColor, color);
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
        material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        material.SetFloat(ShaderUtilities.ID_UnderlayDilate, thickness);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();

        text.fontSharedMaterial = material;
    }

    /// <summary>
    /// 미니게임 가운데에 뜨는 성공/실패 배너를 만들고 미니게임의 resultBanner 필드에 연결한다 (꺼 둔 상태로 시작).
    /// 그림이 없으면 만들지 않는다.
    /// </summary>
    public static void MakeResultBanner(Transform parent, SerializedObject minigame)
    {
        Sprite success = LoadSprite(SpriteFolder + "minigame/banner_success.png");
        Sprite fail = LoadSprite(SpriteFolder + "minigame/banner_fail.png");
        if (success == null && fail == null) return;

        float aspect = success != null ? success.rect.width / success.rect.height : 5f;
        Image banner = Box(parent, "ResultBanner", new Vector2(0f, 15f), new Vector2(150f * aspect, 150f), Color.white);
        banner.sprite = success != null ? success : fail;
        banner.preserveAspect = true;
        banner.raycastTarget = false;
        banner.transform.SetAsLastSibling(); // 다른 UI 위에 보이게
        banner.gameObject.SetActive(false);

        Link(minigame, "resultBanner.image", banner);
        Link(minigame, "resultBanner.successSprite", success);
        Link(minigame, "resultBanner.failSprite", fail);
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

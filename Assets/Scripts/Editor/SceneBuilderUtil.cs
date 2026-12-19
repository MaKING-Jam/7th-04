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
    /// <summary>9칸 자르기(Sliced)용 테두리(왼쪽, 아래, 오른쪽, 위 px)를 지정해서 불러온다</summary>
    public static Sprite LoadSprite(string path, Vector4 border)
    {
        Sprite sprite = LoadSprite(path);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (sprite != null && importer != null && importer.spriteBorder != border)
        {
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        return sprite;
    }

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
        TMP_FontAsset font = text.font != null ? text.font : DefaultFont;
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
        // 흰 테두리는 "- Outline.mat", 다른 색은 색 이름을 붙여 따로 (같은 파일을 덮어써 다른 글자 테두리가 바뀌지 않게)
        string suffix = color == Color.white ? "" : " " + ColorUtility.ToHtmlStringRGB(color);
        string path = $"{folder}/{font.name} - Outline{suffix}.mat";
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

    public static readonly Color Cream = new Color(1f, 0.94f, 0.78f);

    /// <summary>
    /// 왼쪽 위 남은 시간 칸. 시계 그림(timer_pill.png)이 있으면 그림 오른쪽 칸에 "00:00"만 쓰고 compact = true,
    /// 없으면 예전처럼 흰 상자에 "남은 시간 00:00".
    /// </summary>
    public static TextMeshProUGUI MakeTimerPill(Transform parent, out bool compact) => MakeTimerPill(parent, out compact, new Vector2(-815f, 476f));

    public static TextMeshProUGUI MakeTimerPill(Transform parent, out bool compact, Vector2 position)
    {
        Sprite art = LoadSprite(SpriteFolder + "minigame/timer_pill.png");
        compact = art != null;
        if (!compact)
        {
            Image pill = Box(parent, "TimerPill", new Vector2(-789f, 480f), new Vector2(268f, 58f), Color.white, Orange);
            return MakeText(pill.transform, "TimerText", "남은 시간 00:00", 28f, Vector2.zero, new Vector2(260f, 50f), Orange, TextAlignmentOptions.Center, true);
        }

        var size = new Vector2(210f, 210f * art.rect.height / art.rect.width);
        Image image = Box(parent, "TimerPill", position, size, Color.white);
        image.sprite = art;
        image.preserveAspect = true;
        image.raycastTarget = false;
        // 그림 왼쪽은 시계, 오른쪽 빈 칸(폭의 약 40~94%)에 시간을 쓴다
        float left = size.x * 0.40f, right = size.x * 0.94f;
        return MakeText(image.transform, "TimerText", "00:00", 34f, new Vector2((left + right) / 2f - size.x / 2f, 0f),
            new Vector2(right - left, size.y * 0.7f), Cream, TextAlignmentOptions.Center, true);
    }

    /// <summary>
    /// 10칸 게이지 (뒤판 + 채움 + 칸 테두리). 채움 Image(Filled, 왼쪽부터)를 돌려준다. 그림이 없으면 null.
    /// 테두리 그림(gauge_frame.png, 530×90) 안쪽 칸 영역은 x 33~497, y 26~57 (위에서부터) 기준.
    /// </summary>
    public static Image MakeSegmentGauge(Transform parent, string name, Vector2 position, float width)
    {
        Sprite frame = LoadSprite(SpriteFolder + "minigame/gauge_frame.png");
        Sprite back = LoadSprite(SpriteFolder + "minigame/gauge_back.png");
        Sprite fill = LoadSprite(SpriteFolder + "minigame/gauge_fill.png");
        if (frame == null || fill == null) return null;

        float s = width / frame.rect.width;
        var size = new Vector2(width, frame.rect.height * s);
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        var rootRect = (RectTransform)root.transform;
        rootRect.sizeDelta = size;
        rootRect.anchoredPosition = position;

        var innerSize = new Vector2((497f - 33f + 3f) * s, (57f - 26f + 3f) * s); // 테두리 밑으로 살짝 들어가게 +3
        var innerCenter = new Vector2((33f + 497f) / 2f * s - size.x / 2f, size.y / 2f - (26f + 57f) / 2f * s);

        Image backImage = Box(root.transform, "Back", innerCenter, innerSize, back != null ? Color.white : new Color(0.27f, 0.02f, 0.1f));
        backImage.sprite = back;
        Image fillImage = Box(root.transform, "Fill", innerCenter, innerSize, Color.white);
        fillImage.sprite = fill;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;
        Image frameImage = Box(root.transform, "Frame", Vector2.zero, size, Color.white);
        frameImage.sprite = frame;
        foreach (Image image in new[] { backImage, fillImage, frameImage }) image.raycastTarget = false;
        return fillImage;
    }

    /// <summary>9칸 자르기 그림 상자 (sprite가 없으면 단색 상자)</summary>
    public static Image SlicedBox(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite, Color fallback)
    {
        Image image = Box(parent, name, position, size, sprite != null ? Color.white : fallback);
        image.sprite = sprite;
        if (sprite != null) image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>그림 상자 (원래 비율·크기 그대로, size를 주면 그 크기)</summary>
    public static Image SpriteBox(Transform parent, string name, Vector2 position, Sprite sprite, Vector2? size = null)
    {
        Vector2 s = size ?? (sprite != null ? sprite.rect.size : new Vector2(100f, 100f));
        Image image = Box(parent, name, position, s, sprite != null ? Color.white : Placeholder);
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>
    /// 우측 상단 관객 반응 팝업 (환호/야유 그림 + 점수). 그림이 없으면 예전처럼 초록/빨강 상자 + 문구.
    /// performance에는 퍼포먼스 점수 글자를 넘긴다 (팝업이 뜰 때 같이 갱신).
    /// </summary>
    public static AudiencePopup MakeAudiencePopup(Transform parent, TMP_Text performance)
    {
        Sprite cheer = LoadSprite(SpriteFolder + "minigame/audience_cheer.png");
        Sprite boo = LoadSprite(SpriteFolder + "minigame/audience_boo.png");
        bool art = cheer != null && boo != null;

        Image box = art
            ? Box(parent, "AudiencePopupBox", new Vector2(720f, 395f), new Vector2(440f, 220f), Color.white)
            : Box(parent, "AudiencePopupBox", new Vector2(700f, 470f), new Vector2(420f, 70f), Green);
        box.raycastTarget = false;
        if (art)
        {
            box.sprite = cheer;
            box.preserveAspect = true;
        }
        // 그림이면 점수만 크게 (왼쪽 아래 뾰족한 말풍선 자리), 아니면 상자 가운데 문구
        TextMeshProUGUI message = art
            ? MakeText(box.transform, "Message", "", 56f, new Vector2(-150f, -62f), new Vector2(170f, 80f), Color.white, TextAlignmentOptions.Center, true)
            : MakeText(box.transform, "Message", "", 30f, Vector2.zero, new Vector2(400f, 60f), Color.white, TextAlignmentOptions.Center, true);
        if (art) ApplyOutline(message, new Color(0.25f, 0.05f, 0.05f), 1f);
        box.transform.SetAsLastSibling();

        var popupObject = new GameObject("AudiencePopup");
        var popup = popupObject.AddComponent<AudiencePopup>();
        var so = new SerializedObject(popup);
        Link(so, "popupRoot", box.gameObject);
        Link(so, "background", box);
        Link(so, "messageText", message);
        Link(so, "performanceText", performance);
        Link(so, "applauseSprite", cheer);
        Link(so, "booSprite", boo);
        so.ApplyModifiedPropertiesWithoutUndo();
        return popup;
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

    /// <summary>
    /// 씬에 넣는 글자의 기본 폰트 (갈무리). TMP 기본 폰트 설정에 기대지 않고 파일에서 직접 불러온다 —
    /// 폰트 파일이 한 번 깨졌다 고쳐지면 에디터가 기본 폰트 설정을 잃어 LiberationSans(한글 없음)로 만들어지는 일을 막는다.
    /// </summary>
    public static TMP_FontAsset DefaultFont
    {
        get
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Galmuri/Galmuri11 SDF.asset");
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }
    }

    public static TextMeshProUGUI MakeText(Transform parent, string name, string content, float fontSize, Vector2 position, Vector2 size,
        Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = DefaultFont;
        if (font != null) text.font = font;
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

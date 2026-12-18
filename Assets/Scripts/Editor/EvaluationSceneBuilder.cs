using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 메뉴 [Tools > 요리왕 > 평가 화면 씬 만들기]
/// 1920×1080 평가 화면 씬을 자동으로 만들고 EvaluationManager에 UI를 연결한다.
/// 만든 뒤에는 이미지·폰트·사운드만 갈아 끼우면 된다.
/// </summary>
public static class EvaluationSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/EvaluationScene.unity";

    private static readonly Color PanelColor = new Color(0.13f, 0.11f, 0.16f, 1f);
    private static readonly Color ButtonColor = new Color(0.96f, 0.78f, 0.33f, 1f);
    private static readonly Color DarkText = new Color(0.15f, 0.1f, 0.08f, 1f);

    [MenuItem("Tools/요리왕/평가 화면 씬 만들기")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (System.IO.File.Exists(ScenePath)
            && !EditorUtility.DisplayDialog("평가 화면", $"{ScenePath} 이(가) 이미 있습니다. 덮어쓸까요?", "덮어쓰기", "취소"))
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 카메라
        var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = PanelColor;
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        // 이벤트 시스템 (구 Input Manager)
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // 캔버스 1920×1080
        var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasObject.transform;

        // 1) 심사 컷씬
        GameObject cutscene = Panel(root, "CutscenePanel");
        Image judge = MakeImage(cutscene.transform, "Judge", new Vector2(0f, 80f), new Vector2(420f, 420f));
        TextMeshProUGUI judgeLine = MakeText(cutscene.transform, "JudgeLine", "어디 한번 맛을 볼까...", 56f,
            new Vector2(0f, -260f), new Vector2(1600f, 120f));

        // 2) 평가 결과
        GameObject result = Panel(root, "ResultPanel");
        MakeText(result.transform, "Title", "평가 결과", 84f, new Vector2(0f, 430f), new Vector2(1200f, 120f));
        TextMeshProUGUI dish = MakeText(result.transform, "DishText", "", 48f, new Vector2(0f, 320f), new Vector2(1600f, 80f));
        TextMeshProUGUI recipe = MakeText(result.transform, "RecipeScoreText", "", 44f, new Vector2(0f, 220f), new Vector2(1400f, 70f));
        TextMeshProUGUI hidden = MakeText(result.transform, "HiddenBonusText", "", 44f, new Vector2(0f, 145f), new Vector2(1400f, 70f));
        TextMeshProUGUI performance = MakeText(result.transform, "PerformanceText", "", 44f, new Vector2(0f, 70f), new Vector2(1400f, 70f));
        TextMeshProUGUI time = MakeText(result.transform, "TimeBonusText", "", 44f, new Vector2(0f, -5f), new Vector2(1400f, 70f));
        TextMeshProUGUI total = MakeText(result.transform, "TotalText", "", 64f, new Vector2(0f, -100f), new Vector2(1400f, 90f));
        TextMeshProUGUI rival = MakeText(result.transform, "RivalText", "", 44f, new Vector2(0f, -190f), new Vector2(1400f, 70f));
        TextMeshProUGUI verdict = MakeText(result.transform, "ResultText", "", 96f, new Vector2(0f, -300f), new Vector2(1200f, 130f));
        verdict.color = ButtonColor;

        GameObject applause = MakeText(result.transform, "ApplauseEffect", "짝짝짝!", 60f, new Vector2(-700f, -300f), new Vector2(400f, 100f)).gameObject;
        GameObject boo = MakeText(result.transform, "BooEffect", "우우~", 60f, new Vector2(700f, -300f), new Vector2(400f, 100f)).gameObject;

        Button retry = MakeButton(result.transform, "RetryButton", "다시하기", new Vector2(-260f, -440f));
        Button exit = MakeButton(result.transform, "ExitButton", "나가기", new Vector2(260f, -440f));

        // 매니저 연결
        var managerObject = new GameObject("EvaluationManager");
        var manager = managerObject.AddComponent<EvaluationManager>();
        var audio = managerObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        var so = new SerializedObject(manager);
        Link(so, "cutscenePanel", cutscene);
        Link(so, "judgeImage", judge);
        Link(so, "judgeLineText", judgeLine);
        Link(so, "resultPanel", result);
        Link(so, "dishText", dish);
        Link(so, "recipeScoreText", recipe);
        Link(so, "hiddenBonusText", hidden);
        Link(so, "performanceText", performance);
        Link(so, "timeBonusText", time);
        Link(so, "totalText", total);
        Link(so, "rivalText", rival);
        Link(so, "resultText", verdict);
        Link(so, "audioSource", audio);
        Link(so, "applauseEffect", applause);
        Link(so, "booEffect", boo);
        Link(so, "retryButton", retry);
        Link(so, "exitButton", exit);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        Selection.activeGameObject = managerObject;
        Debug.Log($"[평가 화면] {ScenePath} 생성 완료. 재생하면 샘플 데이터로 연출을 확인할 수 있습니다.");
    }

    private static GameObject Panel(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = PanelColor;
        return go;
    }

    private static Image MakeImage(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        var image = go.GetComponent<Image>();
        image.preserveAspect = true;
        return image;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, string content, float fontSize, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return text;
    }

    private static Button MakeButton(Transform parent, string name, string label, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(380f, 110f);
        rt.anchoredPosition = position;

        var image = go.GetComponent<Image>();
        image.color = ButtonColor;
        var button = go.GetComponent<Button>();
        button.targetGraphic = image;

        TextMeshProUGUI text = MakeText(go.transform, "Label", label, 48f, Vector2.zero, rt.sizeDelta);
        text.color = DarkText;
        return button;
    }

    private static void Link(SerializedObject so, string field, Object value)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property == null)
        {
            Debug.LogWarning($"[평가 화면] EvaluationManager에 '{field}' 필드가 없습니다.");
            return;
        }
        property.objectReferenceValue = value;
    }

    private static void AddToBuildSettings(string path)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

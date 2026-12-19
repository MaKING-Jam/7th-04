using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SceneBuilderUtil;

/// <summary>
/// 메뉴 [Tools > 요리왕 > 삶기 미니게임 씬 만들기]
/// 피그마 v2 "03-4 미니게임 - 삶기·찌기" 배치대로 씬을 만들고 BoilMinigame에 연결한다.
/// </summary>
public static class BoilMinigameSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/" + GameScenes.BoilMinigame + ".unity";
    private const string Art = SpriteFolder + "minigame/";

    [MenuItem("Tools/요리왕/삶기 미니게임 씬 만들기")]
    public static void Build()
    {
        Sprite background = LoadSprite(SpriteFolder + "minigame/boil_background.png"); // 없으면 단색 배경
        // 냄비 그림 (재료별 보글보글 2장 + 넘침)
        Sprite[] pasta = { LoadSprite(Art + "pot_pasta_1.png"), LoadSprite(Art + "pot_pasta_2.png"), LoadSprite(Art + "pot_pasta_overflow.png") };
        Sprite[] rice = { LoadSprite(Art + "pot_rice_1.png"), LoadSprite(Art + "pot_rice_2.png"), LoadSprite(Art + "pot_rice_overflow.png") };
        Transform root = BeginScene(ScenePath, "삶기 미니게임", out Scene scene);
        if (root == null) return;

        GameObject panel = Panel(root, "BoilPanel", Background, background);
        Transform p = panel.transform;

        // 상단 정보
        TextMeshProUGUI timer = MakeTimerPill(p, out bool compactTimer);
        Image perfPill = Box(p, "PerformancePill", new Vector2(-497f, 480f), new Vector2(278f, 58f), Color.white, Ink);
        TextMeshProUGUI performance = MakeText(perfPill.transform, "PerformanceText", "퍼포먼스 점수 0", 28f, Vector2.zero, new Vector2(270f, 50f), Ink, TextAlignmentOptions.Center, true);

        TextMeshProUGUI title = MakeText(p, "Title", "재료 삶기", 56f, new Vector2(0f, 396f), new Vector2(1200f, 90f), Ink, TextAlignmentOptions.Center, true);
        TextMeshProUGUI instruction = MakeText(p, "Instruction", "떨어지지 말고 올라가세요!  [ A / D ]", 36f, new Vector2(0f, 317f), new Vector2(1200f, 60f), Orange, TextAlignmentOptions.Center, true);

        // 미니게임 영역
        Image area = Box(p, "GameArea", new Vector2(0f, 15f), new Vector2(1198f, 476f), Placeholder, Muted);
        if (background != null) HideBox(area); // 배경 그림의 나무판/도마가 영역 역할 (위치·크기는 판정용으로 유지)
        Transform a = area.transform;
        Image pot = Box(a, "Pot", new Vector2(-255f, 0f), new Vector2(446f, 296f), Color.white, Muted);
        MakeText(pot.transform, "Placeholder", "냄비", 30f, Vector2.zero, new Vector2(420f, 60f), Muted);
        if (pasta[0] != null)
        {
            ApplySprite(pot, pasta[0]);
            pot.rectTransform.sizeDelta = new Vector2(690f, 458f); // 그림 비율 그대로 약 1.55배 (나무판 영역 높이 476 안)
            pot.rectTransform.anchoredPosition = new Vector2(-235f, 0f); // 커진 만큼 온도 막대와 안 겹치게
            pot.raycastTarget = false;
        }

        Image bar = Box(a, "TemperatureBar", new Vector2(192f, 0f), new Vector2(81f, 401f), Color.white, Ink);
        Image zone = Box(bar.transform, "Zone", Vector2.zero, new Vector2(70f, 100f), new Color(0.45f, 0.78f, 0.55f));
        Image marker = Box(bar.transform, "Marker", Vector2.zero, new Vector2(108f, 10f), Orange);
        // 조작이 상하라서 키 안내를 막대 위·아래 라벨에 붙인다 (D = 높음, A = 낮음)
        string key = ColorUtility.ToHtmlStringRGB(background != null ? WoodAccent : Orange);
        MakeText(a, "High", $"높음 <color=#{key}>(D·↑)</color>", 28f, new Vector2(348f, 180f), new Vector2(200f, 44f), Ink, TextAlignmentOptions.Left, true);
        MakeText(a, "Low", $"낮음 <color=#{key}>(A·↓)</color>", 28f, new Vector2(348f, -180f), new Vector2(200f, 44f), Ink, TextAlignmentOptions.Left, true);

        // 진행 상황
        TextMeshProUGUI progress = MakeText(p, "ProgressText", "", 34f, new Vector2(-300f, -276f), new Vector2(600f, 50f), Ink, TextAlignmentOptions.Left, true);
        TextMeshProUGUI outTime = MakeText(p, "OutTimeText", "", 22f, new Vector2(-300f, -317f), new Vector2(600f, 36f), Muted, TextAlignmentOptions.Left);
        TextMeshProUGUI result = MakeText(p, "ResultText", "", 56f, new Vector2(0f, -420f), new Vector2(1200f, 90f), Orange, TextAlignmentOptions.Center, true);

        if (background != null) FitTextsOnWood(title, instruction, outTime, result);
        // 본 게임 화면에선 빼는 보조 글자 (구간 유지 진행 글자는 다른 진행 표시가 없어서 남김)
        outTime.gameObject.SetActive(false);

        // 관객 반응 팝업 (우측 상단)
        Image popup = Box(p, "AudiencePopupBox", new Vector2(700f, 470f), new Vector2(420f, 70f), Green);
        TextMeshProUGUI popupText = MakeText(popup.transform, "Message", "", 30f, Vector2.zero, new Vector2(400f, 60f), Color.white, TextAlignmentOptions.Center, true);
        var popupObject = new GameObject("AudiencePopup");
        var audiencePopup = popupObject.AddComponent<AudiencePopup>();
        var popupSo = new SerializedObject(audiencePopup);
        Link(popupSo, "popupRoot", popup.gameObject);
        Link(popupSo, "background", popup);
        Link(popupSo, "messageText", popupText);
        Link(popupSo, "performanceText", performance);
        popupSo.ApplyModifiedPropertiesWithoutUndo();

        // 미니게임 연결
        var gameObject = new GameObject("BoilMinigame");
        var minigame = gameObject.AddComponent<BoilMinigame>();
        var so = new SerializedObject(minigame);
        Link(so, "temperatureBar", bar.rectTransform);
        Link(so, "zone", zone.rectTransform);
        Link(so, "zoneImage", zone);
        Link(so, "marker", marker.rectTransform);
        Link(so, "pot", pot.rectTransform);
        Link(so, "potImage", pot);
        // 구간 유지 10초 = 게이지 10칸 (냄비 아래). 게이지가 생기면 "구간 유지 n / 10초" 글자는 숨긴다
        Image holdGauge = MakeSegmentGauge(p, "HoldGauge", new Vector2(-235f, -280f), 470f);
        if (holdGauge != null)
        {
            Link(so, "holdGaugeFill", holdGauge);
            progress.gameObject.SetActive(false);
        }
        SerializedProperty looks = so.FindProperty("potLooks");
        looks.arraySize = 0;
        AddPotLook(looks, Ingredient.SpaghettiNoodle, pasta);
        AddPotLook(looks, Ingredient.Rice, rice);
        MakeResultBanner(p, so);
        Link(so, "titleText", title);
        Link(so, "instructionText", instruction);
        Link(so, "progressText", progress);
        Link(so, "outTimeText", outTime);
        Link(so, "timerText", timer);
        if (compactTimer) so.FindProperty("timerFormat").stringValue = "{0:00}:{1:00}"; // 시계 그림이 있어서 숫자만
        Link(so, "resultText", result);
        Link(so, "audiencePopup", audiencePopup);
        so.ApplyModifiedPropertiesWithoutUndo();

        EndScene(scene, ScenePath, gameObject,
            $"[삶기 미니게임] {ScenePath} 생성 완료. 재생 후 A/D로 온도를 조절해 보세요.");
    }

    /// <summary>potLooks 배열에 재료 하나 추가 (frames = 보글보글1, 보글보글2, 넘침). 그림이 없으면 건너뜀</summary>
    private static void AddPotLook(SerializedProperty looks, Ingredient ingredient, Sprite[] frames)
    {
        if (frames[0] == null) return;
        looks.arraySize++;
        SerializedProperty look = looks.GetArrayElementAtIndex(looks.arraySize - 1);
        look.FindPropertyRelative("ingredient").intValue = (int)ingredient;
        SerializedProperty boil = look.FindPropertyRelative("boilFrames");
        boil.arraySize = frames[1] != null ? 2 : 1;
        boil.GetArrayElementAtIndex(0).objectReferenceValue = frames[0];
        if (frames[1] != null) boil.GetArrayElementAtIndex(1).objectReferenceValue = frames[1];
        look.FindPropertyRelative("overflow").objectReferenceValue = frames[2];
    }
}

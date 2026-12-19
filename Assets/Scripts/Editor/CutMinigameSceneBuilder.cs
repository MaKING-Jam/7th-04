using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SceneBuilderUtil;

/// <summary>
/// 메뉴 [Tools > 요리왕 > 자르기 미니게임 씬 만들기]
/// 피그마 v2 "03-1 미니게임 - 자르기·다지기" 배치대로 씬을 만들고 CutMinigame에 연결한다.
/// </summary>
public static class CutMinigameSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/" + GameScenes.CutMinigame + ".unity";
    private const float GuideHeight = 360f;

    [MenuItem("Tools/요리왕/자르기 미니게임 씬 만들기")]
    public static void Build()
    {
        Sprite background = LoadSprite(SpriteFolder + "minigame/cut_background.png"); // 없으면 단색 배경
        Transform root = BeginScene(ScenePath, "자르기 미니게임", out Scene scene);
        if (root == null) return;

        GameObject panel = Panel(root, "CutPanel", Background, background);
        Transform p = panel.transform;

        // 상단 정보
        Image timerPill = Box(p, "TimerPill", new Vector2(-789f, 480f), new Vector2(268f, 58f), Color.white, Orange);
        TextMeshProUGUI timer = MakeText(timerPill.transform, "TimerText", "남은 시간 00:00", 28f, Vector2.zero, new Vector2(260f, 50f), Orange, TextAlignmentOptions.Center, true);
        Image perfPill = Box(p, "PerformancePill", new Vector2(-497f, 480f), new Vector2(278f, 58f), Color.white, Ink);
        TextMeshProUGUI performance = MakeText(perfPill.transform, "PerformanceText", "퍼포먼스 점수 0", 28f, Vector2.zero, new Vector2(270f, 50f), Ink, TextAlignmentOptions.Center, true);

        TextMeshProUGUI title = MakeText(p, "Title", "토마토 자르기", 56f, new Vector2(0f, 396f), new Vector2(1200f, 90f), Ink, TextAlignmentOptions.Center, true);
        TextMeshProUGUI instruction = MakeText(p, "Instruction", "크기에 맞춰 자르세요!  [ 마우스 드래그 ]", 36f, new Vector2(0f, 317f), new Vector2(1200f, 60f), Orange, TextAlignmentOptions.Center, true);

        // 도마 (미니게임 영역)
        Image board = Box(p, "Board", new Vector2(0f, 15f), new Vector2(1198f, 476f), Placeholder, Muted);
        if (background != null) HideBox(board); // 배경 그림의 나무판/도마가 영역 역할 (위치·크기는 판정용으로 유지)
        Transform b = board.transform;
        TextMeshProUGUI boardLabel = MakeText(b, "BoardLabel", "도마 위 재료 · 점선 = 잘라야 할 위치", 22f, new Vector2(-380f, 210f), new Vector2(420f, 36f), Muted, TextAlignmentOptions.Left);
        if (background != null) boardLabel.gameObject.SetActive(false); // 피그마 설명용 글자라 실제 화면에선 숨김

        Image ingredient = Box(b, "Ingredient", new Vector2(0f, -1f), new Vector2(540f, 300f), Color.white);
        ingredient.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        ingredient.raycastTarget = false;

        // 점선 견본: 짧은 선 12개를 세로로 늘어놓은 것 (꺼 둠, 실행 시 개수만큼 복사)
        var guide = new GameObject("GuideTemplate", typeof(RectTransform));
        guide.transform.SetParent(b, false);
        var guideRect = (RectTransform)guide.transform;
        guideRect.sizeDelta = new Vector2(8f, GuideHeight);
        for (int i = 0; i < 12; i++)
        {
            Image dash = Box(guide.transform, $"Dash {i + 1}", new Vector2(0f, GuideHeight / 2f - 9f - i * 30f), new Vector2(5f, 18f), Ink);
            dash.raycastTarget = false;
        }
        guide.SetActive(false);

        Image trail = Box(b, "Trail", Vector2.zero, new Vector2(8f, 10f), Orange);
        trail.raycastTarget = false;
        trail.gameObject.SetActive(false);

        // 진행 상황
        TextMeshProUGUI progress = MakeText(p, "ProgressText", "", 34f, new Vector2(-300f, -276f), new Vector2(600f, 50f), Ink, TextAlignmentOptions.Left, true);
        TextMeshProUGUI mistakes = MakeText(p, "MistakeText", "", 22f, new Vector2(-300f, -317f), new Vector2(600f, 36f), Muted, TextAlignmentOptions.Left);
        TextMeshProUGUI result = MakeText(p, "ResultText", "", 48f, new Vector2(0f, -420f), new Vector2(1200f, 80f), Orange, TextAlignmentOptions.Center, true);

        if (background != null) FitTextsOnWood(title, instruction, mistakes, result);
        // 본 게임 화면에선 빼는 보조 글자 (점선이 초록으로 바뀌는 걸로 진행이 보임). 다시 보이게 하려면 오브젝트를 켜면 됨
        progress.gameObject.SetActive(false);
        mistakes.gameObject.SetActive(false);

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
        var managerObject = new GameObject("CutMinigame");
        var minigame = managerObject.AddComponent<CutMinigame>();
        var so = new SerializedObject(minigame);
        Link(so, "board", board.rectTransform);
        Link(so, "ingredientRect", ingredient.rectTransform);
        Link(so, "ingredientImage", ingredient);
        Link(so, "guideTemplate", guideRect);
        Link(so, "trail", trail.rectTransform);
        Link(so, "trailImage", trail);
        Link(so, "titleText", title);
        Link(so, "instructionText", instruction);
        Link(so, "progressText", progress);
        Link(so, "mistakeText", mistakes);
        Link(so, "timerText", timer);
        Link(so, "resultText", result);
        Link(so, "audiencePopup", audiencePopup);
        MakeResultBanner(p, so);
        if (background != null) so.FindProperty("trailColor").colorValue = Color.white; // 주황 칼 자국은 나무 도마에 묻혀서 흰색으로
        so.ApplyModifiedPropertiesWithoutUndo();

        EndScene(scene, ScenePath, managerObject,
            $"[자르기 미니게임] {ScenePath} 생성 완료. 재생 후 마우스로 점선을 따라 위아래로 드래그해 보세요.");
    }
}

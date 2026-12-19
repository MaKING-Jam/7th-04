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
    private const string Art = SpriteFolder + "minigame/";
    private const string CutArt = Art + "cut/";

    /// <summary>
    /// 재료 그림(704×704)과 그 안에서 재료가 실제로 그려진 영역(px, 위에서부터 x0, y0, x1, y1).
    /// 그림이 바뀌면 이 영역도 같이 고친다 (점선 길이·위치와 판정이 여기에 맞춰짐).
    /// </summary>
    private static readonly (Ingredient ingredient, string file, int x0, int y0, int x1, int y1)[] Looks =
    {
        (Ingredient.Tomato, "ingredient_tomato.png", 16, 16, 688, 688),
        (Ingredient.Lettuce, "ingredient_lettuce.png", 16, 36, 688, 668),
        (Ingredient.Fish, "ingredient_fish.png", 160, 16, 544, 688),
        (Ingredient.Shrimp, "ingredient_shrimp.png", 199, 16, 504, 688),
        (Ingredient.Egg, "ingredient_egg.png", 73, 16, 630, 688),
    };
    private const float LookCanvas = 704f;

    [MenuItem("Tools/요리왕/자르기 미니게임 씬 만들기")]
    public static void Build()
    {
        Sprite background = LoadSprite(Art + "cut_background.png"); // 없으면 단색 배경
        Sprite label = LoadSprite(Art + "heat/label.png", new Vector4(22f, 22f, 22f, 22f)); // 삶기와 같은 라벨 칸
        Sprite knifeArt = LoadSprite(CutArt + "knife.png");
        var lookSprites = new Sprite[Looks.Length];
        for (int i = 0; i < Looks.Length; i++) lookSprites[i] = LoadSprite(CutArt + Looks[i].file);

        Transform root = BeginScene(ScenePath, "자르기 미니게임", out Scene scene);
        if (root == null) return;

        GameObject panel = Panel(root, "CutPanel", Background, background);
        Transform p = panel.transform;

        // ── 상단 줄: 제목 라벨 · 남은 시간 · 퍼포먼스 점수 (삶기와 같은 자리) ──
        Image titlePill = SlicedBox(p, "TitlePill", new Vector2(-765f, 476f), new Vector2(300f, 78f), label, Ink);
        TextMeshProUGUI title = MakeText(titlePill.transform, "Title", "재료 자르기", 34f, Vector2.zero, new Vector2(270f, 60f), Cream, TextAlignmentOptions.Center, true);
        title.enableAutoSizing = true; // "새우 머리·꼬리 자르기"처럼 길면 글자를 줄여 칸 안에
        title.fontSizeMin = 20f;
        title.fontSizeMax = 34f;
        TextMeshProUGUI timer = MakeTimerPill(p, out bool compactTimer, new Vector2(-497f, 476f));
        Image perfPill = SlicedBox(p, "PerformancePill", new Vector2(-222f, 476f), new Vector2(280f, 78f), label, Color.white);
        TextMeshProUGUI performance = MakeText(perfPill.transform, "PerformanceText", "퍼포먼스 점수 0", 26f, Vector2.zero, new Vector2(250f, 60f), label != null ? Cream : Ink, TextAlignmentOptions.Center, true);

        // 안내 문구: 시안에는 없어서 숨김 (칼 그림 + 점선으로 할 일이 보임). 켜면 위쪽 가운데에 나옴
        TextMeshProUGUI instruction = MakeText(p, "Instruction", "점선을 따라 좌우로 잘라요!", 36f, new Vector2(0f, 380f), new Vector2(1200f, 60f), WoodAccent, TextAlignmentOptions.Center, true);
        instruction.gameObject.SetActive(false);

        // ── 도마 (마우스로 자르는 영역 = 배경 그림의 도마 전체) ──
        Image board = Box(p, "Board", new Vector2(0f, -40f), new Vector2(1600f, 860f), Placeholder, Muted);
        if (background != null) HideBox(board); // 위치·크기는 판정용으로 유지
        Transform b = board.transform;

        // 재료: 도마 가운데에 크게 (같은 크기 그림을 재료마다 바꿔 끼움)
        Image ingredient = Box(b, "Ingredient", new Vector2(0f, 0f), new Vector2(680f, 680f), Color.white);
        ingredient.sprite = lookSprites[0] != null ? lookSprites[0] : AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        ingredient.preserveAspect = true;
        ingredient.raycastTarget = false;

        // 점선의 짧은 선 하나 (꺼 둠). 실행 시 재료 너비만큼 이어 붙여 가로 점선을 만든다 — 시안처럼 크림색 + 진한 테두리
        Image dash = Box(b, "GuideTemplate", Vector2.zero, new Vector2(34f, 12f), Cream, new Color(0.25f, 0.05f, 0.05f));
        dash.raycastTarget = false;
        dash.gameObject.SetActive(false);

        Image trail = Box(b, "Trail", Vector2.zero, new Vector2(8f, 10f), Color.white);
        trail.raycastTarget = false;
        trail.gameObject.SetActive(false);

        // 자른 자리에 떠오르는 점수 글자 견본 (시안의 +2)
        TextMeshProUGUI scorePop = MakeText(b, "ScorePopTemplate", "+3", 64f, Vector2.zero, new Vector2(200f, 90f), new Color(1f, 0.82f, 0.2f), TextAlignmentOptions.Center, true);
        ApplyOutline(scorePop, new Color(0.25f, 0.05f, 0.05f), 1f);
        scorePop.gameObject.SetActive(false);

        // 마우스를 따라다니는 칼 (피벗 = 오른쪽 위 칼끝)
        Image knife = SpriteBox(b, "Knife", Vector2.zero, knifeArt, new Vector2(340f, 240f));
        knife.rectTransform.pivot = new Vector2(0.97f, 0.96f);
        knife.preserveAspect = true;
        knife.gameObject.SetActive(false);

        // 진행 상황 (보조 글자는 숨김, 켜면 다시 보임)
        TextMeshProUGUI progress = MakeText(p, "ProgressText", "", 34f, new Vector2(-300f, -440f), new Vector2(600f, 50f), Ink, TextAlignmentOptions.Left, true);
        TextMeshProUGUI mistakes = MakeText(p, "MistakeText", "", 22f, new Vector2(-300f, -480f), new Vector2(600f, 36f), WoodInk, TextAlignmentOptions.Left);
        progress.gameObject.SetActive(false);
        mistakes.gameObject.SetActive(false);
        // 결과·힌트 글자: 재료 아래 도마 위
        TextMeshProUGUI result = MakeText(p, "ResultText", "", 48f, new Vector2(0f, -425f), new Vector2(1200f, 80f), WoodAccent, TextAlignmentOptions.Center, true);
        ApplyOutline(result, Color.white, 1f);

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
        Link(so, "guideTemplate", dash.rectTransform);
        Link(so, "knife", knife.rectTransform);
        Link(so, "scorePopTemplate", scorePop);
        so.FindProperty("guideColor").colorValue = Cream;
        so.FindProperty("cutColor").colorValue = new Color(0.45f, 0.9f, 0.35f);
        SerializedProperty looks = so.FindProperty("ingredientLooks");
        looks.arraySize = 0;
        for (int i = 0; i < Looks.Length; i++)
        {
            if (lookSprites[i] == null) continue;
            var (ing, _, x0, y0, x1, y1) = Looks[i];
            looks.arraySize++;
            SerializedProperty look = looks.GetArrayElementAtIndex(looks.arraySize - 1);
            look.FindPropertyRelative("ingredient").intValue = (int)ing;
            look.FindPropertyRelative("sprite").objectReferenceValue = lookSprites[i];
            // px(위에서부터) → 0~1(왼쪽 아래 기준)
            look.FindPropertyRelative("body").rectValue = new Rect(x0 / LookCanvas, 1f - y1 / LookCanvas, (x1 - x0) / LookCanvas, (y1 - y0) / LookCanvas);
        }
        Link(so, "trail", trail.rectTransform);
        Link(so, "trailImage", trail);
        Link(so, "titleText", title);
        Link(so, "instructionText", instruction);
        Link(so, "progressText", progress);
        Link(so, "mistakeText", mistakes);
        Link(so, "timerText", timer);
        if (compactTimer) so.FindProperty("timerFormat").stringValue = "{0:00}:{1:00}"; // 시계 그림이 있어서 숫자만
        Link(so, "resultText", result);
        Link(so, "audiencePopup", audiencePopup);
        MakeResultBanner(p, so);
        if (background != null) so.FindProperty("trailColor").colorValue = Color.white; // 주황 칼 자국은 나무 도마에 묻혀서 흰색으로
        so.ApplyModifiedPropertiesWithoutUndo();

        EndScene(scene, ScenePath, managerObject,
            $"[자르기 미니게임] {ScenePath} 생성 완료. 재생 후 마우스로 점선을 따라 좌우로 드래그해 보세요.");
    }
}

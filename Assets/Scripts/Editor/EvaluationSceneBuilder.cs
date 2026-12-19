using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SceneBuilderUtil;

/// <summary>
/// 메뉴 [Tools > 요리왕 > 평가 화면 씬 만들기]
/// 피그마 v2 "04-0 심사 컷씬" + "04 평가 화면" 배치대로 씬을 만들고 EvaluationManager에 연결한다.
/// 만든 뒤에는 심사위원·요리 스프라이트, 폰트, 사운드만 갈아 끼우면 된다.
/// </summary>
public static class EvaluationSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/" + GameScenes.Evaluation + ".unity";
    private const string Art = SpriteFolder + "evaluation/";
    private static readonly Color LightText = new Color(0.92f, 0.88f, 0.9f);

    [MenuItem("Tools/요리왕/평가 화면 씬 만들기")]
    public static void Build()
    {
        // 디자인 에셋 (없으면 회색 자리표시로 만든다)
        Sprite background = LoadSprite(Art + "eval_background.png");
        Sprite judgeTasting = LoadSprite(Art + "judge_tasting.png");
        Sprite judgeWin = LoadSprite(Art + "judge_win.png");
        Sprite judgeLose = LoadSprite(Art + "judge_lose.png");
        Sprite retryNormal = LoadSprite(Art + "btn_retry.png");
        Sprite retryPressed = LoadSprite(Art + "btn_retry_pressed.png");
        Sprite exitNormal = LoadSprite(Art + "btn_exit.png");
        Sprite exitPressed = LoadSprite(Art + "btn_exit_pressed.png");
        Color onBackground = background != null ? Color.white : Ink; // 어두운 무대 배경 위 글자

        Transform root = BeginScene(ScenePath, "평가 화면", out Scene scene);
        if (root == null) return;

        // 04-0 심사 컷씬
        GameObject cutscene = Panel(root, "CutscenePanel", Background, background);
        TextMeshProUGUI cutsceneTitle = MakeText(cutscene.transform, "CutsceneTitle", "심사위원 시식 중…", 56f,
            new Vector2(0f, 420f), new Vector2(1400f, 100f), onBackground, TextAlignmentOptions.Center, true);
        Image judge = Box(cutscene.transform, "Judge", new Vector2(0f, 20f), new Vector2(560f, 560f), Placeholder, Muted);
        MakeText(judge.transform, "Placeholder", "심사위원", 32f, Vector2.zero, new Vector2(500f, 80f), Muted);
        ApplySprite(judge, judgeTasting);
        TextMeshProUGUI judgeLine = MakeText(cutscene.transform, "JudgeLine", "", 52f,
            new Vector2(0f, -330f), new Vector2(1600f, 100f), onBackground, TextAlignmentOptions.Center, true);

        // 04 평가 화면
        GameObject result = Panel(root, "ResultPanel", Background, background);
        MakeText(result.transform, "Title", "심사 결과", 60f, new Vector2(0f, 465f), new Vector2(800f, 100f), onBackground, TextAlignmentOptions.Center, true);

        Image resultJudge = Box(result.transform, "Judge", new Vector2(0f, 315f), new Vector2(420f, 163f), Placeholder, Muted);
        MakeText(resultJudge.transform, "Placeholder", "심사위원", 26f, Vector2.zero, new Vector2(400f, 60f), Muted);
        ApplySprite(resultJudge, judgeTasting);

        Image dish = Box(result.transform, "DishImage", new Vector2(-510f, -45f), new Vector2(660f, 450f), Placeholder, Muted);
        TextMeshProUGUI dishText = MakeText(dish.transform, "DishText", "", 30f, new Vector2(0f, -160f), new Vector2(620f, 120f), Ink);

        Image card = Box(result.transform, "ScoreCard", new Vector2(390f, -24f), new Vector2(900f, 409f), Color.white, Ink);
        Transform c = card.transform;
        var recipe = Row(c, "Recipe", "레시피 점수", 150f);
        var performance = Row(c, "Performance", "퍼포먼스 점수", 95f);
        TextMeshProUGUI performanceNote = MakeText(c, "PerformanceNote", "음수가 될 수 있음", 20f, new Vector2(-90f, 64f), new Vector2(680f, 30f), Red, TextAlignmentOptions.Left);
        var hidden = Row(c, "Hidden", "히든 재료 보너스", 25f);
        var time = Row(c, "Time", "남은 시간 보너스", -30f);
        Box(c, "Divider", new Vector2(0f, -65f), new Vector2(820f, 3f), Placeholder);
        MakeText(c, "TotalLabel", "총점", 40f, new Vector2(-90f, -105f), new Vector2(680f, 60f), Ink, TextAlignmentOptions.Left, true);
        TextMeshProUGUI total = MakeText(c, "TotalValue", "", 44f, new Vector2(270f, -105f), new Vector2(280f, 60f), Orange, TextAlignmentOptions.Right, true);
        TextMeshProUGUI crowd = MakeText(c, "CrowdText", "", 30f, new Vector2(0f, -160f), new Vector2(820f, 50f), Green, TextAlignmentOptions.Left, true);

        Image rivalBox = Box(result.transform, "RivalCompare", new Vector2(300f, -293f), new Vector2(720f, 81f), LightBlue, Blue);
        TextMeshProUGUI rival = MakeText(rivalBox.transform, "RivalCompareText", "", 30f, Vector2.zero, new Vector2(700f, 70f), Ink, TextAlignmentOptions.Center, true);
        rival.enableWordWrapping = false;
        TextMeshProUGUI rivalNote = MakeText(result.transform, "RivalNote", "라이벌 요리 퀄리티는 난이도에 따라 달라져요. 어려운 요리로 퍼포먼스를 노리다 실수하면 질 수 있어요.",
            22f, new Vector2(390f, -365f), new Vector2(900f, 60f), background != null ? LightText : Muted, TextAlignmentOptions.Left);
        // 설명용 보조 글자는 본 게임 화면에선 숨김 (오브젝트를 켜면 다시 보임)
        performanceNote.gameObject.SetActive(false);
        rivalNote.gameObject.SetActive(false);

        GameObject applause = MakeText(result.transform, "ApplauseEffect", "짝짝짝!", 56f, new Vector2(-720f, 440f), new Vector2(400f, 90f), Green, TextAlignmentOptions.Center, true).gameObject;
        GameObject boo = MakeText(result.transform, "BooEffect", "우우~", 56f, new Vector2(720f, 440f), new Vector2(400f, 90f), Red, TextAlignmentOptions.Center, true).gameObject;

        // 버튼 그림 비율(839×302)에 맞춘 크기
        Button retry = SpriteButton(result.transform, "RetryButton", "다시하기", new Vector2(-135f, -448f), new Vector2(245f, 88f),
            retryNormal, retryPressed, Orange, Color.white);
        Button exit = SpriteButton(result.transform, "ExitButton", "나가기", new Vector2(135f, -448f), new Vector2(245f, 88f),
            exitNormal, exitPressed, Color.white, Ink, Ink);

        // 매니저 연결
        var managerObject = new GameObject("EvaluationManager");
        var manager = managerObject.AddComponent<EvaluationManager>();
        var audio = managerObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        var so = new SerializedObject(manager);
        Link(so, "cutscenePanel", cutscene);
        Link(so, "judgeImage", judge);
        Link(so, "judgeIdleSprite", judgeTasting);
        Link(so, "judgeWinSprite", judgeWin);
        Link(so, "judgeLoseSprite", judgeLose);
        Link(so, "cutsceneTitleText", cutsceneTitle);
        Link(so, "judgeLineText", judgeLine);
        Link(so, "resultPanel", result);
        Link(so, "resultJudgeImage", resultJudge);
        Link(so, "dishImage", dish);
        Link(so, "dishText", dishText);
        Link(so, "recipeRow.label", recipe.label);
        Link(so, "recipeRow.value", recipe.value);
        Link(so, "performanceRow.label", performance.label);
        Link(so, "performanceRow.value", performance.value);
        Link(so, "hiddenRow.label", hidden.label);
        Link(so, "hiddenRow.value", hidden.value);
        Link(so, "timeRow.label", time.label);
        Link(so, "timeRow.value", time.value);
        Link(so, "totalValueText", total);
        Link(so, "crowdText", crowd);
        Link(so, "rivalCompareText", rival);
        Link(so, "audioSource", audio);
        Link(so, "applauseEffect", applause);
        Link(so, "booEffect", boo);
        Link(so, "retryButton", retry);
        Link(so, "exitButton", exit);
        so.ApplyModifiedPropertiesWithoutUndo();

        EndScene(scene, ScenePath, managerObject,
            $"[평가 화면] {ScenePath} 생성 완료. 재생하면 샘플 데이터로 연출을 확인할 수 있습니다.");
    }

    private static (TextMeshProUGUI label, TextMeshProUGUI value) Row(Transform card, string name, string label, float y)
    {
        TextMeshProUGUI l = MakeText(card, name + "Label", label, 30f, new Vector2(-90f, y), new Vector2(680f, 50f), Ink, TextAlignmentOptions.Left);
        TextMeshProUGUI v = MakeText(card, name + "Value", "", 32f, new Vector2(330f, y), new Vector2(160f, 50f), Ink, TextAlignmentOptions.Right, true);
        return (l, v);
    }
}

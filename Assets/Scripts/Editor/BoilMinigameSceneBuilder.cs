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
    private const string HeatArt = Art + "heat/";

    [MenuItem("Tools/요리왕/삶기 미니게임 씬 만들기")]
    public static void Build()
    {
        Sprite background = LoadSprite(Art + "boil_background.png"); // 없으면 단색 배경
        // 냄비 그림 (재료별 보글보글 2장 + 넘침)
        Sprite[] pasta = { LoadSprite(Art + "pot_pasta_1.png"), LoadSprite(Art + "pot_pasta_2.png"), LoadSprite(Art + "pot_pasta_overflow.png") };
        Sprite[] rice = { LoadSprite(Art + "pot_rice_1.png"), LoadSprite(Art + "pot_rice_2.png"), LoadSprite(Art + "pot_rice_overflow.png") };
        // 불 조절 패널 (Heat_UI). 라벨·목표 구간은 늘려도 테두리·화살표가 안 늘어나게 9칸 자르기
        Sprite heatPanel = LoadSprite(HeatArt + "heat_panel.png");
        Sprite knobArt = LoadSprite(HeatArt + "knob.png");
        Sprite keyNormal = LoadSprite(HeatArt + "key_normal.png");
        Sprite keyPressed = LoadSprite(HeatArt + "key_pressed.png");
        Sprite label = LoadSprite(HeatArt + "label.png", new Vector4(22f, 22f, 22f, 22f));
        Sprite pointer = LoadSprite(HeatArt + "pointer.png");
        Sprite target = LoadSprite(HeatArt + "target.png", new Vector4(0f, 64f, 0f, 64f));

        Transform root = BeginScene(ScenePath, "삶기 미니게임", out Scene scene);
        if (root == null) return;

        GameObject panel = Panel(root, "BoilPanel", Background, background);
        Transform p = panel.transform;

        // ── 상단 줄: 제목 라벨 · 남은 시간 · 퍼포먼스 점수 (왼쪽) / 관객 팝업 (오른쪽) ──
        Image titlePill = SlicedBox(p, "TitlePill", new Vector2(-765f, 476f), new Vector2(300f, 78f), label, Ink);
        TextMeshProUGUI title = MakeText(titlePill.transform, "Title", "재료 삶기", 34f, Vector2.zero, new Vector2(270f, 60f), Cream, TextAlignmentOptions.Center, true);
        title.enableAutoSizing = true; // "스파게티면 삶기"처럼 길면 글자를 줄여 칸 안에
        title.fontSizeMin = 22f;
        title.fontSizeMax = 34f;
        TextMeshProUGUI timer = MakeTimerPill(p, out bool compactTimer, new Vector2(-497f, 476f));
        Image perfPill = SlicedBox(p, "PerformancePill", new Vector2(-222f, 476f), new Vector2(280f, 78f), label, Color.white);
        TextMeshProUGUI performance = MakeText(perfPill.transform, "PerformanceText", "퍼포먼스 점수 0", 26f, Vector2.zero, new Vector2(250f, 60f), label != null ? Cream : Ink, TextAlignmentOptions.Center, true);

        // ── 안내 배너 (나무판 윗선 가운데) ──
        Image banner = SlicedBox(p, "InstructionBanner", new Vector2(0f, 390f), new Vector2(980f, 86f), label, Color.white);
        TextMeshProUGUI instruction = MakeText(banner.transform, "Instruction", "불을 조절해 주황색 선을 초록 구간 안에 맞춰요!", 36f, Vector2.zero, new Vector2(940f, 70f),
            label != null ? Cream : Orange, TextAlignmentOptions.Center, true);

        // ── 냄비 (왼쪽, 크게) ──
        Image pot = Box(p, "Pot", new Vector2(-400f, -25f), new Vector2(780f, 518f), Color.white, Muted);
        MakeText(pot.transform, "Placeholder", "냄비", 30f, Vector2.zero, new Vector2(420f, 60f), Muted);
        ApplySprite(pot, pasta[0]);
        pot.raycastTarget = false;

        // ── 불 조절 패널 (오른쪽, 680×584, 냄비와 한 덩어리로 화면 가운데에 오게). 자식 위치는 Heat_UI 안내(Unity.txt) 좌표 그대로 ──
        Image heat = SpriteBox(p, "HeatPanel", new Vector2(430f, -30f), heatPanel, new Vector2(680f, 584f));
        Transform h = heat.transform;

        // 온도 막대: 패널 그림의 세로 홈 안쪽 (높이 393px 중 위아래 여유를 두고 380)
        var barObject = new GameObject("TemperatureBar", typeof(RectTransform));
        barObject.transform.SetParent(h, false);
        var bar = (RectTransform)barObject.transform;
        bar.sizeDelta = new Vector2(90f, 380f);
        bar.anchoredPosition = new Vector2(-168f, 4f);
        Image zone = SlicedBox(bar, "Target", Vector2.zero, new Vector2(90f, 100f), target, new Color(0.45f, 0.78f, 0.55f));
        Image marker = SpriteBox(bar, "Pointer", new Vector2(-1f, 0f), pointer);
        if (pointer == null) marker.rectTransform.sizeDelta = new Vector2(108f, 10f);

        Image knob = SpriteBox(h, "Knob", new Vector2(108f, 32f), knobArt);
        KeyCap(h, "KeyA", "A", new Vector2(22f, -107f), keyNormal, out Image keyAImage, out RectTransform keyALabel);
        KeyCap(h, "KeyD", "D", new Vector2(202f, -107f), keyNormal, out Image keyDImage, out RectTransform keyDLabel);
        Image weak = SpriteBox(h, "LabelWeak", new Vector2(24f, -197f), label);
        MakeText(weak.transform, "Text", "약불", 30f, Vector2.zero, new Vector2(140f, 60f), Cream, TextAlignmentOptions.Center, true);
        Image strong = SpriteBox(h, "LabelStrong", new Vector2(203f, -197f), label);
        MakeText(strong.transform, "Text", "강불", 30f, Vector2.zero, new Vector2(140f, 60f), Cream, TextAlignmentOptions.Center, true);
        MakeText(h, "High", "높음", 30f, new Vector2(-168f, 244f), new Vector2(160f, 44f), Cream, TextAlignmentOptions.Center, true);
        MakeText(h, "Low", "낮음", 30f, new Vector2(-168f, -232f), new Vector2(160f, 44f), Cream, TextAlignmentOptions.Center, true);

        // ── 하단 줄 (나무판 아래 어두운 테두리): 구간 유지 글자 + 10칸 게이지 ──
        // 글자(오른쪽 정렬, 끝 x = -90) + 게이지(-60 ~ 410)를 한 덩어리로 화면 가운데에
        TextMeshProUGUI progress = MakeText(p, "ProgressText", "구간 유지 00 / 10초", 30f, new Vector2(-280f, -478f), new Vector2(380f, 50f), Cream, TextAlignmentOptions.Right, true);
        Image holdGauge = MakeSegmentGauge(p, "HoldGauge", new Vector2(175f, -478f), 470f);
        TextMeshProUGUI outTime = MakeText(p, "OutTimeText", "", 26f, new Vector2(460f, -478f), new Vector2(760f, 44f), Cream, TextAlignmentOptions.Left, true);
        outTime.gameObject.SetActive(false); // "이탈 n초 · 2초 넘게 벗어나면 야유" 보조 글자는 숨김 (켜면 이 자리에 보임)

        TextMeshProUGUI result = MakeText(p, "ResultText", "", 56f, new Vector2(0f, -375f), new Vector2(1200f, 90f), WoodAccent, TextAlignmentOptions.Center, true);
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
        var gameObject = new GameObject("BoilMinigame");
        var minigame = gameObject.AddComponent<BoilMinigame>();
        var so = new SerializedObject(minigame);
        Link(so, "temperatureBar", bar);
        Link(so, "zone", zone.rectTransform);
        Link(so, "zoneImage", zone);
        Link(so, "marker", marker.rectTransform);
        if (target != null)
        {
            // 초록 그림을 그대로 쓰고, 구간을 벗어나면 어둡게
            so.FindProperty("zoneInColor").colorValue = Color.white;
            so.FindProperty("zoneOutColor").colorValue = new Color(0.55f, 0.55f, 0.55f);
        }
        Link(so, "pot", pot.rectTransform);
        Link(so, "potImage", pot);
        Link(so, "knob", knob.rectTransform);
        Link(so, "keyA.image", keyAImage);
        Link(so, "keyA.label", keyALabel);
        Link(so, "keyD.image", keyDImage);
        Link(so, "keyD.label", keyDLabel);
        Link(so, "keyNormalSprite", keyNormal);
        Link(so, "keyPressedSprite", keyPressed);
        if (holdGauge != null) Link(so, "holdGaugeFill", holdGauge);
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
            $"[삶기 미니게임] {ScenePath} 생성 완료. 재생 후 A/D로 불을 조절해 보세요.");
    }

    /// <summary>키캡 그림 + 글자 (글자는 키캡 윗면 = 가운데보다 7px 위)</summary>
    private static void KeyCap(Transform parent, string name, string key, Vector2 position, Sprite normal, out Image image, out RectTransform label)
    {
        image = SpriteBox(parent, name, position, normal, new Vector2(120f, 100f));
        TextMeshProUGUI text = MakeText(image.transform, "Label", key, 44f, new Vector2(0f, 7f), new Vector2(100f, 70f), Ink, TextAlignmentOptions.Center, true);
        label = text.rectTransform;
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

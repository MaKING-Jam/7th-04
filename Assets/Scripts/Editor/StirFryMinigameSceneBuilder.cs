using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SceneBuilderUtil;

/// <summary>
/// 메뉴 [Tools > 요리왕 > 볶기 미니게임 씬 만들기]
/// 피그마 "03-2 미니게임 - 볶기·굽기" 시안 배치대로 씬을 만들고 StirFryMinigame에 연결한다.
/// 팬·가스레인지·불꽃 그림은 아직 없어서 자리표시로 만든다. 에셋이 오면 Art 폴더에 넣고 메뉴를 다시 실행하면 된다.
/// </summary>
public static class StirFryMinigameSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/" + GameScenes.StirFryMinigame + ".unity";
    private const string Art = SpriteFolder + "minigame/";
    private const string StirArt = Art + "stirfry/"; // 팬·불꽃 에셋 자리 (pan_idle.png, pan_toss.png, flame.png, stove.png)

    [MenuItem("Tools/요리왕/볶기 미니게임 씬 만들기")]
    public static void Build()
    {
        Sprite background = LoadSprite(Art + "stirfry_background.png"); // 없으면 단색 배경
        Sprite label = LoadSprite(Art + "heat/label.png", new Vector4(22f, 22f, 22f, 22f)); // 삶기·자르기와 같은 라벨 칸
        Sprite keyNormal = LoadSprite(Art + "heat/key_normal.png", new Vector4(24f, 24f, 24f, 24f));
        Sprite keyPressed = LoadSprite(Art + "heat/key_pressed.png", new Vector4(24f, 24f, 24f, 24f));
        Sprite panIdle = LoadSpriteIfExists(StirArt + "pan_idle.png");
        Sprite panToss = LoadSpriteIfExists(StirArt + "pan_toss.png");
        Sprite flameArt = LoadSpriteIfExists(StirArt + "flame.png");
        Sprite stoveArt = LoadSpriteIfExists(StirArt + "stove.png");

        Transform root = BeginScene(ScenePath, "볶기 미니게임", out Scene scene);
        if (root == null) return;

        GameObject panel = Panel(root, "StirFryPanel", Background, background);
        Transform p = panel.transform;

        // ── 상단 줄: 제목 라벨 · 남은 시간 · 퍼포먼스 점수 (다른 미니게임과 같은 자리) ──
        Image titlePill = SlicedBox(p, "TitlePill", new Vector2(-765f, 476f), new Vector2(300f, 78f), label, Ink);
        TextMeshProUGUI title = MakeText(titlePill.transform, "Title", "재료 볶기", 34f, Vector2.zero, new Vector2(270f, 60f), Cream, TextAlignmentOptions.Center, true);
        title.enableAutoSizing = true; // "토마토 소스 볶기"처럼 길면 글자를 줄여 칸 안에
        title.fontSizeMin = 20f;
        title.fontSizeMax = 34f;
        TextMeshProUGUI timer = MakeTimerPill(p, out bool compactTimer, new Vector2(-497f, 476f));
        Image perfPill = SlicedBox(p, "PerformancePill", new Vector2(-222f, 476f), new Vector2(280f, 78f), label, Color.white);
        TextMeshProUGUI performance = MakeText(perfPill.transform, "PerformanceText", "퍼포먼스 점수 0", 26f, Vector2.zero, new Vector2(250f, 60f), label != null ? Cream : Ink, TextAlignmentOptions.Center, true);

        // ── 안내 배너 (나무판 윗선 가운데) ──
        Image banner = SlicedBox(p, "InstructionBanner", new Vector2(0f, 390f), new Vector2(1060f, 86f), label, Color.white);
        TextMeshProUGUI instruction = MakeText(banner.transform, "Instruction", "주황색 선이 초록 구간에 오면 스페이스바를 눌러요!", 36f, Vector2.zero, new Vector2(1020f, 70f),
            label != null ? Cream : Orange, TextAlignmentOptions.Center, true);

        // ── 가스레인지 + 팬 (가운데) ──
        Image stove = stoveArt != null
            ? SpriteBox(p, "Stove", new Vector2(0f, -95f), stoveArt, new Vector2(520f, 170f))
            : Box(p, "Stove", new Vector2(0f, -95f), new Vector2(460f, 120f), new Color(0.3f, 0.15f, 0.12f), Ink);
        if (stoveArt == null) MakeText(stove.transform, "Placeholder", "가스레인지", 26f, Vector2.zero, new Vector2(400f, 50f), Cream);
        stove.raycastTarget = false;

        Image pan = panIdle != null
            ? SpriteBox(p, "Pan", new Vector2(0f, 60f), panIdle, new Vector2(900f, 340f))
            : Box(p, "Pan", new Vector2(0f, 60f), new Vector2(760f, 260f), Placeholder, Muted);
        if (panIdle == null) MakeText(pan.transform, "Placeholder", "프라이팬 (에셋 자리)", 32f, Vector2.zero, new Vector2(700f, 60f), Muted);
        pan.preserveAspect = panIdle != null;
        pan.raycastTarget = false;
        pan.rectTransform.pivot = new Vector2(0.35f, 0.3f); // 손잡이 반대쪽 아래를 축으로 들리게 (토스 연출)

        GameObject flame = null;
        if (flameArt != null)
        {
            Image flameImage = SpriteBox(p, "Flame", new Vector2(-120f, 80f), flameArt, new Vector2(760f, 420f));
            flameImage.preserveAspect = true;
            flame = flameImage.gameObject;
            flame.SetActive(false);
        }
        else
        {
            // 불꽃 그림 전까지: 성공할 때 잠깐 뜨는 글자
            TextMeshProUGUI flameText = MakeText(p, "Flame", "화르륵!", 64f, new Vector2(-330f, 170f), new Vector2(400f, 100f), new Color(1f, 0.55f, 0.1f), TextAlignmentOptions.Center, true);
            ApplyOutline(flameText, Color.white, 1f);
            flame = flameText.gameObject;
            flame.SetActive(false);
        }

        // ── 타이밍 막대 + 스페이스 키캡 ──
        Image track = SlicedBox(p, "Track", new Vector2(-150f, -322f), new Vector2(1240f, 96f), label, new Color(0.25f, 0.05f, 0.08f));
        Image zone = Box(track.transform, "Zone", Vector2.zero, new Vector2(160f, 44f), new Color(0.45f, 0.8f, 0.25f), new Color(0.15f, 0.3f, 0.05f));
        zone.raycastTarget = false;
        Image pointer = Box(track.transform, "Pointer", Vector2.zero, new Vector2(14f, 78f), new Color(0.95f, 0.45f, 0.15f), new Color(0.3f, 0.05f, 0.02f));
        pointer.raycastTarget = false;

        Image spaceKey = SlicedBox(p, "SpaceKey", new Vector2(655f, -322f), new Vector2(300f, 116f), keyNormal, Color.white);
        TextMeshProUGUI spaceText = MakeText(spaceKey.transform, "Label", "Space", 44f, new Vector2(0f, 7f), new Vector2(260f, 80f), Ink, TextAlignmentOptions.Center, true);

        // ── 하단 줄: 성공 · 실패 횟수 ──
        Image successPill = SlicedBox(p, "SuccessPill", new Vector2(-200f, -478f), new Vector2(320f, 76f), label, Color.white);
        TextMeshProUGUI success = MakeText(successPill.transform, "SuccessText", "성공 0 / 5", 32f, Vector2.zero, new Vector2(290f, 60f), label != null ? Cream : Ink, TextAlignmentOptions.Center, true);
        Image failPill = SlicedBox(p, "FailPill", new Vector2(200f, -478f), new Vector2(320f, 76f), label, Color.white);
        TextMeshProUGUI fail = MakeText(failPill.transform, "FailText", "실패 0 / 3", 32f, Vector2.zero, new Vector2(290f, 60f), label != null ? Cream : Ink, TextAlignmentOptions.Center, true);

        // 결과·힌트 글자: 막대 위
        TextMeshProUGUI result = MakeText(p, "ResultText", "", 52f, new Vector2(0f, -215f), new Vector2(1200f, 80f), WoodAccent, TextAlignmentOptions.Center, true);
        ApplyOutline(result, Color.white, 1f);

        // 관객 반응 팝업 (우측 상단, 환호/야유 그림)
        AudiencePopup audiencePopup = MakeAudiencePopup(p, performance);

        // 미니게임 연결
        var managerObject = new GameObject("StirFryMinigame");
        var minigame = managerObject.AddComponent<StirFryMinigame>();
        var so = new SerializedObject(minigame);
        Link(so, "track", track.rectTransform);
        Link(so, "zone", zone.rectTransform);
        Link(so, "zoneImage", zone);
        Link(so, "pointer", pointer.rectTransform);
        Link(so, "pan", pan.rectTransform);
        Link(so, "panImage", pan);
        Link(so, "panIdleSprite", panIdle);
        Link(so, "panTossSprite", panToss);
        Link(so, "flame", flame);
        Link(so, "spaceKeyImage", spaceKey);
        Link(so, "spaceKeyLabel", spaceText.rectTransform);
        Link(so, "keyNormalSprite", keyNormal);
        Link(so, "keyPressedSprite", keyPressed);
        Link(so, "titleText", title);
        Link(so, "instructionText", instruction);
        Link(so, "successText", success);
        Link(so, "failText", fail);
        Link(so, "timerText", timer);
        if (compactTimer) so.FindProperty("timerFormat").stringValue = "{0:00}:{1:00}"; // 시계 그림이 있어서 숫자만
        Link(so, "resultText", result);
        Link(so, "audiencePopup", audiencePopup);
        MakeResultBanner(p, so);
        so.ApplyModifiedPropertiesWithoutUndo();

        EndScene(scene, ScenePath, managerObject,
            $"[볶기 미니게임] {ScenePath} 생성 완료. 재생 후 주황 선이 초록 구간에 오면 스페이스바를 눌러 보세요.");
    }

    /// <summary>아직 없는 에셋은 경고 없이 null (자리표시로 만든다)</summary>
    private static Sprite LoadSpriteIfExists(string path) =>
        System.IO.File.Exists(path) ? LoadSprite(path) : null;
}

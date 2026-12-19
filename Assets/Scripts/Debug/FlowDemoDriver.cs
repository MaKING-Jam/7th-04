using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 전체 흐름 테스트용 자동 진행기. [Tools > 요리왕 > 전체 흐름 데모 녹화]가 켠다.
/// 시작 화면 → 대기 화면(난이도) → 로비(재료·조리 도구) → 미니게임(자동 플레이) → 로비 복귀 → … → 요리 제출 → 결과 발표
/// 를 사람이 누르는 것처럼 버튼을 차례로 누르고, 화면 아래에 지금 단계를 자막으로 띄운다.
/// 실제 게임에는 영향 없음 (메뉴로 예약했을 때만 생긴다).
/// </summary>
public class FlowDemoDriver : MonoBehaviour
{
    private const string RequestKey = "CookingKing.FlowDemo";

    private TMP_Text caption;
    private GameObject captionRoot;

    public static void Request()
    {
        PlayerPrefs.SetInt(RequestKey, 1);
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (PlayerPrefs.GetInt(RequestKey, 0) != 1) return;
        PlayerPrefs.DeleteKey(RequestKey);
        PlayerPrefs.Save();
        var go = new GameObject("FlowDemoDriver");
        DontDestroyOnLoad(go);
        go.AddComponent<FlowDemoDriver>();
    }

    private IEnumerator Start()
    {
        DemoMode.AutoPlay = true; // 미니게임은 자동 플레이
        BuildCaption();

        // 1. 시작 화면
        yield return WaitScene(GameScenes.Start);
        Caption("① 시작 화면 → [게임 시작]");
        yield return Wait(1.6f);
        yield return Press(FindButtonByName("Btn_Start"));

        // 2. 대기 화면: 난이도 선택 후 게임 시작 (전역 7분 타이머 시작)
        yield return WaitScene(GameScenes.WaitingRoom);
        Caption("② 대기 화면: 난이도 [보통] 선택 → [게임 시작] (7분 타이머 시작)");
        yield return Wait(1.4f);
        WaitingScreenUI waiting = FindObjectOfType<WaitingScreenUI>();
        if (waiting != null)
        {
            yield return Press(waiting.normalButton);
            yield return Wait(0.9f);
            yield return Press(waiting.startGameButton);
        }

        // 3. 로비: 토마토 → 자르기
        yield return WaitScene(GameScenes.Kitchen);
        Caption("③ 로비: 재료 [토마토] 선택 → 조리 도구 [자르기]");
        yield return Wait(1.6f);
        yield return Press(FindIngredientButton(Ingredient.Tomato));
        yield return Wait(1.0f);
        yield return Press(LobbyButton("cutToolButton"));

        yield return WaitScene(GameScenes.CutMinigame);
        Caption("④ 자르기 미니게임 (자동 플레이) → 끝나면 로비로 복귀");

        // 4. 로비 복귀: 조리한 재료 유지 → 고기 → 볶기
        yield return WaitScene(GameScenes.Kitchen);
        Caption("⑤ 로비 복귀: 조리한 재료(토마토) 유지 → [고기] 선택 → [볶기]");
        yield return Wait(2.2f);
        yield return Press(FindIngredientButton(Ingredient.Meat));
        yield return Wait(1.0f);
        yield return Press(LobbyButton("stirFryToolButton"));

        yield return WaitScene(GameScenes.StirFryMinigame);
        Caption("⑥ 볶기·굽기 미니게임 (자동 플레이) → 끝나면 로비로 복귀");

        // 5. 로비 복귀: 요리 제출
        yield return WaitScene(GameScenes.Kitchen);
        Caption("⑦ 로비 복귀: 조리한 재료 2개 → [요리 제출]");
        yield return Wait(2.4f);
        yield return Press(LobbyButton("submitCookingButton"));

        // 6. 결과 발표
        yield return WaitScene(GameScenes.Evaluation);
        Caption("⑧ 결과 발표 (조리한 재료·미니게임 결과로 점수 계산)");
        yield return Wait(4f);
        if (captionRoot != null) captionRoot.SetActive(false);
    }

    // ───── 도우미 ─────

    private static IEnumerator WaitScene(string sceneName)
    {
        while (SceneManager.GetActiveScene().name != sceneName) yield return null;
        yield return null; // 씬의 Start가 끝나도록 한 프레임 더
    }

    private static IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    /// <summary>버튼이 살짝 커졌다 돌아오는 연출 뒤에 클릭 (사람이 누른 것처럼 보이게)</summary>
    private static IEnumerator Press(Button button)
    {
        if (button == null)
        {
            Debug.LogWarning("[전체 흐름 데모] 누를 버튼을 찾지 못했습니다.");
            yield break;
        }
        Transform target = button.transform;
        Vector3 baseScale = target.localScale;
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI);
            target.localScale = baseScale * (1f + 0.15f * k);
            yield return null;
        }
        target.localScale = baseScale;
        button.onClick.Invoke();
    }

    private static Button FindButtonByName(string objectName)
    {
        foreach (Button b in FindObjectsOfType<Button>())
        {
            if (b.name == objectName) return b;
        }
        return null;
    }

    private static Button FindIngredientButton(Ingredient ingredient)
    {
        foreach (IngredientButton b in FindObjectsOfType<IngredientButton>())
        {
            if (b.Ingredient == ingredient) return b.GetComponent<Button>();
        }
        return null;
    }

    private static Button LobbyButton(string fieldName)
    {
        WaitingScreenManager lobby = FindObjectOfType<WaitingScreenManager>();
        if (lobby == null) return null;
        FieldInfo field = typeof(WaitingScreenManager).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field?.GetValue(lobby) as Button;
    }

    private void BuildCaption()
    {
        captionRoot = new GameObject("FlowDemoCaption", typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(captionRoot);
        var canvas = captionRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // 시간 종료 안내(1000)보다 아래
        var scaler = captionRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(captionRoot.transform, false);
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0f);
        boxRt.pivot = new Vector2(0.5f, 0f);
        boxRt.anchoredPosition = new Vector2(0f, 14f);
        boxRt.sizeDelta = new Vector2(1500f, 64f);
        var img = box.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.72f);
        img.raycastTarget = false;

        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(box.transform, false);
        var rt = textGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        caption = textGo.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = FindGalmuri();
        if (font != null) caption.font = font;
        caption.fontSize = 34;
        caption.color = new Color(1f, 0.92f, 0.55f);
        caption.alignment = TextAlignmentOptions.Center;
        caption.enableWordWrapping = false;
        caption.raycastTarget = false;
    }

    private void Caption(string text)
    {
        if (caption != null) caption.text = "[테스트] " + text;
    }

    private static TMP_FontAsset FindGalmuri()
    {
        TMP_FontAsset regular = null;
        foreach (TMP_FontAsset font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (font == null || !font.name.StartsWith("Galmuri11")) continue;
            if (font.name.Contains("Bold")) return font;
            regular = font;
        }
        return regular != null ? regular : TMP_Settings.defaultFontAsset;
    }
}

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 전역 7분 타이머(GameSessionManager)가 0이 되면:
/// 1) 진행 중인 미니게임을 멈추고 "시간 종료!" 안내를 잠깐 띄운 뒤
/// 2) 남은(예정된) 미니게임을 모두 건너뛰고 바로 평가 화면(EvaluationScene)으로 넘어간다.
/// 3) 평가 화면은 GameSession.TimedOut을 보고 모든 점수를 0점으로 처리한다 (ScoreCalculator).
///
/// 게임이 켜질 때 스스로 생겨서 씬이 바뀌어도 남는다. 씬에 따로 놓을 필요 없음.
/// 정상적으로 평가 화면에 들어가면 전역 타이머를 멈춰서 평가 도중에 시간 초과가 나지 않게 한다.
/// </summary>
public class GlobalTimeUp : MonoBehaviour
{
    private const string DemoSecondsKey = "CookingKing.TimeUpDemoSeconds";

    public static GlobalTimeUp Instance { get; private set; }

    [SerializeField] private float noticeSeconds = 1.8f;
    [SerializeField] private string noticeTitle = "시간 종료!";

    private GameSessionManager subscribed;
    private bool wasRunning;
    private float lastRemaining = -1f;
    private bool handling;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (Instance != null) return;
        var go = new GameObject("GlobalTimeUp");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GlobalTimeUp>();
        StartDemoTimerIfRequested();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (subscribed != null) subscribed.OnTimerExpired -= HandleExpired;
    }

    private void Update()
    {
        GameSessionManager session = GameSessionManager.Instance;
        if (session != subscribed)
        {
            if (subscribed != null) subscribed.OnTimerExpired -= HandleExpired;
            subscribed = session;
            if (session != null) session.OnTimerExpired += HandleExpired;
        }
        if (session == null) return;

        CheckNewRound(session);

        // 평가 화면의 시간 보너스가 전역 타이머 기준으로 계산되도록 값을 맞춰 둔다
        if (session.isTimerRunning)
        {
            GameSession.TotalTimeSeconds = session.totalDurationSeconds;
            GameSession.RemainingTimeSeconds = session.remainingSeconds;
        }
    }

    /// <summary>
    /// 대기 화면에서 [게임 시작]으로 전역 타이머가 새로(처음부터) 돌기 시작하면 새 판:
    /// 지난 판의 재료·미니게임 결과·점수·시간 초과 표시를 모두 비운다 (난이도는 유지).
    /// 씬이 열릴 때도 검사해서 로비의 Start보다 먼저 비워지게 한다.
    /// </summary>
    private void CheckNewRound(GameSessionManager session)
    {
        bool running = session.isTimerRunning && session.remainingSeconds > 0f;
        bool restarted = running && (!wasRunning || session.remainingSeconds > lastRemaining + 0.5f);
        if (restarted)
        {
            GameSession.StartNewRound(GameSession.Difficulty);
        }
        wasRunning = running;
        lastRemaining = session.remainingSeconds;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        GameSessionManager current = GameSessionManager.Instance;
        if (current != null) CheckNewRound(current);

        if (scene.name != GameScenes.Evaluation) return;
        GameSessionManager session = GameSessionManager.Instance;
        if (session == null || !session.isTimerRunning) return;

        // 제한 시간 안에 요리를 마치고 평가 화면에 왔다: 타이머를 멈추고 남은 시간을 보너스용으로 남긴다
        GameSession.TotalTimeSeconds = session.totalDurationSeconds;
        GameSession.RemainingTimeSeconds = session.remainingSeconds;
        session.StopGlobalTimer();
    }

    private void HandleExpired()
    {
        if (handling) return;
        if (SceneManager.GetActiveScene().name == GameScenes.Evaluation) return; // 이미 평가 중이면 무시
        StartCoroutine(TimeUpRoutine());
    }

    private IEnumerator TimeUpRoutine()
    {
        handling = true;
        GameSession.MarkTimedOut();

        // 진행 중인 미니게임 정지 (타이머·이동·스폰 모두 Time.deltaTime 기준)
        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.visible = true; // 자르기 미니게임이 숨긴 마우스 커서 복구

        GameObject overlay = BuildOverlay(out RectTransform card);
        float t = 0f;
        while (t < noticeSeconds)
        {
            t += Time.unscaledDeltaTime;
            // 0.5배 → 1.08배 → 1배로 튀어나오는 연출
            float k = Mathf.Clamp01(t / 0.35f);
            float scale = k < 0.7f ? Mathf.Lerp(0.5f, 1.08f, k / 0.7f) : Mathf.Lerp(1.08f, 1f, (k - 0.7f) / 0.3f);
            card.localScale = Vector3.one * scale;
            yield return null;
        }

        Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        if (!GameScenes.TryLoad(GameScenes.Evaluation))
        {
            SceneManager.LoadScene(GameScenes.Evaluation);
        }
        yield return null; // 다음 씬이 뜰 때까지 안내를 덮어 둔다
        Destroy(overlay);
        handling = false;
    }

    /// <summary>화면 전체를 어둡게 덮고 가운데에 "시간 종료!" 안내를 띄운다 (클릭도 막는다)</summary>
    private GameObject BuildOverlay(out RectTransform card)
    {
        var root = new GameObject("TimeUpOverlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(root.transform, false);
        Stretch(dim.GetComponent<RectTransform>());
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        var cardGo = new GameObject("Card", typeof(RectTransform));
        cardGo.transform.SetParent(root.transform, false);
        card = cardGo.GetComponent<RectTransform>();
        card.sizeDelta = new Vector2(1400, 500);

        TMP_Text title = MakeText(card, noticeTitle, 190, new Color(1f, 0.33f, 0.28f), Vector2.zero, 260);
        AddBorder(title, new Color(0.25f, 0.05f, 0.05f), 0.6f);
        return root;
    }

    private static TMP_Text MakeText(RectTransform parent, string value, float size, Color color, Vector2 pos, float height)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1400, height);
        rt.anchoredPosition = pos;
        var text = go.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = FindGalmuri();
        if (font != null) text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>얇은 도트 글꼴도 뭉개지지 않게 Outline 대신 Underlay를 부풀려 테두리로 쓴다 (SceneBuilderUtil.ApplyOutline과 같은 방식)</summary>
    private static void AddBorder(TMP_Text text, Color color, float thickness)
    {
        Material material = text.fontMaterial; // 이 글자 전용 복사본
        material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        material.SetColor(ShaderUtilities.ID_UnderlayColor, color);
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
        material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        material.SetFloat(ShaderUtilities.ID_UnderlayDilate, thickness);
    }

    /// <summary>
    /// 런타임에 만든 글자는 TMP 기본 폰트를 쓰는데, 기본 폰트 설정이 비어 있으면 한글이 □로 나온다.
    /// 그래서 이미 불러온 폰트 중 갈무리(굵게 우선)를 찾아 직접 지정한다.
    /// </summary>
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

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // ───── 테스트용: [Tools > 요리왕 > 시간 초과 데모 녹화]가 예약하면 전역 타이머를 몇 초만 남기고 시작 ─────

    /// <summary>다음 재생 때 전역 타이머를 seconds초 남긴 상태로 바로 돌린다 (에디터 메뉴에서 호출)</summary>
    public static void RequestDemoTimer(float seconds)
    {
        PlayerPrefs.SetFloat(DemoSecondsKey, seconds);
        PlayerPrefs.Save();
    }

    private static void StartDemoTimerIfRequested()
    {
        float seconds = PlayerPrefs.GetFloat(DemoSecondsKey, 0f);
        if (seconds <= 0f) return;
        PlayerPrefs.DeleteKey(DemoSecondsKey);
        PlayerPrefs.Save();

        // 씬보다 먼저 만들어야 씬 안의 전역 타이머 HUD가 OnEnable에서 이 타이머를 찾는다
        GameSessionManager session = GameSessionManager.Instance;
        if (session == null)
        {
            var go = new GameObject("GameSessionManager (Demo)");
            session = go.AddComponent<GameSessionManager>(); // Awake에서 싱글톤 + DontDestroyOnLoad
        }
        GameSession.StartNewRound(GameSession.Difficulty);
        session.remainingSeconds = seconds;
        session.isTimerRunning = true;
    }
}

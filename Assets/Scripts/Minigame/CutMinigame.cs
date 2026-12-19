using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 03-1 미니게임 - 자르기·다지기 (피그마 v2 기준)
/// - 도마 위 재료에 점선(잘라야 할 위치)이 있고, 마우스를 누른 채 위아래로 끌어 점선을 따라 자른다.
/// - 점선 가까이 + 너무 기울지 않게 자르면 성공 → 관객 박수, 빗나가면 실수 → 관객 야유
/// - 모든 점선을 자르면 성공, 실수가 3번 쌓이거나 시간이 다 되면 실패
/// - 새우는 요리에 따라 머리만(초밥·샐러드) 또는 머리·꼬리(햄버거·스파게티)를 자른다 (RecipeBook의 CutStyle)
/// 재료 그림은 같은 크기의 스프라이트를 재료마다 바꿔 끼운다 (피그마 코멘트).
/// </summary>
public class CutMinigame : MonoBehaviour, IMinigame
{
    [System.Serializable]
    public class DifficultyTuning
    {
        [Tooltip("점선에서 이만큼(px, 1920×1080 기준) 벗어나도 성공")]
        public float positionTolerance = 28f;
        [Tooltip("재료를 지나는 동안 좌우로 이만큼(px)까지 기울어도 성공")]
        public float tiltTolerance = 70f;
    }

    [System.Serializable]
    public class IngredientLook
    {
        public Ingredient ingredient;
        [Tooltip("재료 그림. 비우면 기본 색 타원으로 표시")]
        public Sprite sprite;
    }

    [Header("규칙")]
    [SerializeField] private int maxMistakes = 3;
    [Tooltip("점선 하나를 잘 자를 때마다")]
    [SerializeField] private int cutApplausePoints = 3;
    [Tooltip("모두 잘랐을 때 추가로")]
    [SerializeField] private int successApplausePoints = 6;
    [SerializeField] private int booPoints = GameSession.DefaultBooPoints;
    [Tooltip("재료 높이의 이 비율 이상을 위아래로 가로질러야 자르기로 인정 (짧은 드래그는 무시)")]
    [SerializeField, Range(0.3f, 1f)] private float requiredCoverRatio = 0.7f;

    [Header("난이도별")]
    [SerializeField] private DifficultyTuning easy = new DifficultyTuning { positionTolerance = 40f, tiltTolerance = 100f };
    [SerializeField] private DifficultyTuning normal = new DifficultyTuning { positionTolerance = 28f, tiltTolerance = 70f };
    [SerializeField] private DifficultyTuning hard = new DifficultyTuning { positionTolerance = 18f, tiltTolerance = 45f };

    [Header("UI")]
    [SerializeField] private RectTransform board;
    [SerializeField] private RectTransform ingredientRect;
    [SerializeField] private Image ingredientImage;
    [SerializeField] private IngredientLook[] ingredientLooks;
    [Tooltip("점선 하나의 견본 (꺼 둔 상태). 재료마다 개수만큼 복사된다")]
    [SerializeField] private RectTransform guideTemplate;
    [SerializeField] private RectTransform trail;
    [SerializeField] private Image trailImage;
    [SerializeField] private float trailThickness = 8f;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text mistakeText;
    [SerializeField] private TMP_Text timerText;
    [Tooltip("남은 시간 글자 형식 ({0} = 분, {1} = 초). 시계 그림이 있는 타이머 칸이면 \"{0:00}:{1:00}\"")]
    [SerializeField] private string timerFormat = "남은 시간 {0:00}:{1:00}";
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private ResultBanner resultBanner = new ResultBanner();
    [SerializeField] private AudiencePopup audiencePopup;

    [Header("색")]
    [SerializeField] private Color guideColor = new Color(0.25f, 0.25f, 0.25f);
    [SerializeField] private Color cutColor = new Color(0.18f, 0.6f, 0.33f);
    [SerializeField] private Color trailColor = new Color(0.95f, 0.48f, 0.17f);
    [SerializeField] private Color missColor = new Color(0.85f, 0.25f, 0.2f);
    [SerializeField] private Color ignoredColor = new Color(0.6f, 0.6f, 0.6f);

    [Header("흐름")]
    [Tooltip("전체 타이머를 이 미니게임에서 흘릴지 (다른 곳에서 흘리고 있으면 끄기)")]
    [SerializeField] private bool tickGlobalTimer = true;
    [SerializeField] private float startDelaySeconds = 1f;
    [SerializeField] private float endDelaySeconds = 1.5f;
    [SerializeField] private string returnSceneName = GameScenes.Kitchen;
    [SerializeField] private Ingredient fallbackIngredient = Ingredient.Tomato;

    [Header("테스트")]
    [Tooltip("이 씬만 단독 실행했을 때 샘플 데이터로 채운다")]
    [SerializeField] private bool useSampleDataWhenEmpty = true;
    [Tooltip("마우스 대신 자동으로 자른다 (시연·테스트 영상용)")]
    [SerializeField] private bool autoPlay;
    [SerializeField] private float autoPlayInterval = 1.1f;
    [Tooltip("자동 플레이에서 일부러 빗나가는 시도 번호 (0부터, -1이면 실수 없음)")]
    [SerializeField] private int autoPlayMissAttempt = 1;

    private Ingredient ingredient;
    private CutStyle cutStyle;
    private DifficultyTuning tuning;
    private readonly List<float> guideXs = new List<float>();
    private readonly List<bool> guideCut = new List<bool>();
    private readonly List<RectTransform> guideViews = new List<RectTransform>();
    private Camera canvasCamera;
    private int cutsDone;
    private int mistakes;
    private bool dragging;
    private Vector2 dragStart;
    private bool playing;
    private bool finished;
    private float autoTimer;
    private int autoAttempts;
    private Coroutine trailRoutine;
    private Coroutine hintRoutine;

    public bool IsFinished => finished;

    private void Start()
    {
        resultBanner.Hide();
        if (!GameSession.HasData && useSampleDataWhenEmpty)
        {
            GameSession.StartNewRound(Difficulty.Normal);
            GameSession.TargetDish = Dish.Salad;
            GameSession.TrySelectIngredient(Ingredient.Tomato);
            GameSession.CurrentIngredient = Ingredient.Tomato;
            GameSession.RemainingTimeSeconds = 72f;
        }

        ingredient = GameSession.CurrentIngredient ?? fallbackIngredient;
        cutStyle = FindCutStyle(GameSession.TargetDish, ingredient);
        tuning = GameSession.Difficulty switch
        {
            Difficulty.Easy => easy,
            Difficulty.Hard => hard,
            _ => normal
        };

        Canvas canvas = board != null ? board.GetComponentInParent<Canvas>() : null;
        canvasCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        ApplyLook();
        BuildGuides();
        if (trail != null)
        {
            trail.SetAsLastSibling();
            trail.gameObject.SetActive(false);
        }

        SetText(titleText, TitleFor(ingredient, cutStyle));
        SetText(instructionText, "크기에 맞춰 자르세요!  [ 마우스 드래그 ]");
        if (audiencePopup != null) audiencePopup.RefreshPerformance();
        RefreshUI();
        StartCoroutine(BeginAfterDelay());
    }

    private IEnumerator BeginAfterDelay()
    {
        SetText(resultText, "준비…");
        yield return new WaitForSeconds(startDelaySeconds);
        SetText(resultText, "");
        playing = true;
    }

    private void Update()
    {
        if (finished) return;

        if (playing)
        {
            if (tickGlobalTimer) GameSession.TickTimer(Time.deltaTime);
            if (autoPlay || DemoMode.AutoPlay) StepAuto(Time.deltaTime);
            else StepMouse();
            if (tickGlobalTimer && GameSession.IsTimeUp && !finished) StartCoroutine(Finish(false, "시간 초과!"));
        }
        RefreshUI();
    }

    // ───── 입력 ─────

    private void StepMouse()
    {
        if (Input.GetMouseButtonDown(0) && ScreenToBoard(Input.mousePosition, out Vector2 down) && board.rect.Contains(down))
        {
            dragging = true;
            dragStart = down;
            ShowTrail(down, down, trailColor);
        }
        else if (dragging && Input.GetMouseButton(0) && ScreenToBoard(Input.mousePosition, out Vector2 now))
        {
            ShowTrail(dragStart, now, trailColor);
        }

        if (dragging && Input.GetMouseButtonUp(0))
        {
            dragging = false;
            if (ScreenToBoard(Input.mousePosition, out Vector2 up)) Judge(dragStart, up);
        }
    }

    /// <summary>자동 플레이: 다음 점선을 살짝 흔들리게 자르고, 정해진 시도에서는 일부러 빗나간다</summary>
    private void StepAuto(float dt)
    {
        autoTimer -= dt;
        if (autoTimer > 0f) return;
        autoTimer = autoPlayInterval;

        int target = guideCut.IndexOf(false);
        if (target < 0) return;

        float offset = autoAttempts == autoPlayMissAttempt
            ? tuning.positionTolerance * 2.5f
            : Random.Range(-0.4f, 0.4f) * tuning.positionTolerance;
        float x = guideXs[target] + offset;
        float h = ingredientRect.rect.height;
        float cy = ingredientRect.anchoredPosition.y;
        autoAttempts++;
        Judge(new Vector2(x - 8f, cy + h / 2f + 40f), new Vector2(x + 8f, cy - h / 2f - 40f));
    }

    private bool ScreenToBoard(Vector2 screen, out Vector2 local) =>
        RectTransformUtility.ScreenPointToLocalPointInRectangle(board, screen, canvasCamera, out local);

    // ───── 판정 ─────

    private void Judge(Vector2 a, Vector2 b)
    {
        float h = ingredientRect.rect.height;
        float cy = ingredientRect.anchoredPosition.y;
        float overlap = Mathf.Min(Mathf.Max(a.y, b.y), cy + h / 2f) - Mathf.Max(Mathf.Min(a.y, b.y), cy - h / 2f);

        // 재료를 충분히 가로지르지 않은 짧은 드래그는 자르기로 치지 않는다 (감점 없음)
        if (overlap < requiredCoverRatio * h)
        {
            FlashTrail(a, b, ignoredColor);
            ShowHint("재료를 위아래로 가로질러 자르세요");
            return;
        }

        float dy = b.y - a.y;
        float t = Mathf.Abs(dy) < 0.01f ? 0.5f : Mathf.Clamp01((cy - a.y) / dy);
        float xMid = Mathf.Lerp(a.x, b.x, t);                        // 재료 가운데 높이에서 칼이 지난 x
        float tilt = Mathf.Abs(b.x - a.x) / Mathf.Max(1f, Mathf.Abs(dy)) * h; // 재료를 지나는 동안 좌우로 벗어난 정도

        int nearest = NearestGuide(xMid, includeCut: true, out float nearestDistance);
        if (nearest >= 0 && guideCut[nearest] && nearestDistance <= tuning.positionTolerance)
        {
            FlashTrail(a, b, ignoredColor);
            ShowHint("이미 자른 곳이에요");
            return;
        }

        int target = NearestGuide(xMid, includeCut: false, out float distance);
        bool success = target >= 0 && distance <= tuning.positionTolerance && tilt <= tuning.tiltTolerance;

        if (success)
        {
            guideCut[target] = true;
            cutsDone++;
            PaintGuide(guideViews[target], cutColor);
            FlashTrail(a, b, cutColor);
            Applause(cutApplausePoints, "깔끔해요! 관객 박수");
            if (cutsDone >= guideXs.Count) StartCoroutine(Finish(true, "성공!"));
        }
        else
        {
            mistakes++;
            FlashTrail(a, b, missColor);
            ShowHint(tilt > tuning.tiltTolerance ? "너무 비스듬해요" : "점선에 맞춰 자르세요");
            Boo(booPoints, "삐끗! 관객 야유");
            if (mistakes >= maxMistakes) StartCoroutine(Finish(false, $"실패… {maxMistakes}번 잘못 잘랐어요"));
        }
    }

    private int NearestGuide(float x, bool includeCut, out float distance)
    {
        int best = -1;
        distance = float.MaxValue;
        for (int i = 0; i < guideXs.Count; i++)
        {
            if (!includeCut && guideCut[i]) continue;
            float d = Mathf.Abs(x - guideXs[i]);
            if (d < distance)
            {
                distance = d;
                best = i;
            }
        }
        return best;
    }

    private IEnumerator Finish(bool success, string message)
    {
        if (finished) yield break;
        finished = true;
        playing = false;
        dragging = false;

        if (success) Applause(successApplausePoints, "완벽해요! 관객 박수");
        GameSession.RecordMinigame(ingredient, MinigameType.Cut, success);
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        SetText(resultText, resultBanner.DetailText(success, message));
        StartCoroutine(resultBanner.Show(success));
        RefreshUI();

        yield return new WaitForSeconds(endDelaySeconds);
        GameScenes.TryLoad(returnSceneName);
    }

    private void Applause(int points, string message)
    {
        if (audiencePopup != null) audiencePopup.Applause(points, message);
        else GameSession.AddApplause(points);
    }

    private void Boo(int points, string message)
    {
        if (audiencePopup != null) audiencePopup.Boo(points, message);
        else GameSession.AddBoo(points);
    }

    // ───── 재료 · 점선 ─────

    private static CutStyle FindCutStyle(Dish dish, Ingredient ingredient)
    {
        foreach (RecipeBook.Step step in RecipeBook.GetSteps(dish, ingredient))
        {
            if (step.Minigame == MinigameType.Cut) return step.Cut;
        }
        return CutStyle.Default;
    }

    /// <summary>재료 너비 대비 점선 위치(0~1). 새우는 머리(왼쪽)·꼬리(오른쪽) 위치</summary>
    private static float[] CutPositions(Ingredient ingredient, CutStyle style)
    {
        if (ingredient == Ingredient.Shrimp)
        {
            return style == CutStyle.HeadAndTail ? new[] { 0.2f, 0.82f } : new[] { 0.22f };
        }

        int count = ingredient switch
        {
            Ingredient.Tomato => 3,
            Ingredient.Lettuce => 3,
            _ => 2
        };
        var positions = new float[count];
        for (int i = 0; i < count; i++) positions[i] = (i + 1f) / (count + 1f);
        return positions;
    }

    private void BuildGuides()
    {
        guideXs.Clear();
        guideCut.Clear();
        guideViews.Clear();
        if (guideTemplate == null || ingredientRect == null) return;

        float width = ingredientRect.rect.width;
        foreach (float p in CutPositions(ingredient, cutStyle))
        {
            float x = ingredientRect.anchoredPosition.x + (p - 0.5f) * width;
            RectTransform view = Instantiate(guideTemplate, guideTemplate.parent);
            view.name = $"Guide {guideViews.Count + 1}";
            view.anchoredPosition = new Vector2(x, ingredientRect.anchoredPosition.y);
            view.gameObject.SetActive(true);
            PaintGuide(view, guideColor);

            guideXs.Add(x);
            guideCut.Add(false);
            guideViews.Add(view);
        }
    }

    private static void PaintGuide(RectTransform view, Color color)
    {
        foreach (Image dash in view.GetComponentsInChildren<Image>(true)) dash.color = color;
    }

    private void ApplyLook()
    {
        if (ingredientImage == null) return;
        if (ingredientLooks != null)
        {
            foreach (IngredientLook look in ingredientLooks)
            {
                if (look != null && look.ingredient == ingredient && look.sprite != null)
                {
                    ingredientImage.sprite = look.sprite;
                    ingredientImage.color = Color.white;
                    ingredientImage.preserveAspect = true;
                    return;
                }
            }
        }
        ingredientImage.color = PlaceholderColor(ingredient);
    }

    private static Color PlaceholderColor(Ingredient ingredient) => ingredient switch
    {
        Ingredient.Tomato => new Color(0.86f, 0.4f, 0.37f),
        Ingredient.Lettuce => new Color(0.56f, 0.78f, 0.42f),
        Ingredient.Fish => new Color(0.62f, 0.72f, 0.82f),
        Ingredient.Shrimp => new Color(0.97f, 0.62f, 0.48f),
        Ingredient.Egg => new Color(0.98f, 0.9f, 0.62f),
        Ingredient.Meat => new Color(0.62f, 0.33f, 0.27f),
        Ingredient.Bun => new Color(0.86f, 0.66f, 0.38f),
        _ => new Color(0.9f, 0.9f, 0.88f)
    };

    private static string TitleFor(Ingredient ingredient, CutStyle style)
    {
        if (ingredient == Ingredient.Shrimp)
        {
            return style == CutStyle.HeadAndTail ? "새우 머리·꼬리 자르기" : "새우 머리 자르기";
        }
        return $"{ingredient.ToKorean()} 자르기";
    }

    // ───── 화면 ─────

    private void ShowTrail(Vector2 a, Vector2 b, Color color)
    {
        if (trail == null) return;
        if (trailRoutine != null)
        {
            StopCoroutine(trailRoutine);
            trailRoutine = null;
        }

        Vector2 d = b - a;
        trail.gameObject.SetActive(true);
        trail.anchoredPosition = (a + b) / 2f;
        trail.sizeDelta = new Vector2(trailThickness, Mathf.Max(trailThickness, d.magnitude));
        trail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg);
        if (trailImage != null) trailImage.color = color;
    }

    private void FlashTrail(Vector2 a, Vector2 b, Color color)
    {
        ShowTrail(a, b, color);
        trailRoutine = StartCoroutine(HideTrailLater());
    }

    private IEnumerator HideTrailLater()
    {
        yield return new WaitForSeconds(0.4f);
        if (trail != null) trail.gameObject.SetActive(false);
        trailRoutine = null;
    }

    private void ShowHint(string message)
    {
        if (resultText == null) return;
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = StartCoroutine(HintRoutine(message));
    }

    private IEnumerator HintRoutine(string message)
    {
        resultText.text = message;
        yield return new WaitForSeconds(1f);
        if (!finished) resultText.text = "";
        hintRoutine = null;
    }

    private void RefreshUI()
    {
        SetText(progressText, $"자른 조각 {cutsDone} / {guideXs.Count}");
        SetText(mistakeText, $"실수 {mistakes} / {maxMistakes} · {maxMistakes}번 잘못 자르면 실패");
        int remaining = Mathf.CeilToInt(GameSession.RemainingTimeSeconds);
        SetText(timerText, string.Format(timerFormat, remaining / 60, remaining % 60));
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}

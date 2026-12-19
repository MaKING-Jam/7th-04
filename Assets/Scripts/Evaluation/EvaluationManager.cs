using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 04-0 심사 컷씬 + 04 평가 화면 (피그마 v2 기준)
/// 1. 컷씬: "심사위원 시식 중…" → 레시피 점수에 따라 맛있게 먹기 / 기침하기
/// 2. 심사 결과: 완성된 요리 + 퀄리티(★), 점수표를 한 줄씩 카운트업
///    (레시피 → 퍼포먼스 → 히든 재료 → 남은 시간 → 총점)
/// 3. 최종 점수에 따라 관객 박수 / 야유
/// 4. 라이벌 비교 "나 OO점 VS 라이벌 OO점 → 승리!/패배"
/// 5. 다시하기(→ 02 대기 화면) / 나가기(→ 01 시작 화면) 버튼 표시
/// 진행 중 클릭이나 스페이스를 누르면 연출을 건너뛴다.
/// </summary>
public class EvaluationManager : MonoBehaviour
{
    [Serializable]
    public class ScoreRow
    {
        public TMP_Text label;
        public TMP_Text value;
    }

    [Serializable]
    public class DishSprite
    {
        public Dish dish;
        [Tooltip("비우면 요리 종류 전체에 사용. 예: 새우초밥")]
        public string recipeName;
        public Sprite sprite;
    }

    [Header("점수 배점")]
    [SerializeField] private ScoreSettings scoreSettings = new ScoreSettings();

    [Header("04-0 심사 컷씬")]
    [SerializeField] private GameObject cutscenePanel;
    [SerializeField] private Image judgeImage;
    [Tooltip("있으면 Eat / Cough 트리거를 보낸다 (없어도 됨)")]
    [SerializeField] private Animator judgeAnimator;
    [SerializeField] private Sprite judgeIdleSprite;
    [SerializeField] private Sprite judgeHappySprite;
    [SerializeField] private Sprite judgeCoughSprite;
    [Tooltip("평가 화면 승패 발표: 내가 이겼을 때 (깃발이 왼쪽 내 요리 쪽)")]
    [SerializeField] private Sprite judgeWinSprite;
    [Tooltip("평가 화면 승패 발표: 라이벌이 이겼을 때 (깃발이 오른쪽)")]
    [SerializeField] private Sprite judgeLoseSprite;
    [SerializeField] private TMP_Text cutsceneTitleText;
    [SerializeField] private TMP_Text judgeLineText;
    [SerializeField] private string tastingTitle = "심사위원 시식 중…";
    [SerializeField] private string goodLine = "\"음~ 훌륭하군!\"";
    [SerializeField] private string badLine = "\"콜록콜록…\"";
    [SerializeField] private float tastingSeconds = 1.5f;
    [SerializeField] private float reactionSeconds = 2f;

    [Header("04 평가 화면")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Image resultJudgeImage;
    [SerializeField] private Image dishImage;
    [SerializeField] private DishSprite[] dishSprites;
    [SerializeField] private TMP_Text dishText;
    [SerializeField] private ScoreRow recipeRow;
    [SerializeField] private ScoreRow performanceRow;
    [SerializeField] private ScoreRow hiddenRow;
    [SerializeField] private ScoreRow timeRow;
    [SerializeField] private TMP_Text totalValueText;
    [SerializeField] private TMP_Text crowdText;
    [SerializeField] private TMP_Text rivalCompareText;
    [SerializeField] private float rowInterval = 0.4f;
    [SerializeField] private float countUpSeconds = 0.6f;

    [Header("색")]
    [SerializeField] private Color highlightColor = new Color(0.95f, 0.48f, 0.17f);
    [SerializeField] private Color positiveColor = new Color(0.18f, 0.6f, 0.33f);
    [SerializeField] private Color negativeColor = new Color(0.85f, 0.25f, 0.2f);

    [Header("관객 반응")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip eatClip;
    [SerializeField] private AudioClip coughClip;
    [SerializeField] private AudioClip applauseClip;
    [SerializeField] private AudioClip booClip;
    [SerializeField] private GameObject applauseEffect;
    [SerializeField] private GameObject booEffect;

    [Header("버튼")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private string retrySceneName = GameScenes.Waiting;
    [SerializeField] private string exitSceneName = GameScenes.Start;

    [Header("테스트")]
    [Tooltip("이 씬만 단독 실행했을 때 샘플 데이터로 채운다")]
    [SerializeField] private bool useSampleDataWhenEmpty = true;

    private bool skipRequested;
    private bool finished;

    public ScoreBreakdown Result { get; private set; }

    private void Awake()
    {
        if (retryButton != null) retryButton.onClick.AddListener(Retry);
        if (exitButton != null) exitButton.onClick.AddListener(Exit);
    }

    private void Start()
    {
        if (!GameSession.HasData && useSampleDataWhenEmpty)
        {
            FillSampleData();
        }

        Result = ScoreCalculator.Calculate(scoreSettings);
        ResetView();
        StartCoroutine(PlaySequence());
    }

    private void Update()
    {
        if (finished) return;
        if (Input.GetMouseButtonDown(0) || GameInput.GetKeyDown(KeyCode.Space))
        {
            skipRequested = true;
        }
    }

    private void ResetView()
    {
        SetActive(cutscenePanel, true);
        SetActive(resultPanel, false);
        SetActive(applauseEffect, false);
        SetActive(booEffect, false);
        if (retryButton != null) retryButton.gameObject.SetActive(false);
        if (exitButton != null) exitButton.gameObject.SetActive(false);

        foreach (ScoreRow row in new[] { recipeRow, performanceRow, hiddenRow, timeRow })
        {
            if (row?.value != null) row.value.text = "";
        }
        SetText(totalValueText, "");
        SetText(crowdText, "");
        SetText(rivalCompareText, "");
        SetText(cutsceneTitleText, tastingTitle);
        SetText(judgeLineText, "");
        SetSprite(judgeImage, judgeIdleSprite);
        SetSprite(resultJudgeImage, judgeIdleSprite);
    }

    private IEnumerator PlaySequence()
    {
        ScoreBreakdown r = Result;

        // 1. 04-0 심사 컷씬
        yield return Wait(tastingSeconds);
        if (r.DishIsGood)
        {
            SetJudge(judgeHappySprite, "Eat", eatClip);
            SetText(judgeLineText, goodLine);
        }
        else
        {
            SetJudge(judgeCoughSprite, "Cough", coughClip);
            SetText(judgeLineText, badLine);
            if (judgeImage != null && !skipRequested) StartCoroutine(Shake(judgeImage.rectTransform, 0.5f, 12f));
        }
        yield return Wait(reactionSeconds);

        // 2. 04 평가 화면
        SetActive(cutscenePanel, false);
        SetActive(resultPanel, true);
        SetSprite(resultJudgeImage, r.DishIsGood ? judgeHappySprite : judgeCoughSprite);
        ShowDish(r);
        yield return Wait(rowInterval);

        string hiddenLabel = r.UsedHiddenIngredients.Count > 0
            ? $"히든 재료 보너스 ({string.Join(", ", r.UsedHiddenIngredients.ConvertAll(i => i.ToKorean()))})"
            : "히든 재료 보너스";
        if (hiddenRow?.label != null) hiddenRow.label.text = hiddenLabel;

        yield return CountUp(recipeRow?.value, r.RecipeScore, true, "");
        yield return Wait(rowInterval);
        yield return CountUp(performanceRow?.value, r.PerformanceScore, true, "");
        yield return Wait(rowInterval);
        yield return CountUp(hiddenRow?.value, r.HiddenBonus, true, "");
        yield return Wait(rowInterval);
        yield return CountUp(timeRow?.value, r.TimeBonus, true, "");
        yield return Wait(rowInterval);
        yield return CountUp(totalValueText, r.Total, false, "점");
        yield return Wait(rowInterval);

        // 3. 관객 반응 (최종 점수 기준)
        if (r.CrowdCheers)
        {
            SetText(crowdText, $"<color=#{Hex(positiveColor)}>관객 반응: 환호와 박수 짝짝짝!</color>");
            SetActive(applauseEffect, true);
            PlayClip(applauseClip);
        }
        else
        {
            SetText(crowdText, $"<color=#{Hex(negativeColor)}>관객 반응: 우우~ 야유가 쏟아진다</color>");
            SetActive(booEffect, true);
            PlayClip(booClip);
        }
        yield return Wait(rowInterval);

        // 4. 라이벌 비교 → 승패가 나오는 순간 심사위원이 깃발을 든다
        yield return CountUpRival(r);
        Sprite verdictSprite = r.Win ? judgeWinSprite : judgeLoseSprite;
        if (verdictSprite != null)
        {
            SetSprite(resultJudgeImage, verdictSprite);
            if (resultJudgeImage != null && !skipRequested) StartCoroutine(Pop(resultJudgeImage.rectTransform, 0.25f));
        }
        yield return Wait(rowInterval);

        // 5. 버튼
        finished = true;
        if (retryButton != null) retryButton.gameObject.SetActive(true);
        if (exitButton != null) exitButton.gameObject.SetActive(true);
    }

    private void ShowDish(ScoreBreakdown r)
    {
        if (dishImage != null && dishSprites != null)
        {
            DishSprite match = null;
            foreach (DishSprite entry in dishSprites)
            {
                if (entry == null || entry.sprite == null || entry.dish != r.MadeDish) continue;
                bool exactName = r.MadeRecipe != null && entry.recipeName == r.MadeRecipe.Name;
                if (exactName || (match == null && string.IsNullOrEmpty(entry.recipeName))) match = entry;
            }
            if (match != null)
            {
                dishImage.sprite = match.sprite;
                dishImage.color = Color.white;
            }
        }

        string stars = new string('★', r.DishQuality) + new string('☆', 3 - r.DishQuality);
        string dishName = r.MadeRecipe?.Name ?? r.MadeDish.ToKorean();
        string line = $"{dishName} · 퀄리티 {stars}";
        if (r.MadeDish != r.TargetDish) line += $"\n(주제: {r.TargetDish.ToKorean()})";
        if (r.ExactRecipe) line += $"\n<color=#{Hex(highlightColor)}>레시피 완벽 일치!</color>";
        SetText(dishText, line);
    }

    private IEnumerator CountUp(TMP_Text text, int target, bool showSign, string suffix)
    {
        if (text == null) yield break;

        float t = 0f;
        while (t < countUpSeconds && !skipRequested)
        {
            t += Time.deltaTime;
            int value = Mathf.RoundToInt(Mathf.Lerp(0, target, t / countUpSeconds));
            text.text = Format(value, showSign) + suffix;
            yield return null;
        }
        text.text = Format(target, showSign) + suffix;
        if (target < 0) text.color = negativeColor;
    }

    private IEnumerator CountUpRival(ScoreBreakdown r)
    {
        if (rivalCompareText == null) yield break;

        string vs = $"<color=#{Hex(highlightColor)}>VS</color>";
        float t = 0f;
        while (t < countUpSeconds && !skipRequested)
        {
            t += Time.deltaTime;
            int value = Mathf.RoundToInt(Mathf.Lerp(0, r.RivalScore, t / countUpSeconds));
            rivalCompareText.text = $"나 {r.Total}점   {vs}   라이벌 {value}점";
            yield return null;
        }

        string verdict = r.Win
            ? $"<color=#{Hex(positiveColor)}>→ 승리!</color>"
            : $"<color=#{Hex(negativeColor)}>→ 패배…</color>";
        rivalCompareText.text = $"나 {r.Total}점   {vs}   라이벌 {r.RivalScore}점   {verdict}";
    }

    private static string Format(int value, bool showSign) => showSign && value > 0 ? $"+{value}" : value.ToString();

    private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);

    private IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds && !skipRequested)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator Pop(RectTransform target, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            target.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private IEnumerator Shake(RectTransform target, float duration, float strength)
    {
        Vector2 origin = target.anchoredPosition;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            target.anchoredPosition = origin + UnityEngine.Random.insideUnitCircle * strength;
            yield return null;
        }
        target.anchoredPosition = origin;
    }

    private void SetJudge(Sprite sprite, string trigger, AudioClip clip)
    {
        SetSprite(judgeImage, sprite);
        if (judgeAnimator != null) judgeAnimator.SetTrigger(trigger);
        PlayClip(clip);
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private static void SetSprite(Image image, Sprite sprite)
    {
        if (image == null || sprite == null) return;
        image.sprite = sprite;
        image.color = Color.white; // 회색 자리표시 색을 지우고 원래 색으로
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }

    /// <summary>다시하기 → 02 대기 화면 (난이도 유지)</summary>
    public void Retry()
    {
        GameSession.StartNewRound(GameSession.Difficulty);
        GameScenes.TryLoad(retrySceneName);
    }

    /// <summary>나가기 → 01 시작 화면</summary>
    public void Exit()
    {
        GameSession.StartNewRound(GameSession.Difficulty);
        GameScenes.TryLoad(exitSceneName);
    }

    /// <summary>평가 씬만 단독으로 테스트할 때 쓰는 가짜 한 판</summary>
    private static void FillSampleData()
    {
        GameSession.StartNewRound(Difficulty.Normal);
        GameSession.TargetDish = Dish.Sushi;
        GameSession.RevealedIngredients.AddRange(new[] { Ingredient.Rice, Ingredient.Fish });
        GameSession.HiddenIngredients.Add(Ingredient.Shrimp);
        foreach (Ingredient ingredient in new[] { Ingredient.Rice, Ingredient.Shrimp })
        {
            GameSession.TrySelectIngredient(ingredient);
        }

        bool[] outcomes = { true, false };
        List<RecipeBook.Step> queue = GameSession.GetCookingQueue();
        for (int i = 0; i < queue.Count; i++)
        {
            GameSession.ReportMinigame(queue[i].Ingredient, queue[i].Minigame, outcomes[i % outcomes.Length]);
        }

        GameSession.TotalTimeSeconds = 180f;
        GameSession.RemainingTimeSeconds = 45f;
    }
}

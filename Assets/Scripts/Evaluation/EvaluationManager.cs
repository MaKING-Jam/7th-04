using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 평가 화면 진행
/// 1. 심사 컷씬: 요리가 좋으면 맛있게 먹고, 나쁘면 기침
/// 2. 점수 항목을 한 줄씩 카운트업 (레시피 → 히든 → 퍼포먼스 → 시간 → 총점)
/// 3. 라이벌 점수와 비교해 승/패 표시
/// 4. 최종 점수에 따라 관객 박수 / 야유 (승패와 별개)
/// 5. 하단에 다시하기 / 나가기 버튼 표시
/// 진행 중 클릭이나 스페이스를 누르면 연출을 건너뛴다.
/// </summary>
public class EvaluationManager : MonoBehaviour
{
    [Header("점수 배점")]
    [SerializeField] private ScoreSettings scoreSettings = new ScoreSettings();

    [Header("심사 컷씬")]
    [SerializeField] private GameObject cutscenePanel;
    [SerializeField] private Image judgeImage;
    [Tooltip("있으면 Eat / Cough 트리거를 보낸다 (없어도 됨)")]
    [SerializeField] private Animator judgeAnimator;
    [SerializeField] private Sprite judgeIdleSprite;
    [SerializeField] private Sprite judgeHappySprite;
    [SerializeField] private Sprite judgeCoughSprite;
    [SerializeField] private TMP_Text judgeLineText;
    [SerializeField] private string tastingLine = "어디 한번 맛을 볼까...";
    [SerializeField] private string goodLine = "음~ 바로 이 맛이야!";
    [SerializeField] private string badLine = "콜록콜록! 이게 무슨 맛이야...";
    [SerializeField] private float tastingSeconds = 1.5f;
    [SerializeField] private float reactionSeconds = 2f;

    [Header("평가 패널")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text dishText;
    [SerializeField] private TMP_Text recipeScoreText;
    [SerializeField] private TMP_Text hiddenBonusText;
    [SerializeField] private TMP_Text performanceText;
    [SerializeField] private TMP_Text timeBonusText;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private TMP_Text rivalText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private float rowInterval = 0.5f;
    [SerializeField] private float countUpSeconds = 0.6f;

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
    [Tooltip("다시하기로 갈 씬 이름. 비우면 Build Settings의 0번 씬(시작 화면)")]
    [SerializeField] private string retrySceneName = "";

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
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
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

        foreach (TMP_Text text in new[] { dishText, recipeScoreText, hiddenBonusText, performanceText, timeBonusText, totalText, rivalText, resultText })
        {
            if (text != null) text.text = "";
        }
        if (judgeImage != null && judgeIdleSprite != null) judgeImage.sprite = judgeIdleSprite;
    }

    private IEnumerator PlaySequence()
    {
        ScoreBreakdown r = Result;

        // 1. 심사 컷씬
        SetText(judgeLineText, tastingLine);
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

        // 2. 점수 항목
        SetActive(cutscenePanel, false);
        SetActive(resultPanel, true);

        SetText(dishText, DishLine(r));
        yield return Wait(rowInterval);

        string recipeLabel = r.ExactRecipe ? "레시피 점수 (레시피 완벽 일치!)" : "레시피 점수";
        yield return CountUp(recipeScoreText, recipeLabel, r.RecipeScore, false);
        yield return Wait(rowInterval);

        string hiddenLabel = r.UsedHiddenIngredients.Count > 0
            ? $"히든 재료 보너스 ({string.Join(", ", r.UsedHiddenIngredients.ConvertAll(i => i.ToKorean()))})"
            : "히든 재료 보너스";
        yield return CountUp(hiddenBonusText, hiddenLabel, r.HiddenBonus, true);
        yield return Wait(rowInterval);

        yield return CountUp(performanceText, "퍼포먼스 점수", r.PerformanceScore, true);
        yield return Wait(rowInterval);

        yield return CountUp(timeBonusText, "시간 보너스", r.TimeBonus, true);
        yield return Wait(rowInterval);

        yield return CountUp(totalText, "총점", r.Total, false);
        yield return Wait(rowInterval);

        // 3. 라이벌 비교
        yield return CountUp(rivalText, $"라이벌 점수 (난이도 {GameSession.Difficulty.ToKorean()})", r.RivalScore, false);
        yield return Wait(rowInterval);

        SetText(resultText, r.Win ? "승리!" : "패배...");

        // 4. 관객 반응 (최종 점수 기준)
        if (r.CrowdCheers)
        {
            SetActive(applauseEffect, true);
            PlayClip(applauseClip);
        }
        else
        {
            SetActive(booEffect, true);
            PlayClip(booClip);
        }
        yield return Wait(rowInterval);

        // 5. 버튼
        finished = true;
        if (retryButton != null) retryButton.gameObject.SetActive(true);
        if (exitButton != null) exitButton.gameObject.SetActive(true);
    }

    private static string DishLine(ScoreBreakdown r)
    {
        if (r.MadeDish == r.TargetDish && r.MadeDish != Dish.None)
        {
            return $"완성한 요리: {r.MadeDish.ToKorean()}";
        }
        return $"완성한 요리: {r.MadeDish.ToKorean()}  (주제: {r.TargetDish.ToKorean()})";
    }

    private IEnumerator CountUp(TMP_Text text, string label, int target, bool showSign)
    {
        if (text == null) yield break;

        float t = 0f;
        while (t < countUpSeconds && !skipRequested)
        {
            t += Time.deltaTime;
            int value = Mathf.RoundToInt(Mathf.Lerp(0, target, t / countUpSeconds));
            text.text = $"{label}   {Format(value, showSign)}";
            yield return null;
        }
        text.text = $"{label}   {Format(target, showSign)}";
    }

    private static string Format(int value, bool showSign) => showSign && value > 0 ? $"+{value}" : value.ToString();

    private IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds && !skipRequested)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator Shake(RectTransform target, float duration, float strength)
    {
        Vector2 origin = target.anchoredPosition;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            target.anchoredPosition = origin + Random.insideUnitCircle * strength;
            yield return null;
        }
        target.anchoredPosition = origin;
    }

    private void SetJudge(Sprite sprite, string trigger, AudioClip clip)
    {
        if (judgeImage != null && sprite != null) judgeImage.sprite = sprite;
        if (judgeAnimator != null) judgeAnimator.SetTrigger(trigger);
        PlayClip(clip);
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null) target.SetActive(active);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }

    public void Retry()
    {
        GameSession.StartNewRound(GameSession.Difficulty);
        if (string.IsNullOrEmpty(retrySceneName)) SceneManager.LoadScene(0);
        else SceneManager.LoadScene(retrySceneName);
    }

    public void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>평가 씬만 단독으로 테스트할 때 쓰는 가짜 한 판</summary>
    private static void FillSampleData()
    {
        GameSession.StartNewRound(Difficulty.Normal);
        GameSession.TargetDish = Dish.Sushi;
        GameSession.RevealedIngredients.AddRange(new[] { Ingredient.Rice, Ingredient.Fish });
        GameSession.HiddenIngredients.Add(Ingredient.Egg);
        foreach (Ingredient ingredient in new[] { Ingredient.Rice, Ingredient.Fish, Ingredient.Egg, Ingredient.Tomato })
        {
            GameSession.TrySelectIngredient(ingredient);
        }

        bool[] outcomes = { true, true, true, false };
        List<RecipeBook.Step> queue = GameSession.GetCookingQueue();
        for (int i = 0; i < queue.Count; i++)
        {
            GameSession.ReportMinigame(queue[i].Ingredient, queue[i].Minigame, outcomes[i % outcomes.Length]);
        }

        GameSession.TotalTimeSeconds = 180f;
        GameSession.RemainingTimeSeconds = 45f;
    }
}

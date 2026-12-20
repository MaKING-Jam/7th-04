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
    [Header("시간 초과 (전역 7분 타이머 종료)")]
    [SerializeField] private string timeUpTitle = "시간 종료!";
    [SerializeField] private string timeUpLine = "\"시간이 다 됐는데… 요리가 없잖아!\"";
    [SerializeField] private string timeUpDishLine = "시간 초과 · 요리를 완성하지 못했어요\n<size=80%>모든 점수 0점 처리</size>";
    [Tooltip("시간 초과일 때 요리 사진 칸에 보여 줄 망한 요리 그림")]
    [SerializeField] private Sprite timeUpDishSprite;
    [SerializeField] private float tastingSeconds = 1.5f;
    [SerializeField] private float reactionSeconds = 2f;

    [Header("미완성 요리 (재료 누락)")]
    [Tooltip("레시피 재료를 빼먹었을 때 보여 줄 엉망 음식 그림 (정체불명 그림과 분리)")]
    [SerializeField] private Sprite incompleteDishSprite;
    [SerializeField] private string incompleteDishLine = "미완성 요리 · 재료가 빠졌어요!";

    [Header("04-1 결과 발표 (스포트라이트)")]
    [Tooltip("무대 왼쪽 = 나(유리), 오른쪽 = 라이벌(최구)")]
    [SerializeField] private Image playerChefImage;
    [SerializeField] private Image rivalChefImage;
    [SerializeField] private Sprite playerWaitSprite;
    [SerializeField] private Sprite playerWinSprite;
    [SerializeField] private Sprite playerLoseSprite;
    [SerializeField] private Sprite rivalWaitSprite;
    [SerializeField] private Sprite rivalWinSprite;
    [SerializeField] private Sprite rivalLoseSprite;
    [Tooltip("위쪽 가운데가 피벗인 스포트라이트. x만 움직인다")]
    [SerializeField] private RectTransform spotlight;
    [Tooltip("발표 중 무대를 어둡게 하는 검은 막")]
    [SerializeField] private Image stageDim;
    [SerializeField, Range(0f, 1f)] private float stageDimAlpha = 0.45f;
    [SerializeField] private string announceTitle = "결과 발표!";
    [SerializeField] private string winTitle = "승리!";
    [SerializeField] private string loseTitle = "패배…";
    [Tooltip("스포트라이트가 좌우로 오가는 횟수 (마지막에 승자에게 멈춤)")]
    [SerializeField] private int sweepPasses = 8;
    [Tooltip("빠르게 오갈 때 한 번 건너가는 시간(초)")]
    [SerializeField] private float sweepPassSeconds = 0.2f;
    [Tooltip("마지막 한 번(승자에게 멈출 때) 건너가는 시간(초)")]
    [SerializeField] private float finalPassSeconds = 0.7f;
    [SerializeField] private float verdictHoldSeconds = 2.2f;
    [Tooltip("승패가 나올 때 뜨는 관객 그림 (환호/야유)")]
    [SerializeField] private Image verdictCrowdImage;
    [SerializeField] private Sprite crowdCheerSprite;
    [SerializeField] private Sprite crowdBooSprite;

    [Header("화면 전환")]
    [Tooltip("결과 발표 → 점수 화면으로 넘어갈 때 어두워졌다 밝아지는 검은 막")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeSeconds = 0.35f;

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
    [Tooltip("다시하기: \"게임 시작\" 버튼이 있는 첫 화면으로")]
    [SerializeField] private string restartSceneName = GameScenes.Start;

    [Header("테스트")]
    [Tooltip("이 씬만 단독 실행했을 때 샘플 데이터로 채운다")]
    [SerializeField] private bool useSampleDataWhenEmpty = true;

    private bool skipRequested;
    private bool finished;

    public ScoreBreakdown Result { get; private set; }

    /// <summary>점수 화면 연출이 끝나 버튼까지 나왔는지 (데모 녹화가 끝을 알 때 쓴다)</summary>
    public bool IsFinished => finished;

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
        if (Result.TimedOut) SetText(cutsceneTitleText, timeUpTitle);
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
        SetSprite(playerChefImage, playerWaitSprite);
        SetSprite(rivalChefImage, rivalWaitSprite);
        if (spotlight != null) spotlight.gameObject.SetActive(false);
        SetAlpha(stageDim, 0f);
        SetAlpha(fadeImage, 0f);
        SetActive(verdictCrowdImage != null ? verdictCrowdImage.gameObject : null, false);
    }

    private IEnumerator PlaySequence()
    {
        ScoreBreakdown r = Result;

        // 1. 04-0 심사 컷씬 (심사위원 시식 ~ 스포트라이트 판정까지 드럼롤)
        SoundFx.PlayLoop(SoundFx.DrumRoll);
        yield return Wait(tastingSeconds);
        if (r.TimedOut)
        {
            // 완성된 요리가 없다: 심사위원이 당황(기침 포즈)하고 바로 결과 발표로
            SetJudge(judgeCoughSprite, "Cough", coughClip);
            SetText(judgeLineText, timeUpLine);
            if (judgeImage != null && !skipRequested) StartCoroutine(Shake(judgeImage.rectTransform, 0.5f, 12f));
        }
        else if (r.DishIsGood)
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

        // 2. 04-1 결과 발표: 무대가 어두워지고 스포트라이트가 좌우로 오가다 승자에게 멈춘다
        yield return AnnounceWinner(r);

        // 3. 화면 전환 → 04 점수 화면 (승자는 이미 발표됐으니 심사위원 깃발부터 보여 준다)
        yield return Fade(0f, 1f);
        SetActive(cutscenePanel, false);
        SetActive(resultPanel, true);
        Sprite verdictSprite = r.Win ? judgeWinSprite : judgeLoseSprite;
        SetSprite(resultJudgeImage, verdictSprite != null ? verdictSprite : (r.DishIsGood ? judgeHappySprite : judgeCoughSprite));
        yield return Fade(1f, 0f);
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
            SetText(crowdText, $"<color=#{Hex(positiveColor)}>관객 반응: 환호와 박수!</color>");
            SetActive(applauseEffect, true);
            PlayCrowd(true);
        }
        else
        {
            SetText(crowdText, $"<color=#{Hex(negativeColor)}>관객 반응: 우우~ 야유가 쏟아진다</color>");
            SetActive(booEffect, true);
            PlayCrowd(false);
        }
        yield return Wait(rowInterval);

        // 4. 라이벌 점수 비교
        yield return CountUpRival(r);
        yield return Wait(rowInterval);

        // 5. 버튼
        finished = true;
        if (retryButton != null) retryButton.gameObject.SetActive(true);
        if (exitButton != null) exitButton.gameObject.SetActive(true);
    }

    /// <summary>스포트라이트가 나 ↔ 라이벌을 빠르게 오가다가 마지막에 느려지며 승자에게 멈춘다</summary>
    private IEnumerator AnnounceWinner(ScoreBreakdown r)
    {
        SetText(cutsceneTitleText, announceTitle);
        SetText(judgeLineText, "");

        float playerX = playerChefImage != null ? playerChefImage.rectTransform.anchoredPosition.x : -600f;
        float rivalX = rivalChefImage != null ? rivalChefImage.rectTransform.anchoredPosition.x : 600f;
        float winnerX = r.Win ? playerX : rivalX;

        // 무대 어둡게
        float t = 0f;
        while (t < 0.3f && !skipRequested)
        {
            t += Time.deltaTime;
            SetAlpha(stageDim, Mathf.Lerp(0f, stageDimAlpha, t / 0.3f));
            yield return null;
        }
        SetAlpha(stageDim, stageDimAlpha);

        if (spotlight != null)
        {
            // 나에게서 시작해 번갈아 건너간다. 마지막 칸이 승자가 되도록 횟수의 짝/홀을 맞춘다
            int passes = Mathf.Max(3, sweepPasses);
            bool endsOnRival = passes % 2 == 1;
            if (endsOnRival == r.Win) passes++;

            spotlight.gameObject.SetActive(true);
            float from = playerX;
            SetSpotlightX(from);
            for (int i = 0; i < passes && !skipRequested; i++)
            {
                float to = from == playerX ? rivalX : playerX;
                bool last = i == passes - 1;
                float seconds = last ? finalPassSeconds : (i == passes - 2 ? sweepPassSeconds * 1.8f : sweepPassSeconds);
                float e = 0f;
                while (e < seconds && !skipRequested)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / seconds);
                    k = last ? 1f - (1f - k) * (1f - k) * (1f - k) : Mathf.SmoothStep(0f, 1f, k); // 마지막은 끝에서 천천히
                    SetSpotlightX(Mathf.Lerp(from, to, k));
                    yield return null;
                }
                from = to;
            }
            SetSpotlightX(winnerX);
        }

        // 승패 그림 · 제목 · 관객 반응
        SoundFx.StopLoop(0.2f); // 스포트라이트가 승자에게 멈추면 드럼롤 끝
        SetSprite(playerChefImage, r.Win ? playerWinSprite : playerLoseSprite);
        SetSprite(rivalChefImage, r.Win ? rivalLoseSprite : rivalWinSprite);
        SetText(cutsceneTitleText, r.Win
            ? $"<color=#{Hex(highlightColor)}>{winTitle}</color>"
            : $"<color=#{Hex(negativeColor)}>{loseTitle}</color>");
        Image winner = r.Win ? playerChefImage : rivalChefImage;
        if (winner != null && !skipRequested) StartCoroutine(Pop(winner.rectTransform, 0.3f));
        if (verdictCrowdImage != null)
        {
            Sprite crowd = r.Win ? crowdCheerSprite : crowdBooSprite;
            if (crowd != null)
            {
                verdictCrowdImage.sprite = crowd;
                verdictCrowdImage.gameObject.SetActive(true);
                if (!skipRequested) StartCoroutine(Pop(verdictCrowdImage.rectTransform, 0.25f));
            }
        }
        PlayCrowd(r.Win);

        skipRequested = false; // 발표 화면을 건너뛰어도 승패는 잠깐 보여 준다
        yield return Wait(verdictHoldSeconds);
    }

    private void SetSpotlightX(float x)
    {
        if (spotlight != null) spotlight.anchoredPosition = new Vector2(x, spotlight.anchoredPosition.y);
    }

    private IEnumerator Fade(float from, float to)
    {
        if (fadeImage == null) yield break;
        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.deltaTime;
            SetAlpha(fadeImage, Mathf.Lerp(from, to, t / fadeSeconds));
            yield return null;
        }
        SetAlpha(fadeImage, to);
    }

    private static void SetAlpha(Image image, float alpha)
    {
        if (image == null) return;
        Color c = image.color;
        image.color = new Color(c.r, c.g, c.b, alpha);
        image.raycastTarget = false;
    }

    private void ShowDish(ScoreBreakdown r)
    {
        if (r.TimedOut)
        {
            if (dishImage != null && timeUpDishSprite != null)
            {
                dishImage.sprite = timeUpDishSprite;
                dishImage.color = Color.white;
                dishImage.preserveAspect = true;
                SetText(dishText, "");
                return;
            }
            SetText(dishText, timeUpDishLine);
            return;
        }

        

        // 1) 재료를 빼먹은 미완성 요리 (완성 요리/정체불명과 분리)
        if (r.IncompleteDish)
        {
            if (dishImage != null)
            {
                Sprite targetSprite = incompleteDishSprite != null ? incompleteDishSprite : timeUpDishSprite;
                if (targetSprite != null)
                {
                    dishImage.sprite = targetSprite;
                    dishImage.color = Color.white;
                    dishImage.preserveAspect = true;
                }
            }

            string missing = r.MissingIngredients.Count > 0
                ? string.Join(", ", r.MissingIngredients.ConvertAll(i =>
                    GameSession.UncookedIngredients.Contains(i) ? $"{i.ToKorean()}(조리 안 함)" : i.ToKorean()))
                : "일부 재료";
            string line = $"{incompleteDishLine}\n<color=#{Hex(negativeColor)}>빠진 재료: {missing}</color>";
            if (r.WrongIngredients.Count > 0)
            {
                string wrong = string.Join(", ", r.WrongIngredients.ConvertAll(i => i.ToKorean()));
                line += $"\n<color=#{Hex(negativeColor)}>엉뚱한 재료: {wrong} (−{scoreSettings.wrongIngredientPenalty}점씩)</color>";
            }

            if (r.IncompletePenalty > 0)
            {
                line += $"\n<color=#{Hex(negativeColor)}>미완성 감점: −{r.IncompletePenalty}점</color>";
            }
            line += OffThemeLine(r);
            SetText(dishText, line);
            return;
        }

        // 2) 레시피 없는 정체불명 요리
        if (r.MysteryDish)
        {
            if (dishImage != null && timeUpDishSprite != null)
            {
                dishImage.sprite = timeUpDishSprite;
                dishImage.color = Color.white;
                dishImage.preserveAspect = true;
            }

            string line = "정체불명의 요리 · 레시피에 없는 조합이에요";
            if (r.WrongIngredients.Count > 0)
            {
                string wrong = string.Join(", ", r.WrongIngredients.ConvertAll(i => i.ToKorean()));
                line += $"\n<color=#{Hex(negativeColor)}>엉뚱한 재료: {wrong} (−{scoreSettings.wrongIngredientPenalty}점씩)</color>";
            }
            line += OffThemeLine(r);
            SetText(dishText, line);
            return;
        }

        // 3) 완성된 요리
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
                dishImage.preserveAspect = true;
            }
        }

        string stars = new string('★', r.DishQuality) + new string('☆', 3 - r.DishQuality);
        string dishName = r.MadeRecipe?.Name ?? r.MadeDish.ToKorean();
        string lineOk = $"{dishName} · 퀄리티 {stars}";
        if (r.MadeDish != r.TargetDish) lineOk += $"\n(주제: {r.TargetDish.ToKorean()})";
        if (r.ExactRecipe) lineOk += $"\n<color=#{Hex(highlightColor)}>레시피 완벽 일치!</color>";
        if (r.WrongIngredients.Count > 0)
        {
            string wrong = string.Join(", ", r.WrongIngredients.ConvertAll(i => i.ToKorean()));
            lineOk += $"\n<color=#{Hex(negativeColor)}>엉뚱한 재료: {wrong} (−{scoreSettings.wrongIngredientPenalty}점씩)</color>";
        }
        lineOk += OffThemeLine(r);
        SetText(dishText, lineOk);
    }

    /// <summary>주제와 다른 요리 감점 안내 한 줄 (해당 없으면 빈 문자열)</summary>
    private string OffThemeLine(ScoreBreakdown r) =>
        r.OffThemePenalty > 0 ? $"\n<color=#{Hex(negativeColor)}>주제와 다른 요리: −{r.OffThemePenalty}점</color>" : "";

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

    /// <summary>관객 박수/야유: 씬에 연결된 소리가 있으면 그것, 없으면 공용 효과음(cheer / boo)</summary>
    private void PlayCrowd(bool cheer)
    {
        AudioClip clip = cheer ? applauseClip : booClip;
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        else SoundFx.Play(cheer ? SoundFx.Cheer : SoundFx.Boo);
    }

    private void OnDisable()
    {
        SoundFx.StopLoop(0f); // 다시하기·나가기 등으로 씬을 떠나면 드럼롤 정지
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

    /// <summary>다시하기 → "게임 시작" 버튼이 있는 첫 화면 (01-1_Title). 한 판의 기록과 전역 타이머를 처음 상태로</summary>
    public void Retry()
    {
        GameSession.StartNewRound(GameSession.Difficulty);
        GameSessionManager session = GameSessionManager.Instance;
        if (session != null)
        {
            session.StopGlobalTimer();
            session.remainingSeconds = session.totalDurationSeconds;
        }
        GameScenes.TryLoad(restartSceneName);
    }

    /// <summary>나가기 → 게임 종료 (에디터에서는 재생 정지)</summary>
    public void Exit()
    {
        GameScenes.QuitGame();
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

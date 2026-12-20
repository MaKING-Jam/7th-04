using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class WaitingScreenManager : MonoBehaviour
{
    public static MinigameType? PendingMinigameType { get; set; }

    // 선택한 재료를 다음 미니게임 씬에서도 사용할 수 있도록 보관
    public static Ingredient? PendingIngredient { get; private set; }

    [Serializable]
    public struct IngredientSpriteEntry
    {
        public Ingredient ingredient;
        public Sprite sprite;
    }

    [Header("무대 / 대결 셰프 2명 / 관중")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image crowdImage;
    [SerializeField] private Image leftChefImage;
    [SerializeField] private Image rightChefImage;

    [Header("상단 주제 & 타이머 & 레시피북")]
    [SerializeField] private TextMeshProUGUI themeText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private Image timerBarFillImage;
    [SerializeField] private float roundDurationSeconds = 300f; // 기본 5분
    [SerializeField] private Button recipeBookButton;
    [SerializeField] private RecipeBookPopup recipeBookPopup;

    [Header("재료 10종 버튼 & 스프라이트")]
    [SerializeField] private IngredientButton[] ingredientButtons;
    [SerializeField] private IngredientSpriteEntry[] ingredientSprites;

    [Header("조리 도구 4종")]
    [SerializeField] private Button cutToolButton;
    [SerializeField] private Button stirFryToolButton;
    [SerializeField] private Button deepFryToolButton;
    [SerializeField] private Button boilToolButton;

    [Header("조리 도구 클릭 이미지")]
    [SerializeField] private Sprite cutToolClickedSprite;
    [SerializeField] private Sprite stirFryToolClickedSprite;
    [SerializeField] private Sprite deepFryToolClickedSprite;
    [SerializeField] private Sprite boilToolClickedSprite;
    [SerializeField, Min(0f)] private float toolClickPreviewSeconds = 0.25f;

    [Header("하단 접시 이미지")]
    [SerializeField] private Image plateImage;
    [SerializeField] private Sprite plateBeforeCookingSprite;
    [SerializeField] private Sprite plateAfterCookingSprite;

    [Header("하단 선택 상태 & 요리 제출")]
    [SerializeField] private TextMeshProUGUI selectedSummaryText;
    [SerializeField] private TextMeshProUGUI noticeText;
    [SerializeField] private Button submitCookingButton;

    [Header("씬 이름 (Build Settings 등록, 실제 씬 파일 이름과 같아야 함)")]
    [SerializeField] private string judgingSceneName = GameScenes.Evaluation;
    [SerializeField] private string cutSceneName = GameScenes.CutMinigame;
    [SerializeField] private string stirFrySceneName = GameScenes.StirFryMinigame;
    [SerializeField] private string deepFrySceneName = GameScenes.FryingMinigame;
    [SerializeField] private string boilSceneName = GameScenes.BoilMinigame;

    private static readonly Ingredient[] AllTenIngredients =
    {
        Ingredient.SpaghettiNoodle,
        Ingredient.Rice,
        Ingredient.Meat,
        Ingredient.Tomato,
        Ingredient.Lettuce,
        Ingredient.Bun,
        Ingredient.Egg,
        Ingredient.Fish,
        Ingredient.Shrimp,
        Ingredient.TomatoSauce,
    };

    private Dictionary<Ingredient, Sprite> spriteLookup;
    private Ingredient? selectedIngredient;

    private float remainingTimeSeconds;
    private float activeDurationSeconds;
    private bool isTimerRunning;
    private bool isSubmitted;
    private bool isLaunchingMinigame;

    private bool HasSingleSelection => selectedIngredient.HasValue;

    /// <summary>미니게임으로 조리를 마쳤거나 요리에 넣기로 한 재료 (점수 계산에 쓰는 GameSession.SelectedIngredients)</summary>
    private static List<Ingredient> CookedIngredients => GameSession.SelectedIngredients;

    /// <summary>요리 제출이 가능한지: 조리(또는 손질 없이 넣기)를 마친 재료가 1개 이상 있어야 한다.
    /// 고르기만 하고 조리하지 않은 재료는 요리에 들어가지 않는다</summary>
    private bool CanSubmit => CookedIngredients.Count > 0;

    // 조리 도구 버튼을 회색으로 만들기 전 원래 색 (다시 켤 때 되돌림)
    private readonly Dictionary<Image, Color> toolOriginalColors = new Dictionary<Image, Color>();
    private static readonly Color ToolDisabledTint = new Color(0.45f, 0.45f, 0.45f, 1f);

    /// <summary>이 재료를 지금까지 몇 번 손질했는지 (새우처럼 자르기 → 튀기기 2단계인 재료가 있어서 센다)</summary>
    private static int DoneSteps(Ingredient ingredient)
    {
        int count = 0;
        foreach (MinigameResult result in GameSession.MinigameResults)
        {
            if (result.Ingredient == ingredient) count++;
        }
        return count;
    }

    /// <summary>
    /// 고른 재료로 지금 할 수 있는 조리법 (주제 요리 레시피 기준, RecipeBook.GetSteps).
    /// 손질이 없는 재료(번)거나 손질을 다 끝낸 재료면 null
    /// </summary>
    private static MinigameType? NextStep(Ingredient ingredient)
    {
        IReadOnlyList<RecipeBook.Step> steps = RecipeBook.GetSteps(GameSession.TargetDish, ingredient);
        int done = DoneSteps(ingredient);
        return done < steps.Count ? steps[done].Minigame : (MinigameType?)null;
    }

    private void Start()
    {
        if (GameSession.TargetDish == Dish.None)
        {
            GameSession.StartNewRound(GameSession.Difficulty);
            GameSession.SetupTheme();
        }

        // 미니게임에서 돌아왔을 때도 이미 조리한 재료(GameSession.SelectedIngredients)는 유지한다.
        // 새 판이 시작될 때는 GameSession.StartNewRound가 비워 준다 (GlobalTimeUp이 전역 타이머 시작을 보고 호출).
        selectedIngredient = null;
        PendingMinigameType = null;
        PendingIngredient = null;
        GameSession.CurrentIngredient = null;

        InitTimer(roundDurationSeconds);

        BuildSpriteLookup();
        recipeBookPopup?.SetIngredientSpriteMap(spriteLookup);

        BindEvents();
        InitIngredientShelf();
        RefreshAll();
        RefreshPlateSprite();
    }

    private void Update()
    {
        // 전역 7분 타이머가 있으면 그 시간을 보여 주고, 시간 종료 처리는 GlobalTimeUp에 맡긴다
        GameSessionManager session = GameSessionManager.Instance;
        if (session != null)
        {
            remainingTimeSeconds = session.remainingSeconds;
            activeDurationSeconds = Mathf.Max(1f, session.totalDurationSeconds);
            RefreshTimerUI();
            return;
        }

        // 로비 씬만 단독으로 실행했을 때(전역 타이머 없음)는 로비 자체 타이머로 동작
        if (isTimerRunning && !isSubmitted)
        {
            remainingTimeSeconds = Mathf.Max(0f, remainingTimeSeconds - Time.deltaTime);

            if (remainingTimeSeconds <= 0f)
            {
                isTimerRunning = false;
                OnTimeExpired();
            }
        }

        RefreshTimerUI();
    }

    private void InitTimer(float durationSeconds)
    {
        activeDurationSeconds = Mathf.Max(1f, durationSeconds);
        remainingTimeSeconds = activeDurationSeconds;
        isTimerRunning = true;
        isSubmitted = false;
        RefreshTimerUI();
    }

    private void RefreshTimerUI()
    {
        float remain = Mathf.Max(0f, remainingTimeSeconds);

        if (timerText != null)
        {
            int sec = Mathf.CeilToInt(remain);
            timerText.text = $"{sec / 60:00}:{sec % 60:00}";
        }

        if (timerBarFillImage != null)
        {
            timerBarFillImage.fillAmount = Mathf.Clamp01(remain / activeDurationSeconds);
        }
    }

    private void OnTimeExpired()
    {
        SetNotice("시간이 종료되어 자동으로 심사로 넘어갑니다.");
        SubmitAndMoveToJudging();
    }

    private void BuildSpriteLookup()
    {
        spriteLookup = new Dictionary<Ingredient, Sprite>();
        if (ingredientSprites == null) return;

        foreach (var entry in ingredientSprites)
        {
            if (entry.sprite != null)
                spriteLookup[entry.ingredient] = entry.sprite;
        }
    }

    private void BindEvents()
    {
        // 레시피북은 기존 RecipeBookPopup 구현을 그대로 사용
        recipeBookButton?.onClick.AddListener(() => recipeBookPopup?.Open());
        submitCookingButton?.onClick.AddListener(OnSubmitCookingClicked);

        cutToolButton?.onClick.AddListener(() => OnToolClicked(
            MinigameType.Cut, cutSceneName, cutToolButton, cutToolClickedSprite));
        stirFryToolButton?.onClick.AddListener(() => OnToolClicked(
            MinigameType.StirFry, stirFrySceneName, stirFryToolButton, stirFryToolClickedSprite));
        deepFryToolButton?.onClick.AddListener(() => OnToolClicked(
            MinigameType.DeepFry, deepFrySceneName, deepFryToolButton, deepFryToolClickedSprite));
        boilToolButton?.onClick.AddListener(() => OnToolClicked(
            MinigameType.Boil, boilSceneName, boilToolButton, boilToolClickedSprite));
    }

    private void InitIngredientShelf()
    {
        if (ingredientButtons == null) return;

        int count = Mathf.Min(ingredientButtons.Length, AllTenIngredients.Length);
        for (int i = 0; i < count; i++)
        {
            IngredientButton btn = ingredientButtons[i];
            if (btn == null) continue;

            Ingredient ing = AllTenIngredients[i];
            spriteLookup.TryGetValue(ing, out Sprite icon);
            btn.Init(ing, icon, OnIngredientClicked);
        }
    }

    private void RefreshAll()
    {
        RefreshHeader();
        RefreshSelectionUI();
    }

    private void RefreshPlateSprite()
    {
        if (plateImage == null) return;

        bool hasCooked = GameSession.MinigameResults.Count > 0;

        plateImage.sprite = hasCooked
            ? plateAfterCookingSprite
            : plateBeforeCookingSprite;
    }

    private void RefreshHeader()
    {
        if (themeText != null)
        {
            string hint = RecipeBook.GetThemeHint(GameSession.TargetDish);
            themeText.text = string.IsNullOrEmpty(hint)
                ? $"주제: {GameSession.TargetDish.ToKorean()}"
                : $"주제: {hint}";
        }
    }

    private void ClearSessionSelection()
    {
        var currentList = new List<Ingredient>(GameSession.SelectedIngredients);
        foreach (Ingredient existing in currentList)
            GameSession.DeselectIngredient(existing);

        selectedIngredient = null;
    }

    private void OnIngredientClicked(Ingredient ingredient)
    {
        if (isSubmitted) return;

        // 재료 칸 선택은 "다음에 조리할 재료" 1개만 고르는 것. 조리한 재료 목록은 건드리지 않는다
        if (selectedIngredient.HasValue && selectedIngredient.Value == ingredient)
        {
            selectedIngredient = null;
            SetNotice(string.Empty);
        }
        else
        {
            selectedIngredient = ingredient;
            bool hasSteps = RecipeBook.GetSteps(GameSession.TargetDish, ingredient).Count > 0;
            if (!hasSteps)
            {
                // 번처럼 손질 없이 넣는 재료는 고르면 바로 요리에 들어간다
                if (!CookedIngredients.Contains(ingredient) && GameSession.TrySelectIngredient(ingredient))
                    SetNotice($"{ingredient.ToKorean()}은(는) 손질 없이 요리에 넣었어요.");
                else
                    SetNotice($"{ingredient.ToKorean()}은(는) 이미 요리에 들어가 있어요.");
            }
            else if (NextStep(ingredient) == null)
            {
                SetNotice($"{ingredient.ToKorean()}은(는) 손질을 모두 마쳤어요.");
            }
            else
            {
                SetNotice(string.Empty);
            }
        }

        RefreshSelectionUI();
    }

    private void OnToolClicked(MinigameType toolType, string sceneName, Button clickedButton, Sprite clickedSprite)
    {
        if (isSubmitted || isLaunchingMinigame) return;

        if (!HasSingleSelection)
        {
            SetNotice("먼저 조리할 재료 1개를 선택하세요.");
            return;
        }

        Ingredient ingredient = selectedIngredient.Value;
        if (NextStep(ingredient) != toolType)
        {
            SetNotice($"{ingredient.ToKorean()}에는 쓸 수 없는 조리법이에요.");
            return;
        }
        if (!CookedIngredients.Contains(ingredient) && !GameSession.TrySelectIngredient(ingredient))
        {
            SetNotice($"재료는 최대 {GameSession.MaxSelectedIngredients}개까지 쓸 수 있어요.");
            return;
        }

        // 씬 이름이 잘못된 경우에는 버튼 이미지나 실행 상태를 변경하지 않는다.
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SetNotice($"Build Settings에 '{sceneName}' 씬이 없습니다.");
            return;
        }

        // 선택 재료와 도구 종류를 저장해 씬 전환 후에도 유지 (미니게임은 GameSession.CurrentIngredient를 읽는다)
        PendingIngredient = ingredient;
        PendingMinigameType = toolType;
        GameSession.CurrentIngredient = ingredient;

        // 클릭한 버튼의 스프라이트를 잠깐 보여 준 다음 미니게임 씬으로 이동한다.
        isLaunchingMinigame = true;
        Image buttonImage = clickedButton != null ? clickedButton.image : null;
        if (buttonImage != null && clickedSprite != null)
            buttonImage.sprite = clickedSprite;
        else if (clickedSprite == null)
            Debug.LogWarning($"{toolType} 클릭 스프라이트가 Inspector에 연결되지 않았습니다.", this);

        StartCoroutine(LoadMinigameAfterPreview(sceneName));
    }

    private IEnumerator LoadMinigameAfterPreview(string sceneName)
    {
        if (toolClickPreviewSeconds > 0f)
            yield return new WaitForSecondsRealtime(toolClickPreviewSeconds);

        SceneManager.LoadScene(sceneName);
    }

    private void OnSubmitCookingClicked()
    {
        if (isSubmitted) return;

        if (!CanSubmit)
        {
            SetNotice(selectedIngredient.HasValue
                ? $"{selectedIngredient.Value.ToKorean()}은(는) 아직 조리하지 않았어요. 조리 도구로 먼저 손질하세요."
                : "제출하기 전에 재료를 1개 이상 조리해야 합니다.");
            return;
        }

        // 고르기만 하고 조리하지 않은 재료는 넣지 않는다 (조리를 마친 재료만 요리에 들어감).
        // 대신 "조리 안 한 재료"로 기록해 두면 심사에서 미완성 요리의 빠진 재료로 감점된다.
        // 번처럼 손질이 없는 재료는 고르는 순간 이미 요리에 들어가 있다.
        GameSession.UncookedIngredients.Clear();
        if (selectedIngredient.HasValue && !CookedIngredients.Contains(selectedIngredient.Value))
        {
            GameSession.UncookedIngredients.Add(selectedIngredient.Value);
        }
        SubmitAndMoveToJudging();
    }

    private void SubmitAndMoveToJudging()
    {
        isSubmitted = true;
        isTimerRunning = false;

        if (submitCookingButton != null)
            submitCookingButton.interactable = false;

        PendingMinigameType = null;
        // 심사 씬에서 선택 재료를 확인할 수 있도록 PendingIngredient는 유지
        PendingIngredient = selectedIngredient;

        LoadSceneSafe(judgingSceneName);
    }

    private void RefreshSelectionUI()
    {
        if (ingredientButtons != null)
        {
            foreach (IngredientButton btn in ingredientButtons)
            {
                if (btn == null) continue;
                bool isSelected = selectedIngredient.HasValue && btn.Ingredient == selectedIngredient.Value;
                btn.SetSelected(isSelected);
            }
        }

        if (selectedSummaryText != null)
        {
            string cooked = CookedIngredients.Count > 0
                ? string.Join(", ", CookedIngredients.ConvertAll(i => i.ToKorean()))
                : "없음";
            string picked = selectedIngredient.HasValue ? selectedIngredient.Value.ToKorean() : "재료를 고르세요";
            selectedSummaryText.text = $"조리한 재료 ({CookedIngredients.Count}/{GameSession.MaxSelectedIngredients}): {cooked} · 선택: {picked}";
        }

        if (submitCookingButton != null)
            submitCookingButton.interactable = !isSubmitted && CanSubmit;

        RefreshToolButtons();
    }

    /// <summary>고른 재료에 맞는 조리 도구만 켜고, 나머지는 회색으로 만들어 누를 수 없게 한다</summary>
    private void RefreshToolButtons()
    {
        MinigameType? allowed = selectedIngredient.HasValue && !isSubmitted ? NextStep(selectedIngredient.Value) : null;
        SetToolEnabled(cutToolButton, allowed == MinigameType.Cut);
        SetToolEnabled(stirFryToolButton, allowed == MinigameType.StirFry);
        SetToolEnabled(deepFryToolButton, allowed == MinigameType.DeepFry);
        SetToolEnabled(boilToolButton, allowed == MinigameType.Boil);
    }

    private void SetToolEnabled(Button button, bool enabled)
    {
        if (button == null) return;
        button.interactable = enabled;
        foreach (Image image in button.GetComponentsInChildren<Image>(true))
        {
            if (!toolOriginalColors.TryGetValue(image, out Color original))
            {
                original = image.color;
                toolOriginalColors[image] = original;
            }
            image.color = enabled
                ? original
                : new Color(original.r * ToolDisabledTint.r, original.g * ToolDisabledTint.g, original.b * ToolDisabledTint.b, original.a);
        }
        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            label.alpha = enabled ? 1f : 0.5f;
        }
    }

    private void SetNotice(string message)
    {
        if (noticeText != null)
            noticeText.text = message;
    }

    private void LoadSceneSafe(string sceneName)
    {
        if (Application.CanStreamedLevelBeLoaded(sceneName))
            SceneManager.LoadScene(sceneName);
        else
            SetNotice($"Build Settings에 '{sceneName}' 씬이 없습니다.");
    }
}

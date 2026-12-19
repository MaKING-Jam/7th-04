using System;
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

    [Header("하단 선택 상태 & 요리 제출")]
    [SerializeField] private TextMeshProUGUI selectedSummaryText;
    [SerializeField] private TextMeshProUGUI noticeText;
    [SerializeField] private Button submitCookingButton;

    [Header("씬 이름 (Build Settings 등록)")]
    [SerializeField] private string judgingSceneName = "Evaluation Scene";
    [SerializeField] private string cutSceneName = "Cut Minigame Scene";
    [SerializeField] private string stirFrySceneName = "Stir Fry Minigame Scene";
    [SerializeField] private string deepFrySceneName = "03-3_Frying";
    [SerializeField] private string boilSceneName = "Boil Minigame Scene";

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

    private bool HasSingleSelection => selectedIngredient.HasValue;

    private void Start()
    {
        if (GameSession.TargetDish == Dish.None)
        {
            GameSession.StartNewRound(GameSession.Difficulty);
            GameSession.SetupTheme();
        }

        ClearSessionSelection();
        PendingMinigameType = null;
        PendingIngredient = null;

        InitTimer(roundDurationSeconds);

        BuildSpriteLookup();
        recipeBookPopup?.SetIngredientSpriteMap(spriteLookup);

        BindEvents();
        InitIngredientShelf();
        RefreshAll();
    }

    private void Update()
    {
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

        cutToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.Cut, cutSceneName));
        stirFryToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.StirFry, stirFrySceneName));
        deepFryToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.DeepFry, deepFrySceneName));
        boilToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.Boil, boilSceneName));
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

        if (selectedIngredient.HasValue && selectedIngredient.Value == ingredient)
        {
            GameSession.DeselectIngredient(ingredient);
            selectedIngredient = null;
            SetNotice(string.Empty);
        }
        else
        {
            ClearSessionSelection();
            GameSession.TrySelectIngredient(ingredient);
            selectedIngredient = ingredient;
            SetNotice(string.Empty);
        }

        RefreshSelectionUI();
    }

    private void OnToolClicked(MinigameType toolType, string sceneName)
    {
        if (isSubmitted) return;

        if (!HasSingleSelection)
        {
            SetNotice("먼저 조리할 재료 1개를 선택하세요.");
            return;
        }

        // 선택 재료와 도구 종류를 정적 프로퍼티에 저장해 씬 전환 후에도 유지
        PendingIngredient = selectedIngredient.Value;
        PendingMinigameType = toolType;

        LoadSceneSafe(sceneName);
    }

    private void OnSubmitCookingClicked()
    {
        if (isSubmitted) return;

        if (!HasSingleSelection)
        {
            SetNotice("제출하기 전에 재료 1개를 선택해야 합니다.");
            return;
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
            selectedSummaryText.text = selectedIngredient.HasValue
                ? $"선택 재료 (1/1): {selectedIngredient.Value.ToKorean()}"
                : "선택 재료 (0/1) · 1개 선택";
        }

        if (submitCookingButton != null)
            submitCookingButton.interactable = !isSubmitted && HasSingleSelection;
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

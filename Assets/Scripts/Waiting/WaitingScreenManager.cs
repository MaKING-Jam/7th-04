using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class WaitingScreenManager : MonoBehaviour
{
    public static MinigameType? PendingMinigameType { get; set; }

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

    [Header("난이도 선택")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button normalButton;
    [SerializeField] private Button hardButton;

    [Header("상단 주제 & 레시피북")]
    [SerializeField] private TextMeshProUGUI themeText;
    [SerializeField] private TextMeshProUGUI difficultyText;
    [SerializeField] private TextMeshProUGUI timerText;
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

    [Header("하단 선택 상태 & 요리 시작")]
    [SerializeField] private TextMeshProUGUI selectedSummaryText;
    [SerializeField] private TextMeshProUGUI noticeText;
    [SerializeField] private Button startCookingButton;

    [Header("씬 이름 (Build Settings 등록)")]
    [SerializeField] private string page3CookingSceneName = "03_Cooking";
    [SerializeField] private string cutSceneName = "Minigame_Cut";
    [SerializeField] private string stirFrySceneName = "Minigame_StirFry";
    [SerializeField] private string deepFrySceneName = "Minigame_DeepFry";
    [SerializeField] private string boilSceneName = "Minigame_Boil";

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

        BuildSpriteLookup();
        recipeBookPopup?.SetIngredientSpriteMap(spriteLookup);

        BindEvents();
        InitIngredientShelf();
        RefreshAll();
    }

    private void Update()
    {
        if (timerText == null) return;

        float remain = Mathf.Max(0f, GameSession.RemainingTimeSeconds);
        int sec = Mathf.CeilToInt(remain);
        timerText.text = $"{sec / 60:00}:{sec % 60:00}";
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
        easyButton?.onClick.AddListener(() => SelectDifficulty(Difficulty.Easy));
        normalButton?.onClick.AddListener(() => SelectDifficulty(Difficulty.Normal));
        hardButton?.onClick.AddListener(() => SelectDifficulty(Difficulty.Hard));

        recipeBookButton?.onClick.AddListener(() => recipeBookPopup?.Open());
        startCookingButton?.onClick.AddListener(OnStartCookingClicked);

        cutToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.Cut, cutSceneName));
        stirFryToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.StirFry, stirFrySceneName));
        deepFryToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.DeepFry, deepFrySceneName));
        boilToolButton?.onClick.AddListener(() => OnToolClicked(MinigameType.Boil, boilSceneName));
    }

    private void SelectDifficulty(Difficulty difficulty)
    {
        GameSession.StartNewRound(difficulty);
        GameSession.SetupTheme();
        selectedIngredient = null;
        SetNotice($"난이도 '{difficulty.ToKorean()}'로 새 주제가 설정되었습니다.");
        RefreshAll();
        recipeBookPopup?.Refresh();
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
        RefreshDifficultyButtons();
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

        if (difficultyText != null)
            difficultyText.text = $"난이도: {GameSession.Difficulty.ToKorean()}";
    }

    private void RefreshDifficultyButtons()
    {
        SetButtonSelected(easyButton, GameSession.Difficulty == Difficulty.Easy);
        SetButtonSelected(normalButton, GameSession.Difficulty == Difficulty.Normal);
        SetButtonSelected(hardButton, GameSession.Difficulty == Difficulty.Hard);
    }

    private static void SetButtonSelected(Button btn, bool active)
    {
        if (btn == null) return;
        var img = btn.GetComponent<Image>();
        if (img != null)
            img.color = active ? new Color(1f, 0.78f, 0.25f) : new Color(0.55f, 0.45f, 0.38f);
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
        if (!HasSingleSelection)
        {
            SetNotice("먼저 조리할 재료 1개를 선택하세요.");
            return;
        }

        PendingMinigameType = toolType;
        LoadSceneSafe(sceneName);
    }

    private void OnStartCookingClicked()
    {
        if (!HasSingleSelection)
        {
            SetNotice("먼저 재료 1개를 선택해야 합니다.");
            return;
        }

        PendingMinigameType = null;
        LoadSceneSafe(page3CookingSceneName);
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

        if (startCookingButton != null)
            startCookingButton.interactable = HasSingleSelection;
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
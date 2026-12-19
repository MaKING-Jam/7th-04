using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RecipeBookPopup : MonoBehaviour
{
    [Header("팝업 루트 및 닫기")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Button closeButton;

    [Header("다음 페이지")]
    [SerializeField] private Button nextPageButton;
    [SerializeField] private GameObject nextPagePopup;

    [Header("안내 텍스트")]
    [SerializeField] private TextMeshProUGUI difficultyInfoText;
    [SerializeField] private TextMeshProUGUI footerHintText;

    [Header("요리 4종 카드")]
    [SerializeField] private RecipeCardUI sushiCard;
    [SerializeField] private RecipeCardUI burgerCard;
    [SerializeField] private RecipeCardUI spaghettiCard;
    [SerializeField] private RecipeCardUI saladCard;

    private Dictionary<Ingredient, Sprite> spriteMap;

    public void SetIngredientSpriteMap(Dictionary<Ingredient, Sprite> map)
    {
        spriteMap = map;
    }

    private void Awake()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (nextPageButton != null)
            nextPageButton.onClick.AddListener(GoToNextPage);

        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    public void Open()
    {
        if (popupRoot != null)
            popupRoot.SetActive(true);

        Refresh();
    }

    public void Close()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);
    }

    private void GoToNextPage()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);

        if (nextPagePopup != null)
            nextPagePopup.SetActive(true);
    }

    public void Refresh()
    {
        Difficulty difficulty = GameSession.Difficulty;
        Dish targetDish = GameSession.TargetDish;

        if (difficultyInfoText != null)
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    difficultyInfoText.text = "난이도 하 · 레시피 재료 전체 공개";
                    break;
                case Difficulty.Normal:
                    difficultyInfoText.text = "난이도 중 · 요리당 최대 2개 공개 (나머지 ?)";
                    break;
                default:
                    difficultyInfoText.text = "난이도 상 · 레시피 재료 비공개 (?)";
                    break;
            }
        }

        if (footerHintText != null)
        {
            footerHintText.text = GameSession.HiddenIngredients.Count > 0
                ? $"심사위원 히든 선호 재료 힌트: {GameSession.HiddenIngredients[0].ToKorean()} (조합 시 보너스)"
                : "? = 심사위원이 말하지 않은 히든 재료";
        }

        if (sushiCard != null) sushiCard.Setup(Dish.Sushi, difficulty, targetDish, spriteMap);
        if (burgerCard != null) burgerCard.Setup(Dish.Burger, difficulty, targetDish, spriteMap);
        if (spaghettiCard != null) spaghettiCard.Setup(Dish.Spaghetti, difficulty, targetDish, spriteMap);
        if (saladCard != null) saladCard.Setup(Dish.Salad, difficulty, targetDish, spriteMap);
    }
}

[System.Serializable]
public class RecipeCardUI
{
    public TextMeshProUGUI dishNameText;
    public Image dishIconImage;
    public Transform slotParent;
    public GameObject slotPrefab;

    public void Setup(Dish dish, Difficulty difficulty, Dish targetDish, Dictionary<Ingredient, Sprite> spriteMap)
    {
        if (dishNameText != null)
        {
            string badge = dish == targetDish ? " [오늘의 주제]" : "";
            dishNameText.text = $"{dish.ToKorean()}{badge}";
        }

        if (slotParent == null || slotPrefab == null) return;

        for (int i = slotParent.childCount - 1; i >= 0; i--)
            Object.Destroy(slotParent.GetChild(i).gameObject);

        Ingredient hintIngredient = Ingredient.Rice;
        if (dish == targetDish && GameSession.RevealedIngredients.Count > 0)
            hintIngredient = GameSession.RevealedIngredients[0];
        else if (GameSession.HiddenIngredients.Count > 0)
            hintIngredient = GameSession.HiddenIngredients[0];

        IReadOnlyList<RecipeBook.Step> steps = RecipeBook.GetSteps(dish, hintIngredient);
        if (steps == null || steps.Count == 0) return;

        HashSet<Ingredient> revealed = BuildRevealedSet(dish, steps, difficulty, targetDish);

        foreach (RecipeBook.Step step in steps)
        {
            GameObject slot = Object.Instantiate(slotPrefab, slotParent);
            slot.SetActive(true);

            Image icon = null;
            Transform iconTr = slot.transform.Find("Icon");
            if (iconTr != null) icon = iconTr.GetComponent<Image>();

            var label = slot.GetComponentInChildren<TextMeshProUGUI>();
            bool isRevealed = revealed.Contains(step.Ingredient);

            if (isRevealed)
            {
                if (icon != null && spriteMap != null && spriteMap.TryGetValue(step.Ingredient, out Sprite sp) && sp != null)
                {
                    icon.sprite = sp;
                    icon.enabled = true;
                }

                if (label != null)
                {
                    bool isHiddenFav = GameSession.HiddenIngredients.Contains(step.Ingredient);
                    string favSuffix = isHiddenFav ? " ★" : "";
                    label.text = $"{step.Ingredient.ToKorean()}{favSuffix}\n<size=78%>{step.Minigame.ToKorean()}</size>";
                    label.color = new Color(0.22f, 0.12f, 0.06f);
                }
            }
            else
            {
                if (icon != null) icon.enabled = false;
                if (label != null)
                {
                    label.text = "<size=135%>?</size>\n히든 재료";
                    label.color = new Color(0.75f, 0.30f, 0.10f);
                }
            }
        }
    }

    private static HashSet<Ingredient> BuildRevealedSet(
        Dish dish,
        IReadOnlyList<RecipeBook.Step> steps,
        Difficulty difficulty,
        Dish targetDish)
    {
        var set = new HashSet<Ingredient>();

        if (dish == targetDish && GameSession.RevealedIngredients.Count > 0)
        {
            foreach (Ingredient ing in GameSession.RevealedIngredients)
                set.Add(ing);
            return set;
        }

        int count = RecipeBook.RevealCount(difficulty, steps.Count);
        if (count <= 0) return set;

        List<int> indices = new List<int>(steps.Count);
        for (int i = 0; i < steps.Count; i++) indices.Add(i);

        var rng = new System.Random((int)dish * 131 + (int)difficulty * 17 + (int)targetDish * 7);
        for (int i = indices.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            int tmp = indices[i];
            indices[i] = indices[j];
            indices[j] = tmp;
        }

        for (int i = 0; i < count; i++)
            set.Add(steps[indices[i]].Ingredient);

        return set;
    }
}

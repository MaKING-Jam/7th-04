
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RecipeBookPopup2 : MonoBehaviour
{
    [Header("팝업 루트 및 닫기")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Button closeButton;

    [Header("이전 페이지")]
    [SerializeField] private Button previousPageButton;
    [SerializeField] private GameObject previousPagePopup;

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

        if (previousPageButton != null)
            previousPageButton.onClick.AddListener(GoToPreviousPage);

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

    private void GoToPreviousPage()
    {
        if (popupRoot != null)
            popupRoot.SetActive(false);

        if (previousPagePopup != null)
            previousPagePopup.SetActive(true);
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

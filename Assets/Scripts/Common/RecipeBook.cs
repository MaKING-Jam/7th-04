using System.Collections.Generic;

/// <summary>
/// 요리별 레시피(재료 + 그 재료를 손질하는 미니게임). 기획 문서의 "만들 수 있는 요리" 기준.
/// 레시피가 바뀌면 여기만 고치면 된다.
/// </summary>
public static class RecipeBook
{
    public readonly struct Step
    {
        public Ingredient Ingredient { get; }
        public MinigameType Minigame { get; }

        public Step(Ingredient ingredient, MinigameType minigame)
        {
            Ingredient = ingredient;
            Minigame = minigame;
        }
    }

    private static readonly Dictionary<Dish, Step[]> Steps = new Dictionary<Dish, Step[]>
    {
        // 초밥: 밥 삶기, 달걀 굽기, 생선·새우 자르기
        {
            Dish.Sushi, new[]
            {
                new Step(Ingredient.Rice, MinigameType.Boil),
                new Step(Ingredient.Egg, MinigameType.StirFry),
                new Step(Ingredient.Fish, MinigameType.Cut),
                new Step(Ingredient.Shrimp, MinigameType.Cut),
            }
        },
        // 햄버거: 고기 굽기, 토마토·양상추·버섯 자르기, 새우 튀기기
        {
            Dish.Burger, new[]
            {
                new Step(Ingredient.Meat, MinigameType.StirFry),
                new Step(Ingredient.Tomato, MinigameType.Cut),
                new Step(Ingredient.Lettuce, MinigameType.Cut),
                new Step(Ingredient.Mushroom, MinigameType.Cut),
                new Step(Ingredient.Shrimp, MinigameType.DeepFry),
            }
        },
        // 스파게티: 면 삶기, 토마토·버섯·생선·새우 자르기, 마지막에 소스 뿌리며 볶기
        {
            Dish.Spaghetti, new[]
            {
                new Step(Ingredient.SpaghettiNoodle, MinigameType.Boil),
                new Step(Ingredient.Tomato, MinigameType.Cut),
                new Step(Ingredient.Mushroom, MinigameType.Cut),
                new Step(Ingredient.Fish, MinigameType.Cut),
                new Step(Ingredient.Shrimp, MinigameType.Cut),
                new Step(Ingredient.TomatoSauce, MinigameType.StirFry),
            }
        },
        // 샐러드: 양상추·달걀·토마토 자르기, 새우 튀기기
        {
            Dish.Salad, new[]
            {
                new Step(Ingredient.Lettuce, MinigameType.Cut),
                new Step(Ingredient.Egg, MinigameType.Cut),
                new Step(Ingredient.Tomato, MinigameType.Cut),
                new Step(Ingredient.Shrimp, MinigameType.DeepFry),
            }
        },
    };

    /// <summary>요리 주제 힌트 (대기 화면 표시용, 문구는 자유롭게 수정)</summary>
    private static readonly Dictionary<Dish, string> ThemeHints = new Dictionary<Dish, string>
    {
        { Dish.Sushi, "일본식 밥 요리" },
        { Dish.Burger, "미국식 고기 요리" },
        { Dish.Spaghetti, "서양식 면 요리" },
        { Dish.Salad, "가벼운 채소 요리" },
    };

    public static readonly Dish[] AllDishes = { Dish.Sushi, Dish.Burger, Dish.Spaghetti, Dish.Salad };

    public static IReadOnlyList<Step> GetSteps(Dish dish) =>
        Steps.TryGetValue(dish, out Step[] steps) ? steps : System.Array.Empty<Step>();

    public static List<Ingredient> GetIngredients(Dish dish)
    {
        var list = new List<Ingredient>();
        foreach (Step step in GetSteps(dish)) list.Add(step.Ingredient);
        return list;
    }

    public static string GetThemeHint(Dish dish) =>
        ThemeHints.TryGetValue(dish, out string hint) ? hint : "";

    public static bool Contains(Dish dish, Ingredient ingredient)
    {
        foreach (Step step in GetSteps(dish))
        {
            if (step.Ingredient == ingredient) return true;
        }
        return false;
    }

    /// <summary>
    /// 이 재료를 어떤 미니게임으로 손질할지. 주제 요리 레시피를 우선 따르고,
    /// 레시피에 없는 재료면 재료별 기본 미니게임을 쓴다.
    /// </summary>
    public static MinigameType GetMinigame(Dish dish, Ingredient ingredient)
    {
        foreach (Step step in GetSteps(dish))
        {
            if (step.Ingredient == ingredient) return step.Minigame;
        }
        return ingredient switch
        {
            Ingredient.SpaghettiNoodle => MinigameType.Boil,
            Ingredient.Rice => MinigameType.Boil,
            Ingredient.Meat => MinigameType.StirFry,
            Ingredient.TomatoSauce => MinigameType.StirFry,
            Ingredient.Shrimp => MinigameType.DeepFry,
            _ => MinigameType.Cut
        };
    }

    /// <summary>
    /// 난이도별 레시피북 재료 공개 개수 (하: 전부, 중: 2개, 상: 공개 안 함)
    /// </summary>
    public static int RevealCount(Difficulty difficulty, int recipeLength) => difficulty switch
    {
        Difficulty.Easy => recipeLength,
        Difficulty.Normal => System.Math.Min(2, recipeLength),
        _ => 0
    };

    /// <summary>고른 재료가 레시피와 정확히 같은지 (빠진 것도, 남는 것도 없음)</summary>
    public static bool IsExactMatch(Dish dish, IEnumerable<Ingredient> selected)
    {
        var chosen = new HashSet<Ingredient>(selected);
        var recipe = new HashSet<Ingredient>(GetIngredients(dish));
        return recipe.Count > 0 && chosen.SetEquals(recipe);
    }

    /// <summary>
    /// 고른 재료로 어떤 요리가 완성됐는지 정한다.
    /// 겹치는 재료가 가장 많은 요리 → 같으면 레시피 대비 비율이 높은 요리.
    /// 동점이면 preferOnTie(보통 주제 요리)를 우선한다. 하나도 안 겹치면 Dish.None.
    /// </summary>
    public static Dish FindBestMatch(IEnumerable<Ingredient> selected, Dish preferOnTie = Dish.None)
    {
        var chosen = new HashSet<Ingredient>(selected);
        Dish best = Dish.None;
        int bestMatch = 0;
        float bestRatio = 0f;

        foreach (Dish dish in AllDishes)
        {
            IReadOnlyList<Step> steps = GetSteps(dish);
            int match = 0;
            foreach (Step step in steps)
            {
                if (chosen.Contains(step.Ingredient)) match++;
            }
            if (match == 0) continue;

            float ratio = (float)match / steps.Count;
            bool better = match > bestMatch
                || (match == bestMatch
                    && (dish == preferOnTie || (best != preferOnTie && ratio > bestRatio)));
            if (better)
            {
                best = dish;
                bestMatch = match;
                bestRatio = ratio;
            }
        }
        return best;
    }
}

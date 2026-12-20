using System.Collections.Generic;

/// <summary>새우처럼 자르는 방법이 요리마다 다른 재료용 (자르기 미니게임에서 참고)</summary>
public enum CutStyle
{
    Default,
    Head,        // 머리 자르기 (초밥, 샐러드의 새우)
    HeadAndTail  // 머리·꼬리 자르기 (햄버거, 스파게티의 새우)
}

/// <summary>
/// 레시피북. 요리 4종 아래에 세부 레시피 10가지가 있다 (12/19 레시피 논의 기준).
/// - 초밥: 생선초밥 / 계란초밥 / 새우초밥
/// - 햄버거: 불고기버거 / 새우버거
/// - 샐러드: 채소 샐러드 / 달걀 샐러드 / 새우튀김 샐러드
/// - 스파게티: 토마토 스파게티 / 해산물 스파게티
/// 버섯은 빠지고, 번은 손질 없이 넣는 재료로 햄버거에만 들어간다 (팀 논의 반영).
/// 재료별 손질 미니게임은 요리 종류마다 정해져 있다. 레시피가 바뀌면 여기만 고치면 된다.
/// </summary>
public static class RecipeBook
{
    public readonly struct Step
    {
        public Ingredient Ingredient { get; }
        public MinigameType Minigame { get; }
        public CutStyle Cut { get; }

        public Step(Ingredient ingredient, MinigameType minigame, CutStyle cut = CutStyle.Default)
        {
            Ingredient = ingredient;
            Minigame = minigame;
            Cut = cut;
        }
    }

    public class Recipe
    {
        public Dish Dish { get; }
        public string Name { get; }
        public IReadOnlyList<Ingredient> Ingredients { get; }

        public Recipe(Dish dish, string name, params Ingredient[] ingredients)
        {
            Dish = dish;
            Name = name;
            Ingredients = ingredients;
        }
    }

    public static readonly Dish[] AllDishes = { Dish.Sushi, Dish.Burger, Dish.Spaghetti, Dish.Salad };

    public static readonly IReadOnlyList<Recipe> AllRecipes = new[]
    {
        new Recipe(Dish.Sushi, "생선초밥", Ingredient.Rice, Ingredient.Fish),
        new Recipe(Dish.Sushi, "계란초밥", Ingredient.Rice, Ingredient.Egg),
        new Recipe(Dish.Sushi, "새우초밥", Ingredient.Rice, Ingredient.Shrimp),

        new Recipe(Dish.Burger, "불고기버거", Ingredient.Bun, Ingredient.Meat, Ingredient.Tomato, Ingredient.Lettuce),
        new Recipe(Dish.Burger, "새우버거", Ingredient.Bun, Ingredient.Shrimp, Ingredient.Tomato, Ingredient.Lettuce),

        new Recipe(Dish.Salad, "채소 샐러드", Ingredient.Lettuce, Ingredient.Tomato),
        new Recipe(Dish.Salad, "달걀 샐러드", Ingredient.Lettuce, Ingredient.Tomato, Ingredient.Egg),
        new Recipe(Dish.Salad, "새우튀김 샐러드", Ingredient.Lettuce, Ingredient.Tomato, Ingredient.Shrimp),

        new Recipe(Dish.Spaghetti, "토마토 스파게티", Ingredient.SpaghettiNoodle, Ingredient.Tomato, Ingredient.TomatoSauce),
        new Recipe(Dish.Spaghetti, "해산물 스파게티", Ingredient.SpaghettiNoodle, Ingredient.Shrimp, Ingredient.Fish, Ingredient.TomatoSauce),
    };

    /// <summary>요리 종류별 재료 손질 순서 (한 재료에 미니게임이 여러 개일 수 있음)</summary>
    private static readonly Dictionary<Dish, Dictionary<Ingredient, Step[]>> Cooking = new Dictionary<Dish, Dictionary<Ingredient, Step[]>>
    {
        {
            Dish.Sushi, new Dictionary<Ingredient, Step[]>
            {
                { Ingredient.Rice, new[] { new Step(Ingredient.Rice, MinigameType.Boil) } },
                { Ingredient.Fish, new[] { new Step(Ingredient.Fish, MinigameType.Cut) } },
                { Ingredient.Egg, new[] { new Step(Ingredient.Egg, MinigameType.StirFry) } },
                { Ingredient.Shrimp, new[] { new Step(Ingredient.Shrimp, MinigameType.Cut, CutStyle.Head) } },
            }
        },
        {
            Dish.Burger, new Dictionary<Ingredient, Step[]>
            {
                { Ingredient.Bun, new[] { new Step(Ingredient.Bun, MinigameType.StirFry) } }, // 번: 굽기 (볶기·굽기 미니게임)
                { Ingredient.Meat, new[] { new Step(Ingredient.Meat, MinigameType.StirFry) } },
                { Ingredient.Tomato, new[] { new Step(Ingredient.Tomato, MinigameType.Cut) } },
                { Ingredient.Lettuce, new[] { new Step(Ingredient.Lettuce, MinigameType.Cut) } },
                { Ingredient.Shrimp, new[] { new Step(Ingredient.Shrimp, MinigameType.Cut, CutStyle.HeadAndTail), new Step(Ingredient.Shrimp, MinigameType.DeepFry) } },
            }
        },
        {
            Dish.Salad, new Dictionary<Ingredient, Step[]>
            {
                { Ingredient.Lettuce, new[] { new Step(Ingredient.Lettuce, MinigameType.Cut) } },
                { Ingredient.Tomato, new[] { new Step(Ingredient.Tomato, MinigameType.Cut) } },
                { Ingredient.Egg, new[] { new Step(Ingredient.Egg, MinigameType.Cut) } },
                { Ingredient.Shrimp, new[] { new Step(Ingredient.Shrimp, MinigameType.Cut, CutStyle.Head), new Step(Ingredient.Shrimp, MinigameType.DeepFry) } },
            }
        },
        {
            Dish.Spaghetti, new Dictionary<Ingredient, Step[]>
            {
                { Ingredient.SpaghettiNoodle, new[] { new Step(Ingredient.SpaghettiNoodle, MinigameType.Boil) } },
                { Ingredient.Tomato, new[] { new Step(Ingredient.Tomato, MinigameType.Cut) } },
                { Ingredient.Fish, new[] { new Step(Ingredient.Fish, MinigameType.Cut) } },
                { Ingredient.Shrimp, new[] { new Step(Ingredient.Shrimp, MinigameType.Cut, CutStyle.HeadAndTail) } },
                // 마지막에 소스를 뿌리며 볶기
                { Ingredient.TomatoSauce, new[] { new Step(Ingredient.TomatoSauce, MinigameType.StirFry) } },
            }
        },
    };

    private static readonly Dictionary<Dish, string> ThemeHints = new Dictionary<Dish, string>
    {
        { Dish.Sushi, "일본식 밥 요리" },
        { Dish.Burger, "미국식 빵 요리" },
        { Dish.Spaghetti, "서양식 면 요리" },
        { Dish.Salad, "가벼운 채소 요리" },
    };

    /// <summary>
    /// 따로 손질하지 않고 넣기만 하는 재료 (선택 개수 2~4개에 세지 않음): 소스, 번
    /// </summary>
    public static bool IsFree(Ingredient ingredient) => ingredient == Ingredient.TomatoSauce || ingredient == Ingredient.Bun;

    public static List<Recipe> GetRecipes(Dish dish)
    {
        var list = new List<Recipe>();
        foreach (Recipe recipe in AllRecipes)
        {
            if (recipe.Dish == dish) list.Add(recipe);
        }
        return list;
    }

    /// <summary>이 요리 종류의 세부 레시피들에 쓰이는 재료 전체 (중복 없이)</summary>
    public static List<Ingredient> GetIngredients(Dish dish)
    {
        var list = new List<Ingredient>();
        foreach (Recipe recipe in GetRecipes(dish))
        {
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                if (!list.Contains(ingredient)) list.Add(ingredient);
            }
        }
        return list;
    }

    public static string GetThemeHint(Dish dish) =>
        ThemeHints.TryGetValue(dish, out string hint) ? hint : "";

    /// <summary>이 재료가 이 요리 종류의 어느 레시피에라도 들어가는지</summary>
    public static bool Contains(Dish dish, Ingredient ingredient) => GetIngredients(dish).Contains(ingredient);

    /// <summary>
    /// 이 재료를 이 요리에서 어떻게 손질하는지 (순서대로). 번처럼 손질이 없으면 빈 배열.
    /// 요리에 안 쓰는 재료면 기본 미니게임 1개
    /// </summary>
    public static IReadOnlyList<Step> GetSteps(Dish dish, Ingredient ingredient)
    {
        if (Cooking.TryGetValue(dish, out Dictionary<Ingredient, Step[]> map) && map.TryGetValue(ingredient, out Step[] steps))
        {
            return steps;
        }
        return new[] { new Step(ingredient, DefaultMinigame(ingredient)) };
    }

    /// <summary>첫 번째 손질 미니게임 (손질이 없는 재료면 기본값)</summary>
    public static MinigameType GetMinigame(Dish dish, Ingredient ingredient)
    {
        IReadOnlyList<Step> steps = GetSteps(dish, ingredient);
        return steps.Count > 0 ? steps[0].Minigame : DefaultMinigame(ingredient);
    }

    private static MinigameType DefaultMinigame(Ingredient ingredient) => ingredient switch
    {
        Ingredient.SpaghettiNoodle => MinigameType.Boil,
        Ingredient.Rice => MinigameType.Boil,
        Ingredient.Meat => MinigameType.StirFry,
        Ingredient.TomatoSauce => MinigameType.StirFry,
        Ingredient.Bun => MinigameType.StirFry,
        Ingredient.Shrimp => MinigameType.DeepFry,
        _ => MinigameType.Cut
    };

    /// <summary>난이도별 레시피북 재료 공개 개수 (하: 전부, 중: 2개, 상: 공개 안 함)</summary>
    public static int RevealCount(Difficulty difficulty, int ingredientCount) => difficulty switch
    {
        Difficulty.Easy => ingredientCount,
        Difficulty.Normal => System.Math.Min(2, ingredientCount),
        _ => 0
    };

    /// <summary>고른 재료와 정확히 같은 레시피 (빠진 것도 남는 것도 없음). dish를 주면 그 요리 안에서만 찾는다</summary>
    public static Recipe FindExactRecipe(IEnumerable<Ingredient> selected, Dish dish = Dish.None)
    {
        var chosen = new HashSet<Ingredient>(selected);
        foreach (Recipe recipe in AllRecipes)
        {
            if (dish != Dish.None && recipe.Dish != dish) continue;
            if (chosen.SetEquals(recipe.Ingredients)) return recipe;
        }
        return null;
    }

    public static bool IsExactMatch(Dish dish, IEnumerable<Ingredient> selected) => FindExactRecipe(selected, dish) != null;

    /// <summary>
    /// 고른 재료로 완성된 레시피. 겹치는 정도(겹친 재료 / 합친 재료)가 가장 큰 레시피,
    /// 같으면 preferDish(보통 주제 요리) 쪽. 하나도 안 겹치면 null.
    /// </summary>
    public static Recipe FindBestRecipe(IEnumerable<Ingredient> selected, Dish preferDish = Dish.None)
    {
        var chosen = new HashSet<Ingredient>(selected);
        Recipe best = null;
        float bestScore = 0f;

        foreach (Recipe recipe in AllRecipes)
        {
            var union = new HashSet<Ingredient>(chosen);
            union.UnionWith(recipe.Ingredients);
            int match = 0;
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                if (chosen.Contains(ingredient)) match++;
            }
            if (match == 0) continue;

            float score = (float)match / union.Count;
            bool better = score > bestScore + 0.0001f
                || (System.Math.Abs(score - bestScore) <= 0.0001f && recipe.Dish == preferDish && (best == null || best.Dish != preferDish));
            if (better)
            {
                best = recipe;
                bestScore = score;
            }
        }
        return best;
    }

    /// <summary>완성된 요리 종류 (FindBestRecipe의 요리, 없으면 Dish.None)</summary>
    public static Dish FindBestMatch(IEnumerable<Ingredient> selected, Dish preferDish = Dish.None) =>
        FindBestRecipe(selected, preferDish)?.Dish ?? Dish.None;
}

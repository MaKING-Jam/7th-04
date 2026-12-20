using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 점수 배점. EvaluationManager 인스펙터에서 바로 조정할 수 있다.
/// 기획: 퍼포먼스 비중 > 시간 보너스 비중, 퍼포먼스는 음수 가능.
/// </summary>
[Serializable]
public class ScoreSettings
{
    [Header("레시피 점수 (심사위원)")]
    [Tooltip("주제 요리 레시피에 있는 재료 1개당")]
    public int correctIngredientPoints = 10;
    [Tooltip("레시피에 없는 재료 1개당 감점")]
    public int wrongIngredientPenalty = 10;
    [Tooltip("완성된 요리가 주제 요리(심사위원 선호 요리)와 같을 때")]
    public int dishMatchBonus = 40;
    [Tooltip("주제와 다른 요리(정체불명 포함)를 내면 총점에서 감점. 주제를 안 맞추고는 이기기 어렵게")]
    public int offThemePenalty = 30;
    [Tooltip("고른 재료가 레시피북과 정확히 일치할 때 (빠진 것도 남는 것도 없음)")]
    public int exactRecipeBonus = 15;
    [Tooltip("미니게임 성공 1회당")]
    public int minigameSuccessPoints = 8;
    [Tooltip("미니게임 실패 1회당 감점")]
    public int minigameFailPenalty = 4;

    [Header("히든 재료 보너스")]
    [Tooltip("심사위원이 말하지 않은 재료를 썼을 때 1개당")]
    public int hiddenIngredientBonus = 15;

    [Header("퍼포먼스 (박수 − 야유, 음수 가능)")]
    public float performanceWeight = 1f;
    public int performanceMin = -40;
    public int performanceMax = 40;

    [Header("시간 보너스 (비중 낮게)")]
    [Tooltip("남은 시간 / 제한 시간 비율 × 이 값")]
    public int timeBonusMax = 10;

    [Header("라이벌 점수 (난이도별 기준 ± 랜덤)")]
    public int rivalEasy = 45;
    public int rivalNormal = 65;
    public int rivalHard = 85;
    public int rivalRandomRange = 5;

    [Header("관객 반응 (최종 점수 기준)")]
    [Tooltip("총점이 이 값 이상이면 박수, 미만이면 야유")]
    public int applauseThreshold = 60;

    [Header("심사 컷씬 · 요리 퀄리티 (레시피 점수 기준)")]
    [Tooltip("레시피 점수가 이 값 이상이면 맛있게 먹고(퀄리티 ★★), 미만이면 기침(★)")]
    public int goodDishThreshold = 40;
    [Tooltip("레시피 점수가 이 값 이상이면 퀄리티 ★★★")]
    public int greatDishThreshold = 70;

    [Header("미완성 요리 감점")]
    [Tooltip("재료 누락(미완성)일 때 총점에서 깎을 기본 감점")]
    public int incompleteDishPenalty = 25;
    [Tooltip("빠진 재료 1개당 추가로 깎을 감점")]
    public int missingIngredientPenalty = 10;

    public int RivalBase(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => rivalEasy,
        Difficulty.Hard => rivalHard,
        _ => rivalNormal
    };
}

/// <summary>점수 계산 결과 (평가 화면에 한 줄씩 보여 줄 값)</summary>
public class ScoreBreakdown
{
    public Dish TargetDish;
    public Dish MadeDish;
    /// <summary>완성된 세부 레시피 (예: 새우초밥). 어떤 레시피와도 안 맞으면 null</summary>
    public RecipeBook.Recipe MadeRecipe;
    public readonly List<Ingredient> UsedHiddenIngredients = new List<Ingredient>();

    /// <summary>완성된 요리(없으면 주제 요리)에 안 맞는 엉뚱한 재료 → 1개당 감점</summary>
    public readonly List<Ingredient> WrongIngredients = new List<Ingredient>();

    /// <summary>레시피에 필요한데 빠진 재료 (미완성 판정용)</summary>
    public readonly List<Ingredient> MissingIngredients = new List<Ingredient>();

    /// <summary>엉뚱한 재료가 너무 많아 어떤 레시피로도 볼 수 없는 "정체불명의 요리"</summary>
    public bool MysteryDish;

    /// <summary>레시피 후보에 근접했지만 재료를 빼먹어 완성되지 못한 상태</summary>
    public bool IncompleteDish;

    /// <summary>레시피북과 정확히 일치</summary>
    public bool ExactRecipe;

    public int IncompletePenalty;

    public int RecipeScore;
    public int HiddenBonus;
    public int PerformanceScore;
    public int TimeBonus;
    public int Total;
    public int RivalScore;

    /// <summary>주제와 다른 요리를 냈을 때 총점에서 빼는 점수</summary>
    public int OffThemePenalty;

    /// <summary>요리 자체가 맛있는지 (심사 컷씬: 먹기 / 기침)</summary>
    public bool DishIsGood;

    /// <summary>요리 퀄리티 별 개수 1~3</summary>
    public int DishQuality;

    /// <summary>최종 점수가 기준 이상이면 관객 박수, 아니면 야유</summary>
    public bool CrowdCheers;

    /// <summary>전역 제한 시간 안에 요리를 끝내지 못함 → 모든 점수 0 (라이벌 점수만 계산)</summary>
    public bool TimedOut;

    /// <summary>라이벌 이상이면 승리 (동점 포함). 시간 초과는 0점이어도 무조건 패배</summary>
    public bool Win => !TimedOut && Total >= RivalScore;
}

public static class ScoreCalculator
{
    /// <summary>GameSession에 쌓인 값으로 점수를 계산한다</summary>
    public static ScoreBreakdown Calculate(ScoreSettings s, System.Random rng = null)
    {
        rng ??= new System.Random();
        var b = new ScoreBreakdown
        {
            TargetDish = GameSession.TargetDish,
            // 고른 재료가 레시피와 정확히 같을 때만 그 요리로 인정 (하나라도 빠지거나 남으면 정체불명의 요리)
            MadeRecipe = RecipeBook.FindExactRecipe(GameSession.SelectedIngredients)
        };
        b.MadeDish = b.MadeRecipe?.Dish ?? Dish.None;

        // 0) 시간 초과: 진행 중이던 요리는 무효. 레시피·히든·퍼포먼스·시간 점수 모두 0
        if (GameSession.TimedOut)
        {
            b.TimedOut = true;
            b.MadeRecipe = null;
            b.MadeDish = Dish.None;
            b.DishIsGood = false;
            b.DishQuality = 1;
            b.CrowdCheers = false;
            b.RivalScore = RollRivalScore(s, rng);
            return b;
        }

        // 1) 엉뚱한 재료 판정: 완성된 레시피에 없는 재료.
        //    맞는 재료보다 엉뚱한 재료가 같거나 많으면 그 레시피로 볼 수 없다 → 정체불명의 요리 (주제 요리 기준으로 다시 판정)
        //    예) 계란·쌀·면·양상추 → 계란초밥과 2개만 겹치고 2개는 엉뚱함 → 정체불명의 요리
        // 1) 후보 레시피 탐색 + 누락/엉뚱한 재료 판정
        // 레시피와 정확히 같지 않으면: 고른 재료가 전부 어떤 레시피 안에 들어 있고 몇 개만 빠졌는지 본다.
        // 그렇다면 "그 요리를 만들다 재료를 빠뜨린(또는 조리하지 않은) 미완성 요리"로 처리한다.
        // 예) 주제 초밥, 쌀만 조리하고 계란은 조리 안 함 → 계란초밥 미완성 (빠진 재료: 계란)
        if (b.MadeRecipe == null)
        {
            b.MadeRecipe = FindIncompleteCandidate(b.TargetDish);
        }

        // 주제 재료(예: 새우)가 들어간 레시피면 주제를 맞춘 것 → 그 요리를 이번 판 주제 요리로 보고 계산
        // (새우가 주제면 새우초밥·새우버거·새우튀김 샐러드·해산물 스파게티 모두 정답)
        if (GameSession.ThemeIngredient.HasValue && GameSession.MatchesTheme(b.MadeRecipe))
        {
            b.TargetDish = b.MadeRecipe.Dish;
        }

        int matched = SplitIngredients(b.MadeRecipe, b.TargetDish, b.WrongIngredients);
        bool hasTooManyWrong = b.MadeRecipe != null && b.WrongIngredients.Count >= matched;

        if (b.MadeRecipe == null || hasTooManyWrong)
        {
            if (GameSession.SelectedIngredients.Count > 0)
            {
                b.MysteryDish = true;
            }
            b.MadeRecipe = null;
            b.MadeDish = Dish.None;
            SplitIngredients(null, b.TargetDish, b.WrongIngredients);
        }
        else
        {
            // 후보 레시피의 필수 재료 중 빠진 것이 있는지 확인
            foreach (Ingredient req in b.MadeRecipe.Ingredients)
            {
                if (!GameSession.SelectedIngredients.Contains(req))
                {
                    b.MissingIngredients.Add(req);
                }
            }

            // 재료를 빼먹었으면 "완성된 요리"가 아니라 미완성(엉망) 요리로 처리
            if (b.MissingIngredients.Count > 0)
            {
                b.IncompleteDish = true;
                b.MadeDish = Dish.None;
            }
        }

        // 재료 점수는 항상 "주제 요리" 기준: 주제에 안 쓰는 재료는 엉뚱한 재료로 감점.
        // (다른 요리를 정확히 만들어도 주제와 다르면 재료 점수를 받지 못하게)
        SplitIngredients(null, b.TargetDish, b.WrongIngredients);

        // 주제와 다른 요리(정체불명 포함) 감점. 주제 요리를 만들다 재료를 빠뜨린 경우는 미완성 감점만 받는다
        bool attemptedTheme = b.MadeRecipe != null && b.MadeRecipe.Dish == b.TargetDish;
        if (!attemptedTheme && GameSession.SelectedIngredients.Count > 0)
        {
            b.OffThemePenalty = s.offThemePenalty;
        }

        // 미완성 요리 감점 (퍼포먼스가 높아도 패널티가 반영되도록 Total에서 차감)
        if (b.IncompleteDish)
        {
            b.IncompletePenalty = s.incompleteDishPenalty
                + b.MissingIngredients.Count * s.missingIngredientPenalty;
        }

        

        // 레시피 점수: 맞는 재료 +, 엉뚱한 재료 − (+ 요리 일치 + 미니게임 결과)
        int recipe = 0;
        foreach (Ingredient ingredient in GameSession.SelectedIngredients)
        {
            bool inRecipe = !b.WrongIngredients.Contains(ingredient);
            recipe += inRecipe ? s.correctIngredientPoints : -s.wrongIngredientPenalty;

            if (inRecipe && GameSession.HiddenIngredients.Contains(ingredient))
            {
                b.UsedHiddenIngredients.Add(ingredient);
            }
        }
        if (b.MadeDish != Dish.None && b.MadeDish == b.TargetDish)
        {
            recipe += s.dishMatchBonus;
        }
        b.ExactRecipe = RecipeBook.IsExactMatch(b.TargetDish, GameSession.SelectedIngredients);
        if (b.ExactRecipe)
        {
            recipe += s.exactRecipeBonus;
        }
        foreach (MinigameResult result in GameSession.MinigameResults)
        {
            recipe += result.Success ? s.minigameSuccessPoints : -s.minigameFailPenalty;
        }
        b.RecipeScore = Mathf.Max(0, recipe);

        // 2) 히든 재료 보너스 (미완성 요리는 0 처리)
        if (b.IncompleteDish)
        {
            b.UsedHiddenIngredients.Clear();
            b.HiddenBonus = 0;
        }
        else
        {
            b.HiddenBonus = b.UsedHiddenIngredients.Count * s.hiddenIngredientBonus;
        }

        // 3) 퍼포먼스 (음수 가능)
        b.PerformanceScore = Mathf.Clamp(
            Mathf.RoundToInt(GameSession.PerformanceScore * s.performanceWeight),
            s.performanceMin, s.performanceMax);

        // 4) 시간 보너스
        float ratio = GameSession.TotalTimeSeconds > 0f
            ? Mathf.Clamp01(GameSession.RemainingTimeSeconds / GameSession.TotalTimeSeconds)
            : 0f;
        b.TimeBonus = Mathf.RoundToInt(ratio * s.timeBonusMax);

        b.Total = b.RecipeScore + b.HiddenBonus + b.PerformanceScore + b.TimeBonus - b.IncompletePenalty - b.OffThemePenalty;
        b.DishQuality = b.RecipeScore >= s.greatDishThreshold ? 3 : b.RecipeScore >= s.goodDishThreshold ? 2 : 1;
        b.CrowdCheers = b.Total >= s.applauseThreshold;

        // 5) 라이벌
        b.RivalScore = RollRivalScore(s, rng);

        // 심사 컷씬(먹기 / 기침)은 최종 승패와 맞춘다.
        // 예전에는 레시피 점수만 봐서, 퍼포먼스·시간 보너스로 이겼는데도 심사위원이 기침하는 경우가 있었다
        b.DishIsGood = b.Win;

        return b;
    }

    /// <summary>
    /// 고른 재료가 모두 들어 있는(엉뚱한 재료 없이 몇 개만 빠진) 레시피. 주제 요리를 먼저, 그다음 빠진 재료가 적은 순.
    /// 없으면 null (엉뚱한 재료가 섞였으면 정체불명의 요리)
    /// </summary>
    private static RecipeBook.Recipe FindIncompleteCandidate(Dish target)
    {
        List<Ingredient> selected = GameSession.SelectedIngredients;
        if (selected.Count == 0) return null;

        RecipeBook.Recipe best = null;
        int bestMissing = int.MaxValue;
        bool bestIsTarget = false;
        int bestUncooked = -1;
        foreach (RecipeBook.Recipe recipe in RecipeBook.AllRecipes)
        {
            var needed = new List<Ingredient>(recipe.Ingredients);
            if (!selected.TrueForAll(needed.Contains)) continue;
            int missing = needed.Count - selected.Count;
            bool isTarget = GameSession.ThemeIngredient.HasValue ? GameSession.MatchesTheme(recipe) : recipe.Dish == target;
            // 조리 안 하고 제출한 재료가 들어가는 레시피를 우선 (그 재료를 넣으려던 요리로 본다)
            int uncooked = GameSession.UncookedIngredients.FindAll(needed.Contains).Count;
            bool better = best == null
                || (isTarget && !bestIsTarget)
                || (isTarget == bestIsTarget && uncooked > bestUncooked)
                || (isTarget == bestIsTarget && uncooked == bestUncooked && missing < bestMissing);
            if (better)
            {
                best = recipe;
                bestMissing = missing;
                bestIsTarget = isTarget;
                bestUncooked = uncooked;
            }
        }
        return best;
    }

    /// <summary>
    /// 고른 재료를 맞는 재료 / 엉뚱한 재료로 나눈다. 기준은 완성된 레시피, 없으면 주제 요리의 재료 전체.
    /// 엉뚱한 재료는 wrong에 담고, 맞는 재료 개수를 돌려준다
    /// </summary>
    private static int SplitIngredients(RecipeBook.Recipe made, Dish target, List<Ingredient> wrong)
    {
        wrong.Clear();
        var allowed = made != null ? new List<Ingredient>(made.Ingredients) : RecipeBook.GetIngredients(target);
        int matched = 0;
        foreach (Ingredient ingredient in GameSession.SelectedIngredients)
        {
            if (allowed.Contains(ingredient)) matched++;
            else wrong.Add(ingredient);
        }
        return matched;
    }

    private static int RollRivalScore(ScoreSettings s, System.Random rng)
    {
        int range = Mathf.Max(0, s.rivalRandomRange);
        return Mathf.Max(0, s.RivalBase(GameSession.Difficulty) + rng.Next(-range, range + 1));
    }
}

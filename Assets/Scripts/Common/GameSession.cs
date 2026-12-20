using System.Collections.Generic;
using UnityEngine;

/// <summary>미니게임 한 번의 결과</summary>
public readonly struct MinigameResult
{
    public Ingredient Ingredient { get; }
    public MinigameType Type { get; }
    public bool Success { get; }

    public MinigameResult(Ingredient ingredient, MinigameType type, bool success)
    {
        Ingredient = ingredient;
        Type = type;
        Success = success;
    }
}

/// <summary>
/// 한 판의 진행 상황을 씬이 바뀌어도 유지하는 저장소.
/// 시작 화면 → 대기 화면 → 미니게임 → 평가 화면이 모두 여기에 기록하고 읽는다.
///
/// 누가 무엇을 부르나
/// - 시작 화면: StartNewRound(난이도)
/// - 대기 화면: SetupTheme() → 주제(요리 종류)·레시피북 공개 재료 결정, RecipeBook.GetRecipes()로 세부 레시피 표시
///             TrySelectIngredient() / DeselectIngredient() (2~4개, 소스는 개수에서 제외), CanStartCooking
/// - 미니게임: GetCookingQueue()로 할 미니게임 순서를 받고, 끝나면 ReportMinigame(...)
/// - 전체 타이머: TotalTimeSeconds, RemainingTimeSeconds
/// - 평가 화면: 위 값으로 점수 계산
/// </summary>
public static class GameSession
{
    public const int MinSelectedIngredients = 2;
    public const int MaxSelectedIngredients = 4;

    /// <summary>미니게임 성공 시 박수 / 실패 시 야유 기본 점수</summary>
    public const int DefaultApplausePoints = 5;
    public const int DefaultBooPoints = 8; // 실패 감점을 박수(5)보다 크게: 재료 많은 요리의 위험 부담 (팀 밸런스 결정)

    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;

    /// <summary>
    /// 대기 화면에서 뽑은 주제 재료 ("새우이(가) 주인공인 요리"의 새우). 이 재료가 들어간 레시피면 주제를 맞춘 것.
    /// 대기 화면을 거치지 않으면 null (그때는 TargetDish 하나만 주제)
    /// </summary>
    public static Ingredient? ThemeIngredient { get; set; }

    /// <summary>레시피가 이번 판 주제에 맞는지: 주제 재료가 있으면 그 재료가 들어간 레시피, 없으면 주제 요리와 같은 종류</summary>
    public static bool MatchesTheme(RecipeBook.Recipe recipe)
    {
        if (recipe == null) return false;
        if (ThemeIngredient.HasValue)
        {
            foreach (Ingredient ingredient in recipe.Ingredients)
            {
                if (ingredient == ThemeIngredient.Value) return true;
            }
            return false;
        }
        return recipe.Dish == TargetDish;
    }

    /// <summary>이번 판 주제가 가리키는 요리 (심사위원이 원하는 요리)</summary>
    public static Dish TargetDish { get; set; } = Dish.None;

    /// <summary>심사위원이 처음 제시한 재료 (레시피북에 공개된 재료)</summary>
    public static readonly List<Ingredient> RevealedIngredients = new List<Ingredient>();

    /// <summary>심사위원이 말하지 않은 히든 재료 (레시피북의 ? 칸). 쓰면 추가 점수</summary>
    public static readonly List<Ingredient> HiddenIngredients = new List<Ingredient>();

    /// <summary>플레이어가 고른 재료 (2~4개)</summary>
    public static readonly List<Ingredient> SelectedIngredients = new List<Ingredient>();

    public static readonly List<MinigameResult> MinigameResults = new List<MinigameResult>();

    /// <summary>고르기만 하고 조리하지 않은 채 제출한 재료 (요리에는 안 들어가고, 미완성 요리의 "빠진 재료"로 감점)</summary>
    public static readonly List<Ingredient> UncookedIngredients = new List<Ingredient>();

    /// <summary>퍼포먼스 점수 (관객 박수는 +, 야유는 −). 음수가 될 수 있다</summary>
    public static int PerformanceScore { get; private set; }
    public static int ApplauseCount { get; private set; }
    public static int BooCount { get; private set; }

    public static float TotalTimeSeconds { get; set; } = 180f;
    public static float RemainingTimeSeconds { get; set; }

    /// <summary>지금 진행 중인 미니게임의 재료 (요리 화면에서 미니게임 씬으로 넘어가기 전에 설정)</summary>
    public static Ingredient? CurrentIngredient { get; set; }

    public static bool IsTimeUp => RemainingTimeSeconds <= 0f;

    /// <summary>
    /// 전역 제한 시간(7분)이 끝나 요리를 마치지 못한 판인지.
    /// true면 남은 미니게임은 모두 취소되고, 평가 화면은 0점으로 처리한다 (GlobalTimeUp이 켠다)
    /// </summary>
    public static bool TimedOut { get; private set; }

    /// <summary>제한 시간 종료: 남은 시간을 0으로 만들고 이번 판을 시간 초과로 표시</summary>
    public static void MarkTimedOut()
    {
        TimedOut = true;
        RemainingTimeSeconds = 0f;
        CurrentIngredient = null;
    }

    /// <summary>새 타이머가 시작될 때 지난 판의 시간 초과 표시를 지운다</summary>
    public static void ClearTimedOut() => TimedOut = false;

    /// <summary>전체 타이머를 흘린다. 요리 화면·미니게임 중 한 곳에서만 매 프레임 호출할 것</summary>
    public static void TickTimer(float deltaSeconds)
    {
        RemainingTimeSeconds = Mathf.Max(0f, RemainingTimeSeconds - deltaSeconds);
    }

    /// <summary>대기 화면을 거쳐 재료가 정해졌는지</summary>
    public static bool HasData => TimedOut || TargetDish != Dish.None || SelectedIngredients.Count > 0;

    /// <summary>새 판 시작: 난이도만 남기고 모두 비운다</summary>
    public static void StartNewRound(Difficulty difficulty)
    {
        Difficulty = difficulty;
        TargetDish = Dish.None;
        RevealedIngredients.Clear();
        HiddenIngredients.Clear();
        SelectedIngredients.Clear();
        MinigameResults.Clear();
        UncookedIngredients.Clear();
        PerformanceScore = 0;
        ApplauseCount = 0;
        BooCount = 0;
        RemainingTimeSeconds = TotalTimeSeconds;
        CurrentIngredient = null;
        TimedOut = false;
    }

    /// <summary>관객 박수: 퍼포먼스 점수 +points</summary>
    public static void AddApplause(int points)
    {
        PerformanceScore += Mathf.Abs(points);
        ApplauseCount++;
    }

    /// <summary>관객 야유: 퍼포먼스 점수 −points</summary>
    public static void AddBoo(int points)
    {
        PerformanceScore -= Mathf.Abs(points);
        BooCount++;
    }

    public static void RecordMinigame(Ingredient ingredient, MinigameType type, bool success)
    {
        MinigameResults.Add(new MinigameResult(ingredient, type, success));
    }

    /// <summary>
    /// 미니게임이 끝났을 때 한 번 부른다. 결과를 기록하고 성공이면 박수, 실패면 야유.
    /// 미니게임 도중 따로 박수·야유를 주고 싶으면 AddApplause / AddBoo를 직접 쓰면 된다.
    /// </summary>
    public static void ReportMinigame(Ingredient ingredient, MinigameType type, bool success,
        int applausePoints = DefaultApplausePoints, int booPoints = DefaultBooPoints)
    {
        RecordMinigame(ingredient, type, success);
        if (success) AddApplause(applausePoints);
        else AddBoo(booPoints);
    }

    /// <summary>
    /// 대기 화면 진입 시: 주제 요리를 정하고, 난이도에 맞춰 레시피북 공개 재료와
    /// 심사위원이 몰래 선호하는 히든 재료 1개를 고른다.
    /// target을 비우면 4가지 요리 중 랜덤.
    /// </summary>
    public static void SetupTheme(Dish target = Dish.None, System.Random rng = null)
    {
        rng ??= new System.Random();
        if (target == Dish.None)
        {
            // 주제 재료가 있으면 그 재료가 들어가는 요리 중에서 고른다 (대기 화면 주제와 맞춤)
            var dishChoices = new List<Dish>();
            foreach (Dish dish in RecipeBook.AllDishes)
            {
                if (!ThemeIngredient.HasValue || RecipeBook.Contains(dish, ThemeIngredient.Value)) dishChoices.Add(dish);
            }
            if (dishChoices.Count == 0) dishChoices.AddRange(RecipeBook.AllDishes);
            target = dishChoices[rng.Next(dishChoices.Count)];
        }

        TargetDish = target;
        RevealedIngredients.Clear();
        HiddenIngredients.Clear();
        SelectedIngredients.Clear();

        List<Ingredient> recipe = RecipeBook.GetIngredients(target);
        Shuffle(recipe, rng);

        int reveal = RecipeBook.RevealCount(Difficulty, recipe.Count);
        for (int i = 0; i < reveal; i++) RevealedIngredients.Add(recipe[i]);

        // 히든 재료: 가능하면 공개되지 않은 재료 중에서 (소스처럼 넣기만 하는 재료는 제외)
        var candidates = new List<Ingredient>();
        for (int i = reveal; i < recipe.Count; i++)
        {
            if (!RecipeBook.IsFree(recipe[i])) candidates.Add(recipe[i]);
        }
        if (candidates.Count == 0) candidates = recipe.FindAll(i => !RecipeBook.IsFree(i));
        if (candidates.Count > 0) HiddenIngredients.Add(candidates[rng.Next(candidates.Count)]);
    }

    /// <summary>레시피북에서 이 재료를 보여 줘도 되는지 (안 되면 ? 칸)</summary>
    public static bool IsRevealed(Ingredient ingredient) => RevealedIngredients.Contains(ingredient);

    /// <summary>선택 개수에 세는 재료 수 (소스처럼 넣기만 하는 재료는 제외)</summary>
    public static int CountedSelection => SelectedIngredients.FindAll(i => !RecipeBook.IsFree(i)).Count;

    public static bool CanStartCooking =>
        CountedSelection >= MinSelectedIngredients && CountedSelection <= MaxSelectedIngredients;

    /// <summary>재료 선택. 이미 골랐거나 4개가 찼으면 false</summary>
    public static bool TrySelectIngredient(Ingredient ingredient)
    {
        if (SelectedIngredients.Contains(ingredient)) return false;
        if (!RecipeBook.IsFree(ingredient) && CountedSelection >= MaxSelectedIngredients) return false;
        SelectedIngredients.Add(ingredient);
        return true;
    }

    public static bool DeselectIngredient(Ingredient ingredient) => SelectedIngredients.Remove(ingredient);

    /// <summary>
    /// 고른 재료로 해야 할 미니게임 순서 (고른 순서대로, 소스처럼 넣기만 하는 재료는 맨 뒤).
    /// 새우처럼 한 재료에 미니게임이 2개(자르기 → 튀기기)일 수 있고, Step.Cut에 자르는 방법이 들어 있다.
    /// </summary>
    public static List<RecipeBook.Step> GetCookingQueue()
    {
        var queue = new List<RecipeBook.Step>();
        foreach (bool free in new[] { false, true })
        {
            foreach (Ingredient ingredient in SelectedIngredients)
            {
                if (RecipeBook.IsFree(ingredient) != free) continue;
                queue.AddRange(RecipeBook.GetSteps(TargetDish, ingredient));
            }
        }
        return queue;
    }

    private static void Shuffle<T>(IList<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}

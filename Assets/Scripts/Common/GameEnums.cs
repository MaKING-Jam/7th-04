// 게임 전체에서 함께 쓰는 종류(enum)와 한국어 표시 이름

/// <summary>난이도 (하 / 중 / 상)</summary>
public enum Difficulty
{
    Easy,
    Normal,
    Hard
}

/// <summary>재료 10가지</summary>
public enum Ingredient
{
    SpaghettiNoodle, // 스파게티면
    Rice,            // 쌀
    Meat,            // 고기
    Tomato,          // 토마토
    Lettuce,         // 양상추
    Mushroom,        // 버섯
    Egg,             // 달걀
    Fish,            // 생선
    Shrimp,          // 새우
    TomatoSauce      // 스파게티 토마토 소스 (볶을 때 뿌리기만 함)
}

/// <summary>만들 수 있는 요리. None은 어떤 레시피와도 맞지 않는 요리</summary>
public enum Dish
{
    None,
    Sushi,
    Burger,
    Spaghetti,
    Salad
}

/// <summary>미니게임 4종</summary>
public enum MinigameType
{
    Cut,     // 자르기 (드래그)
    StirFry, // 볶기·굽기 (스페이스 타이밍)
    DeepFry, // 튀기기 (A/D로 기름 피하기)
    Boil     // 삶기·밥 하기 (A/D로 불 온도 맞추기)
}

public static class GameText
{
    public static string ToKorean(this Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => "하",
        Difficulty.Normal => "중",
        Difficulty.Hard => "상",
        _ => difficulty.ToString()
    };

    public static string ToKorean(this Ingredient ingredient) => ingredient switch
    {
        Ingredient.SpaghettiNoodle => "스파게티면",
        Ingredient.Rice => "쌀",
        Ingredient.Meat => "고기",
        Ingredient.Tomato => "토마토",
        Ingredient.Lettuce => "양상추",
        Ingredient.Mushroom => "버섯",
        Ingredient.Egg => "달걀",
        Ingredient.Fish => "생선",
        Ingredient.Shrimp => "새우",
        Ingredient.TomatoSauce => "토마토 소스",
        _ => ingredient.ToString()
    };

    public static string ToKorean(this Dish dish) => dish switch
    {
        Dish.Sushi => "초밥",
        Dish.Burger => "햄버거",
        Dish.Spaghetti => "스파게티",
        Dish.Salad => "샐러드",
        Dish.None => "정체불명의 요리",
        _ => dish.ToString()
    };

    public static string ToKorean(this MinigameType type) => type switch
    {
        MinigameType.Cut => "자르기",
        MinigameType.StirFry => "볶기·굽기",
        MinigameType.DeepFry => "튀기기",
        MinigameType.Boil => "삶기·밥 하기",
        _ => type.ToString()
    };
}

using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 대기화면(01-2_Waiting)에서 고른 난이도를 모든 미니게임에 자동으로 전달한다.
///
/// - 대기화면 버튼은 GameSessionManager.difficulty를 바꾸고,
///   자르기·삶기·볶기 미니게임과 평가(라이벌 점수)는 GameSession.Difficulty를 읽는다.
///   이 둘을 매 프레임, 그리고 씬이 열릴 때(미니게임 Start 전에) 맞춰 준다.
/// - 튀기기(03-3_Frying)는 난이도 값을 따로 읽지 않으므로, 씬이 열릴 때
///   기름 생성 주기(spawnInterval)와 낙하 속도(OilDrop.fallSpeed)를 난이도에 맞게 바꿔 준다.
///   (팀원 스크립트 FryingGameManager / OilDrop은 수정하지 않음)
///
/// 게임이 켜질 때 스스로 생겨서 씬이 바뀌어도 남는다. 씬에 따로 놓을 필요 없음.
/// </summary>
public class DifficultySync : MonoBehaviour
{
    [System.Serializable]
    public struct FryingTuning
    {
        public float spawnInterval; // 기름이 몇 초마다 하나씩 떨어지는지 (짧을수록 어려움)
        public float fallSpeed;     // 기름 낙하 속도 (빠를수록 어려움)
    }

    // 보통 = 튀기기 씬에 원래 들어 있던 값 (0.7초마다, 속도 5)
    public static FryingTuning FryingEasy = new FryingTuning { spawnInterval = 0.95f, fallSpeed = 4f };
    public static FryingTuning FryingNormal = new FryingTuning { spawnInterval = 0.7f, fallSpeed = 5f };
    public static FryingTuning FryingHard = new FryingTuning { spawnInterval = 0.5f, fallSpeed = 6.5f };

    private static DifficultySync instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        var go = new GameObject("DifficultySync");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DifficultySync>();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void Update() => SyncFromManager();

    /// <summary>대기화면에서 고른 난이도(GameSessionManager)를 게임 공용 데이터(GameSession)에 반영</summary>
    public static void SyncFromManager()
    {
        GameSessionManager session = GameSessionManager.Instance;
        if (session == null) return;
        GameSession.Difficulty = ToDifficulty(session.difficulty);
        GameSession.ThemeIngredient = ThemeFromIcon(session.CurrentTheme.icon);
    }

    /// <summary>대기 화면 주제 아이콘(Topic_Shrimp 등) 이름으로 주제 재료를 알아낸다</summary>
    public static Ingredient? ThemeFromIcon(Sprite icon)
    {
        if (icon == null) return null;
        string name = icon.name;
        if (name.Contains("Shrimp")) return Ingredient.Shrimp;
        if (name.Contains("Fish")) return Ingredient.Fish;
        if (name.Contains("Egg")) return Ingredient.Egg;
        if (name.Contains("Meat")) return Ingredient.Meat;
        if (name.Contains("Rice")) return Ingredient.Rice;
        if (name.Contains("Tomato")) return Ingredient.Tomato;
        if (name.Contains("Lettuce")) return Ingredient.Lettuce;
        if (name.Contains("Bun")) return Ingredient.Bun;
        if (name.Contains("Spaghetti") || name.Contains("Noodle")) return Ingredient.SpaghettiNoodle;
        return null;
    }

    public static Difficulty ToDifficulty(GameDifficulty value) => value switch
    {
        GameDifficulty.Easy => Difficulty.Easy,
        GameDifficulty.Hard => Difficulty.Hard,
        _ => Difficulty.Normal
    };

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 씬이 열리는 시점은 미니게임들의 Start보다 앞이라, 여기서 맞추면 시작부터 고른 난이도로 돈다
        SyncFromManager();
        ApplyFryingDifficulty();
    }

    private static void ApplyFryingDifficulty()
    {
        FryingGameManager frying = FindObjectOfType<FryingGameManager>();
        if (frying == null || frying.oilPrefab == null) return;

        FryingTuning tuning = GameSession.Difficulty switch
        {
            Difficulty.Easy => FryingEasy,
            Difficulty.Hard => FryingHard,
            _ => FryingNormal
        };
        frying.spawnInterval = tuning.spawnInterval;

        // 프리팹 원본을 바꾸면 에디터에서 파일이 바뀌어 버리므로, 이 씬에서만 쓰는 복사본을 만들어 바꾼다.
        // 꺼 둔 부모 아래에 두면 복사본 자체는 화면에 안 나오고, 여기서 새로 찍어 낸 기름만 켜진 상태로 생긴다.
        var holder = new GameObject("OilTemplate (DifficultySync)");
        holder.SetActive(false);
        GameObject template = Instantiate(frying.oilPrefab, holder.transform);
        template.name = frying.oilPrefab.name;
        OilDrop drop = template.GetComponent<OilDrop>();
        if (drop != null) drop.fallSpeed = tuning.fallSpeed;
        frying.oilPrefab = template;
    }
}

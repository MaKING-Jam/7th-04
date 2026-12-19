using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WaitingScreenUI : MonoBehaviour
{
    [Header("타이머")]
    public TMP_Text topTimerText;

    [Header("주제 (아이콘 랜덤 + 고정 문구)")]
    public Image themeIconImage;
    public TMP_Text themeSuffixText; // TopicFrame 안의 TopicText (이(가) 주인공인 요리)
    public string themeSuffix = "이(가) 주인공인 요리";

    [Header("난이도 버튼")]
    public Button easyButton;
    public Button normalButton;
    public Button hardButton;

    [Header("난이도 버튼 이미지 (Default / Selected)")]
    public Image easyButtonImage;
    public Sprite easyDefaultSprite;
    public Sprite easySelectedSprite;

    public Image normalButtonImage;
    public Sprite normalDefaultSprite;
    public Sprite normalSelectedSprite;

    public Image hardButtonImage;
    public Sprite hardDefaultSprite;
    public Sprite hardSelectedSprite;

    [Header("이동")]
    public Button rerollThemeButton;
    public Button startGameButton;
    public string firstMinigameSceneName = "03-3_Frying";

    private void Start()
    {
        var session = GameSessionManager.Instance;
        if (session == null) return;

        if (themeSuffixText)
            themeSuffixText.text = themeSuffix;

        session.remainingSeconds = session.totalDurationSeconds;
        session.isTimerRunning = false;
        RefreshTimerText(session.remainingSeconds);

        session.RollRandomTheme();
        RefreshThemeUI();
        RefreshDifficultyButtons();

        easyButton?.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Easy));
        normalButton?.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Normal));
        hardButton?.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Hard));
        rerollThemeButton?.onClick.AddListener(OnClickReroll);
        startGameButton?.onClick.AddListener(OnClickStartGame);
    }

    private void OnEnable()
    {
        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.OnTimerChanged += RefreshTimerText;
    }

    private void OnDisable()
    {
        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.OnTimerChanged -= RefreshTimerText;
    }

    private void SelectDifficulty(GameDifficulty diff)
    {
        GameSessionManager.Instance?.SetDifficulty(diff);
        RefreshDifficultyButtons();
    }

    private void OnClickReroll()
    {
        var session = GameSessionManager.Instance;
        if (session == null) return;

        session.RollRandomTheme();
        RefreshThemeUI();
    }

    private void OnClickStartGame()
    {
        var session = GameSessionManager.Instance;
        if (session != null)
            session.StartGlobalTimer(resetToFull: true);

        SceneManager.LoadScene(firstMinigameSceneName);
    }

    private void RefreshTimerText(float sec)
    {
        if (topTimerText)
            topTimerText.text = GameSessionManager.FormatMMSS(sec);
    }

    private void RefreshThemeUI()
    {
        var session = GameSessionManager.Instance;
        if (session == null) return;

        var theme = session.CurrentTheme;
        if (themeIconImage)
        {
            themeIconImage.sprite = theme.icon;
            themeIconImage.enabled = theme.icon != null;
            themeIconImage.preserveAspect = true;
        }
    }

    private void RefreshDifficultyButtons()
    {
        var session = GameSessionManager.Instance;
        if (session == null) return;

        var diff = session.difficulty;
        ApplyButtonSprite(easyButtonImage, easyDefaultSprite, easySelectedSprite, diff == GameDifficulty.Easy);
        ApplyButtonSprite(normalButtonImage, normalDefaultSprite, normalSelectedSprite, diff == GameDifficulty.Normal);
        ApplyButtonSprite(hardButtonImage, hardDefaultSprite, hardSelectedSprite, diff == GameDifficulty.Hard);
    }

    private void ApplyButtonSprite(Image target, Sprite defaultSprite, Sprite selectedSprite, bool isSelected)
    {
        if (!target) return;
        target.sprite = isSelected ? selectedSprite : defaultSprite;
        target.preserveAspect = true;
    }
}
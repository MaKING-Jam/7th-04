using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameDifficulty
{
    Easy,
    Normal,
    Hard
}

[Serializable]
public struct ThemeOption
{
    public string label; // 인스펙터 구분용 메모(치즈, 고추 등) - 안 써도 됨
    public Sprite icon;  // 랜덤으로 바뀔 재료 아이콘 이미지
}

public class GameSessionManager : MonoBehaviour
{
    public static GameSessionManager Instance { get; private set; }

    [Header("난이도 & 주제")]
    public GameDifficulty difficulty = GameDifficulty.Normal;
    public List<ThemeOption> themes = new List<ThemeOption>();
    public int currentThemeIndex = -1;

    [Header("전체 타이머 (기본 7분 = 420초)")]
    public float totalDurationSeconds = 420f;
    public float remainingSeconds = 420f;
    public bool isTimerRunning = false;

    public event Action<float> OnTimerChanged;
    public event Action OnTimerExpired;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        remainingSeconds = totalDurationSeconds;
    }

    void Update()
    {
        if (!isTimerRunning) return;

        remainingSeconds = Mathf.Max(0f, remainingSeconds - Time.deltaTime);
        OnTimerChanged?.Invoke(remainingSeconds);

        if (remainingSeconds <= 0f)
        {
            isTimerRunning = false;
            OnTimerExpired?.Invoke();
        }
    }

    public void SetDifficulty(GameDifficulty next) => difficulty = next;

    public ThemeOption RollRandomTheme()
    {
        if (themes == null || themes.Count == 0)
            return new ThemeOption { label = "기본", icon = null };

        currentThemeIndex = UnityEngine.Random.Range(0, themes.Count);
        return themes[currentThemeIndex];
    }

    public ThemeOption CurrentTheme =>
        (themes != null && currentThemeIndex >= 0 && currentThemeIndex < themes.Count)
            ? themes[currentThemeIndex]
            : (themes != null && themes.Count > 0 ? themes[0] : new ThemeOption());

    public void StartGlobalTimer(bool resetToFull = false)
    {
        if (resetToFull) remainingSeconds = totalDurationSeconds;
        isTimerRunning = true;
    }

    public void StopGlobalTimer() => isTimerRunning = false;

    public static string FormatMMSS(float seconds)
    {
        int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        int m = total / 60;
        int s = total % 60;
        return $"{m:00}:{s:00}";
    }
}
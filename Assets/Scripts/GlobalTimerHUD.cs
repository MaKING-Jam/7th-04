using TMPro;
using UnityEngine;

public class GlobalTimerHUD : MonoBehaviour
{
    [Header("전역 7분 타이머 텍스트")]
    public TMP_Text timerText;

    private void OnEnable()
    {
        var session = GameSessionManager.Instance;
        if (session == null) return;

        session.OnTimerChanged += HandleTimerChanged;
        HandleTimerChanged(session.remainingSeconds);
    }

    private void OnDisable()
    {
        if (GameSessionManager.Instance != null)
            GameSessionManager.Instance.OnTimerChanged -= HandleTimerChanged;
    }

    private void HandleTimerChanged(float remainingSeconds)
    {
        if (timerText != null)
            timerText.text = GameSessionManager.FormatMMSS(remainingSeconds);
    }
}
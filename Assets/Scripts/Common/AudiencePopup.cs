using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 관객 반응 팝업 (화면 우측 상단). 미니게임 어디서나 Show로 띄운다.
/// 피그마 코멘트: "환호 및 야유할 때 우측 상단에 팝업 + 실시간으로 얻은 점수 표시"
/// performanceText를 연결해 두면 퍼포먼스 점수도 함께 갱신한다.
/// </summary>
public class AudiencePopup : MonoBehaviour
{
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text performanceText;
    [SerializeField] private float showSeconds = 1.2f;
    [SerializeField] private Color applauseColor = new Color(0.18f, 0.6f, 0.33f);
    [SerializeField] private Color booColor = new Color(0.85f, 0.25f, 0.2f);

    private Coroutine hideRoutine;

    private void Awake()
    {
        if (popupRoot != null) popupRoot.SetActive(false);
        RefreshPerformance();
    }

    /// <summary>박수: 퍼포먼스 +points 반영 후 팝업</summary>
    public void Applause(int points, string message = "좋아요! 관객 박수")
    {
        GameSession.AddApplause(points);
        Show($"{message} +{Mathf.Abs(points)}", applauseColor);
    }

    /// <summary>야유: 퍼포먼스 −points 반영 후 팝업</summary>
    public void Boo(int points, string message = "우우~ 관객 야유")
    {
        GameSession.AddBoo(points);
        Show($"{message} -{Mathf.Abs(points)}", booColor);
    }

    public void Show(string message, Color color)
    {
        if (messageText != null) messageText.text = message;
        if (background != null) background.color = color;
        if (popupRoot != null) popupRoot.SetActive(true);
        RefreshPerformance();

        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(HideLater());
    }

    public void RefreshPerformance()
    {
        if (performanceText != null) performanceText.text = $"퍼포먼스 점수 {GameSession.PerformanceScore}";
    }

    private IEnumerator HideLater()
    {
        yield return new WaitForSeconds(showSeconds);
        if (popupRoot != null) popupRoot.SetActive(false);
    }
}

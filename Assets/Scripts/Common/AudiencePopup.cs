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
    [Header("관객 그림 (있으면 색 상자 대신 그림 + 점수만)")]
    [SerializeField] private Sprite applauseSprite;
    [SerializeField] private Sprite booSprite;
    [SerializeField] private Color applauseTextColor = new Color(1f, 0.85f, 0.25f);
    [SerializeField] private Color booTextColor = new Color(0.95f, 0.3f, 0.25f);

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
        SoundFx.Play(SoundFx.Cheer);
        if (applauseSprite != null) ShowArt(applauseSprite, $"+{Mathf.Abs(points)}", applauseTextColor);
        else Show($"{message} +{Mathf.Abs(points)}", applauseColor);
    }

    /// <summary>야유: 퍼포먼스 −points 반영 후 팝업</summary>
    public void Boo(int points, string message = "우우~ 관객 야유")
    {
        GameSession.AddBoo(points);
        SoundFx.Play(SoundFx.Boo);
        if (booSprite != null) ShowArt(booSprite, $"-{Mathf.Abs(points)}", booTextColor);
        else Show($"{message} -{Mathf.Abs(points)}", booColor);
    }

    public void Show(string message, Color color)
    {
        if (messageText != null) messageText.text = message;
        if (background != null) background.color = color;
        Open();
    }

    /// <summary>환호/야유 관객 그림 팝업 + 점수 글자</summary>
    private void ShowArt(Sprite art, string points, Color textColor)
    {
        if (background != null)
        {
            background.sprite = art;
            background.color = Color.white;
            background.preserveAspect = true;
        }
        if (messageText != null)
        {
            messageText.text = points;
            messageText.color = textColor;
        }
        Open();
    }

    private void Open()
    {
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
        // 튀어나오듯 살짝 커졌다 돌아온 뒤, showSeconds 동안 보였다가 사라진다
        Transform t = popupRoot != null ? popupRoot.transform : null;
        float elapsed = 0f;
        while (t != null && elapsed < 0.2f)
        {
            elapsed += Time.deltaTime;
            float k = elapsed / 0.2f;
            t.localScale = Vector3.one * (k < 0.6f ? Mathf.Lerp(0.7f, 1.08f, k / 0.6f) : Mathf.Lerp(1.08f, 1f, (k - 0.6f) / 0.4f));
            yield return null;
        }
        if (t != null) t.localScale = Vector3.one;
        yield return new WaitForSeconds(showSeconds);
        if (popupRoot != null) popupRoot.SetActive(false);
    }
}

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

    [Header("관객 효과음 (볼륨·길이·페이드)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip cheerClip;
    [SerializeField] private AudioClip booClip;
    [SerializeField, Range(0f, 1f)] private float reactionVolume = 0.45f;
    [SerializeField, Range(0f, 2f)] private float cheerVolumeScale = 1.0f;
    [SerializeField, Range(0f, 2f)] private float booVolumeScale = 0.45f; // 야유만 낮춤
    [SerializeField] private float maxSfxSeconds = 0.7f;
    [SerializeField] private float fadeOutSeconds = 0.25f;

    private Coroutine hideRoutine;
    private Coroutine sfxRoutine;

    private void Awake()
    {

        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        // 씬에 소리가 연결되지 않은 미니게임(자르기·삶기 등)도 공용 효과음으로 재생되게
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        if (cheerClip == null) cheerClip = SoundFx.GetClip(SoundFx.Cheer);
        if (booClip == null) booClip = SoundFx.GetClip(SoundFx.Boo);
        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
        }

        if (popupRoot != null) popupRoot.SetActive(false);
        RefreshPerformance();
    }


    public void Applause(int points, string message = "좋아요! 관객 박수")
    {
        GameSession.AddApplause(points);
        if (cheerClip != null) PlayReactionSfx(cheerClip, cheerVolumeScale);
        if (applauseSprite != null) ShowArt(applauseSprite, $"+{Mathf.Abs(points)}", applauseTextColor);
        else Show($"{message} +{Mathf.Abs(points)}", applauseColor);
    }

    public void Boo(int points, string message = "우우~ 관객 야유")
    {
        GameSession.AddBoo(points);
        if (booClip != null) PlayReactionSfx(booClip, booVolumeScale);
        if (booSprite != null) ShowArt(booSprite, $"-{Mathf.Abs(points)}", booTextColor);
        else Show($"{message} -{Mathf.Abs(points)}", booColor);
    }

    private void PlayReactionSfx(AudioClip clip, float volumeScale)
    {
        if (clip == null || sfxSource == null) return;

        if (sfxRoutine != null) StopCoroutine(sfxRoutine);
        sfxRoutine = StartCoroutine(PlayTrimmedAndFade(clip, volumeScale));
    }

    private IEnumerator PlayTrimmedAndFade(AudioClip clip, float volumeScale)
    {
        float targetVolume = Mathf.Clamp01(reactionVolume * volumeScale);
        float clipLimit = clip.length > 0f ? Mathf.Min(maxSfxSeconds, clip.length) : maxSfxSeconds;
        float fade = Mathf.Min(fadeOutSeconds, clipLimit);
        float hold = Mathf.Max(0f, clipLimit - fade);

        sfxSource.Stop();
        sfxSource.clip = clip;
        sfxSource.volume = targetVolume;
        sfxSource.Play();

        if (hold > 0f)
            yield return new WaitForSeconds(hold);

        float t = 0f;
        while (t < fade)
        {
            t += Time.deltaTime;
            float k = fade > 0f ? Mathf.Clamp01(t / fade) : 1f;
            sfxSource.volume = Mathf.Lerp(targetVolume, 0f, k);
            yield return null;
        }

        sfxSource.Stop();
        sfxSource.volume = targetVolume;
        sfxRoutine = null;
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

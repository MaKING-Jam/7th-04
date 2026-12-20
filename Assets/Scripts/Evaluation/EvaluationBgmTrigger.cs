using System.Collections;
using System.Reflection;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class EvaluationBgmTrigger : MonoBehaviour
{
    [Header("전환 감지 대상 (04 평가 화면 Result Panel)")]
    [Tooltip("비워두면 씬의 EvaluationManager에서 resultPanel을 자동 탐색")]
    [SerializeField] private GameObject targetPanel;
    [SerializeField] private bool autoFindFromEvaluationManager = true;

    [Header("재생할 브금 설정")]
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private bool loop = true;
    [SerializeField, Range(0f, 1f)] private float targetVolume = 0.6f;
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private bool playOnce = true;

    [Header("기존 BGM 매니저 볼륨 같이 낮출지 (선택)")]
    [SerializeField] private bool duckExistingBgm = true;
    [SerializeField, Range(0f, 1f)] private float duckedBgmVolume = 0.1f;

    [Header("디버그")]
    [SerializeField] private bool logDebug = false;

    private AudioSource audioSource;
    private Coroutine fadeCoroutine;
    private bool wasTargetActive;
    private bool hasTriggered;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.mute = false;
        audioSource.loop = loop;
        audioSource.volume = 0f;

        if (bgmClip != null)
        {
            audioSource.clip = bgmClip;
        }

        ResolveTargetPanelIfNeeded();
    }

    private void OnEnable()
    {
        ResolveTargetPanelIfNeeded();
        wasTargetActive = IsTargetActive();

        if (wasTargetActive && (!playOnce || !hasTriggered))
        {
            TriggerBgm();
        }
    }

    private void Update()
    {
        ResolveTargetPanelIfNeeded();

        bool isActive = IsTargetActive();
        if (isActive && !wasTargetActive)
        {
            if (!playOnce || !hasTriggered)
            {
                TriggerBgm();
            }
        }
        else if (!isActive && wasTargetActive && !playOnce)
        {
            StopBgm();
        }

        wasTargetActive = isActive;
    }

    public void TriggerBgm()
    {
        AudioClip clipToPlay = bgmClip != null ? bgmClip : audioSource.clip;
        if (clipToPlay == null)
        {
            if (logDebug) Debug.LogWarning("[EvaluationBgmTrigger] 재생할 AudioClip이 없습니다.");
            return;
        }

        hasTriggered = true;
        audioSource.enabled = true;
        audioSource.mute = false;
        audioSource.loop = loop;

        if (audioSource.clip != clipToPlay)
        {
            audioSource.clip = clipToPlay;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.volume = fadeDuration > 0f ? 0f : targetVolume;
            audioSource.Play();
        }

        if (duckExistingBgm && BGM.Instance != null)
        {
            BGM.Instance.SetSceneVolumeOverride(duckedBgmVolume, instant: fadeDuration <= 0f);
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        if (fadeDuration <= 0f)
        {
            audioSource.volume = targetVolume;
        }
        else
        {
            fadeCoroutine = StartCoroutine(FadeTo(targetVolume));
        }

        if (logDebug)
        {
            Debug.Log($"[EvaluationBgmTrigger] BGM 시작: clip={clipToPlay.name}, targetVol={targetVolume}");
        }
    }

    public void StopBgm()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        if (duckExistingBgm && BGM.Instance != null)
        {
            BGM.Instance.RestoreSceneVolume(instant: false);
        }
    }

    private bool IsTargetActive()
    {
        return targetPanel != null && targetPanel.activeInHierarchy;
    }

    private void ResolveTargetPanelIfNeeded()
    {
        if (targetPanel != null || !autoFindFromEvaluationManager)
        {
            return;
        }

        EvaluationManager manager = FindFirstObjectByType<EvaluationManager>();
        if (manager == null)
        {
            return;
        }

        FieldInfo field = typeof(EvaluationManager).GetField(
            "resultPanel",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        if (field != null)
        {
            targetPanel = field.GetValue(manager) as GameObject;
        }
    }

    private IEnumerator FadeTo(float target)
    {
        float start = audioSource.volume;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            audioSource.volume = Mathf.Lerp(start, target, elapsed / fadeDuration);
            yield return null;
        }

        audioSource.volume = target;
        fadeCoroutine = null;
    }

    private void OnDisable()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (duckExistingBgm && BGM.Instance != null)
        {
            BGM.Instance.RestoreSceneVolume(instant: false);
        }
    }
}
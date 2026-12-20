using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class BGM : MonoBehaviour
{
    public static BGM Instance { get; private set; }

    [Header("기본(풀 볼륨) 및 볼륨을 낮출 씬 목록")]
    public string defaultSceneName = "MainScene";
    public List<string> quietScenes = new List<string> { "ShopScene", "InventoryScene", "PauseScene" };

    [Header("진입 시 BGM 매니저를 파괴할 씬 목록 (시작 화면 등)")]
    public List<string> destroyOnLoadScenes = new List<string> { "01_Title" };

    [Header("볼륨 설정")]
    [Range(0f, 1f)] public float defaultVolume = 1.0f;
    [Range(0f, 1f)] public float quietVolume = 0.25f;
    public float fadeDuration = 0.5f;

    private AudioSource audioSource;
    private HashSet<string> quietSceneSet;
    private HashSet<string> destroySceneSet;
    private Coroutine fadeCoroutine;
    private bool isDestroying;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        quietSceneSet = new HashSet<string>();
        foreach (string s in quietScenes)
        {
            if (!string.IsNullOrWhiteSpace(s))
            {
                quietSceneSet.Add(s.Trim());
            }
        }

        destroySceneSet = new HashSet<string>();
        foreach (string s in destroyOnLoadScenes)
        {
            if (!string.IsNullOrWhiteSpace(s))
            {
                destroySceneSet.Add(s.Trim());
            }
        }

        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;

        SceneManager.sceneLoaded += OnSceneLoaded;

        // 첫 실행 씬이 곧바로 파괴 대상 씬인 경우 방어
        if (ShouldDestroyInScene(SceneManager.GetActiveScene().name))
        {
            DestroySelf();
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (isDestroying)
        {
            return;
        }

        ApplyVolumeForScene(SceneManager.GetActiveScene().name, instant: true);
        if (!audioSource.isPlaying && audioSource.clip != null)
        {
            audioSource.Play();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isDestroying)
        {
            return;
        }

        if (ShouldDestroyInScene(scene.name))
        {
            DestroySelf();
            return;
        }

        if (!audioSource.isPlaying && audioSource.clip != null)
        {
            audioSource.Play();
        }

        ApplyVolumeForScene(scene.name, instant: false);
        Debug.Log($"[BGM] scene='{scene.name}' mode={mode} vol={audioSource.volume}");
    }

    private bool ShouldDestroyInScene(string sceneName)
    {
        string normalized = sceneName?.Trim() ?? string.Empty;
        return destroySceneSet != null && destroySceneSet.Contains(normalized);
    }

    private void DestroySelf()
    {
        isDestroying = true;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (Instance == this)
        {
            Instance = null;
        }

        Destroy(gameObject);
    }

    private void ApplyVolumeForScene(string sceneName, bool instant)
    {
        if (audioSource == null)
        {
            return;
        }

        string normalized = sceneName?.Trim() ?? string.Empty;
        bool isQuietScene =
            (quietSceneSet != null && quietSceneSet.Contains(normalized)) ||
            (quietScenes != null && quietScenes.Exists(s => s != null && s.Trim() == normalized));

        float targetVolume = isQuietScene ? quietVolume : defaultVolume;
        Debug.Log($"[BGM] match={isQuietScene} target={targetVolume} normalized='{normalized}'");

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        if (instant || fadeDuration <= 0f)
        {
            audioSource.volume = targetVolume;
        }
        else
        {
            fadeCoroutine = StartCoroutine(FadeVolume(targetVolume));
        }
    }

    public void SetSceneVolumeOverride(float volume, bool instant = false)
    {
        if (audioSource == null)
        {
            return;
        }

        volume = Mathf.Clamp01(volume);
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        if (instant || fadeDuration <= 0f)
        {
            audioSource.volume = volume;
        }
        else
        {
            fadeCoroutine = StartCoroutine(FadeVolume(volume));
        }
    }

    public void RestoreSceneVolume(bool instant = false)
    {
        ApplyVolumeForScene(SceneManager.GetActiveScene().name, instant);
    }

    private IEnumerator FadeVolume(float targetVolume)
    {
        float startVolume = audioSource.volume;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / fadeDuration);
            yield return null;
        }

        audioSource.volume = targetVolume;
        fadeCoroutine = null;
    }
}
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

    [Header("볼륨 설정")]
    [Range(0f, 1f)] public float defaultVolume = 1.0f;
    [Range(0f, 1f)] public float quietVolume = 0.25f;
    public float fadeDuration = 0.5f;

    private AudioSource audioSource;
    private HashSet<string> quietSceneSet;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        quietSceneSet = new HashSet<string>(quietScenes);

        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void Start()
    {
        ApplyVolumeForScene(SceneManager.GetActiveScene().name, instant: true);
        if (!audioSource.isPlaying && audioSource.clip != null)
        {
            audioSource.Play();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!audioSource.isPlaying && audioSource.clip != null)
        {
            audioSource.Play();
        }

        ApplyVolumeForScene(scene.name, instant: false);
    }

    private void ApplyVolumeForScene(string sceneName, bool instant)
    {
        bool isQuietScene = quietSceneSet != null && quietSceneSet.Contains(sceneName);
        float targetVolume = isQuietScene ? quietVolume : defaultVolume;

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
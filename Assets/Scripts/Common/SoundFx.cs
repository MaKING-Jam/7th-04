using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 게임 공용 효과음. 소리 파일은 Assets/Resources/Audio/ 에 두고 이름으로 불러온다 (씬에 연결할 필요 없음).
/// - boo: 미니게임 관객 야유
/// - cheer: 미니게임 관객 박수 (추가 박수)
/// - drumroll: 심사위원 판정(시식 ~ 스포트라이트) 배경음
///
/// 처음 쓸 때 스스로 생겨서 씬이 바뀌어도 남는다.
/// </summary>
public class SoundFx : MonoBehaviour
{
    public const string Boo = "boo";
    public const string Cheer = "cheer";
    public const string DrumRoll = "drumroll";

    // AudiencePopup 기준(ReactionVolume 0.38, CheerScale 1.0, BooScale 0.45)
    private const float CheerDefaultScale = 0.38f;
    private const float BooDefaultScale = 0.171f; // 0.38 * 0.45
    private const float MinigameSceneScale = 1.0f; // 03-3에서 추가 감쇄 없음

    private const float ReactionMaxSeconds = 1.2f;       // 기존 1.2f -> 2.003-1, 03-3, 03-4 체감용 (원본 길이 넘어가면 자동으로 clip.length로 제한됨)
    private const float ReactionFadeOutSeconds = 0.15f;   // 기존 0.15f -> 0.25 끝부분 뚝 끊김 방지

    private static SoundFx instance;
    private AudioSource oneShot;
    private AudioSource reactionSource;
    private AudioSource loop;
    private Coroutine fadeRoutine;
    private Coroutine reactionFadeRoutine;

    // 드럼롤이 나오는 동안 잠시 멈춘 배경음 (드럼롤이 끝나면 다시 재생)
    private readonly System.Collections.Generic.List<AudioSource> pausedMusic = new System.Collections.Generic.List<AudioSource>();

    private static SoundFx Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("SoundFx");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SoundFx>();

                instance.oneShot = go.AddComponent<AudioSource>();
                instance.oneShot.playOnAwake = false;

                instance.reactionSource = go.AddComponent<AudioSource>();
                instance.reactionSource.playOnAwake = false;
                instance.reactionSource.loop = false;

                instance.loop = go.AddComponent<AudioSource>();
                instance.loop.playOnAwake = false;
                instance.loop.loop = true;
            }
            return instance;
        }
    }

    // 불러온 소리를 붙잡아 둔다. 붙잡지 않으면 씬이 바뀔 때 Unity가 "안 쓰는 에셋"으로 보고 내려 버려서
    // 미니게임이 끝나고 로비로 넘어가는 순간 환호 소리가 뚝 끊겼다
    private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

    private static AudioClip Load(string name)
    {
        if (Cache.TryGetValue(name, out AudioClip cached) && cached != null) return cached;
        AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
        if (clip != null)
        {
            clip.LoadAudioData(); // 처음 재생할 때 늦게 나오거나 앞이 잘리지 않게 미리 불러 둠
            Cache[name] = clip;
        }
        return clip;
    }

    /// <summary>효과음 파일 (다른 스크립트가 직접 재생할 때)</summary>
    public static AudioClip GetClip(string name) => Load(name);

    /// <summary>게임이 켜질 때 효과음을 미리 불러 두고, 소리를 들을 귀(AudioListener)를 챙긴다</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Preload()
    {
        Load(Boo);
        Load(Cheer);
        Load(DrumRoll);
        SoundFx fx = Instance;
        SceneManager.sceneLoaded -= fx.OnSceneLoaded;
        SceneManager.sceneLoaded += fx.OnSceneLoaded;
        fx.EnsureListener();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureListener();

    /// <summary>
    /// 씬에 AudioListener가 없으면(예: 결과 발표 씬) 어떤 소리도 안 들린다.
    /// 씬에 다른 귀가 없을 때만 이 오브젝트의 귀를 켜고, 있으면 꺼서 두 개가 겹치지 않게 한다
    /// </summary>
    private void EnsureListener()
    {
        AudioListener own = GetComponent<AudioListener>();
        if (own == null) own = gameObject.AddComponent<AudioListener>();
        bool other = false;
        foreach (AudioListener listener in FindObjectsOfType<AudioListener>())
        {
            if (listener != own && listener.enabled && listener.gameObject.activeInHierarchy)
            {
                other = true;
                break;
            }
        }
        own.enabled = !other;
    }

    private static bool IsMinigameScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        return sceneName.StartsWith("03-1")
            || sceneName.StartsWith("03-2")
            || sceneName.StartsWith("03-3")
            || sceneName.StartsWith("03-4");
    }

    private static float ResolveVolume(string name, float volume)
    {
        float finalVolume = volume;
        bool inMinigame = IsMinigameScene(SceneManager.GetActiveScene().name);

        if (name == Cheer)
        {
            finalVolume *= CheerDefaultScale;
            if (inMinigame) finalVolume *= MinigameSceneScale;
        }
        else if (name == Boo)
        {
            finalVolume *= BooDefaultScale;
            if (inMinigame) finalVolume *= MinigameSceneScale;
        }

        return Mathf.Clamp01(finalVolume);
    }

    /// <summary>효과음 한 번 재생 (환호/야유는 1.2초 길이 + 0.15초 페이드아웃 적용)</summary>
    public static void Play(string name, float volume = 1f)
    {
        AudioClip clip = Load(name);
        if (clip == null) return;

        float finalVolume = ResolveVolume(name, volume);
        SoundFx fx = Instance;

        if (name == Cheer || name == Boo)
        {
            
            if (fx.reactionFadeRoutine != null)
            {
                fx.StopCoroutine(fx.reactionFadeRoutine);
                fx.reactionFadeRoutine = null;
            }
            fx.reactionFadeRoutine = fx.StartCoroutine(fx.PlayReactionClip(clip, finalVolume));
            return;
        }

        fx.oneShot.PlayOneShot(clip, finalVolume);
    }

    private IEnumerator PlayReactionClip(AudioClip clip, float targetVolume)
    {
        float clipLimit = clip.length > 0f ? Mathf.Min(ReactionMaxSeconds, clip.length) : ReactionMaxSeconds;
        float fade = Mathf.Min(ReactionFadeOutSeconds, clipLimit);
        float hold = Mathf.Max(0f, clipLimit - fade);

        reactionSource.Stop();
        reactionSource.clip = clip;
        reactionSource.volume = targetVolume;
        reactionSource.Play();

        if (hold > 0f)
            yield return new WaitForSecondsRealtime(hold);

        float elapsed = 0f;
        while (elapsed < fade)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = fade > 0f ? Mathf.Clamp01(elapsed / fade) : 1f;
            reactionSource.volume = Mathf.Lerp(targetVolume, 0f, k);
            yield return null;
        }

        reactionSource.Stop();
        reactionSource.volume = targetVolume;
        reactionFadeRoutine = null;
    }

    /// <summary>배경음처럼 반복 재생 (드럼롤). 이미 같은 소리가 나오고 있으면 그대로 둔다</summary>
    public static void PlayLoop(string name, float volume = 1f)
    {
        AudioClip clip = Load(name);
        if (clip == null) return;
        SoundFx fx = Instance;
        if (fx.fadeRoutine != null)
        {
            fx.StopCoroutine(fx.fadeRoutine);
            fx.fadeRoutine = null;
        }
        if (fx.loop.isPlaying && fx.loop.clip == clip) return;
        fx.PauseMusic();
        fx.loop.clip = clip;
        fx.loop.volume = volume;
        fx.loop.Play();
    }

    /// <summary>반복 재생 멈춤. fadeSeconds 동안 줄어들며 꺼진다</summary>
    public static void StopLoop(float fadeSeconds = 0.25f)
    {
        if (instance == null) return;
        if (!instance.loop.isPlaying)
        {
            instance.ResumeMusic();
            return;
        }
        if (instance.fadeRoutine != null) instance.StopCoroutine(instance.fadeRoutine);
        instance.fadeRoutine = instance.StartCoroutine(instance.FadeOut(fadeSeconds));
    }

    private IEnumerator FadeOut(float seconds)
    {
        float start = loop.volume;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            loop.volume = Mathf.Lerp(start, 0f, t / seconds);
            yield return null;
        }
        loop.Stop();
        loop.volume = start;
        fadeRoutine = null;
        ResumeMusic();
    }

    /// <summary>지금 반복 재생 중인 다른 소리(배경음 BGM 등)를 잠시 멈춘다</summary>
    private void PauseMusic()
    {
        foreach (AudioSource source in FindObjectsOfType<AudioSource>())
        {
            if (source == loop || source == oneShot) continue;
            if (source.isPlaying && source.loop)
            {
                source.Pause();
                pausedMusic.Add(source);
            }
        }
    }

    /// <summary>드럼롤 때문에 멈췄던 배경음을 다시 재생</summary>
    private void ResumeMusic()
    {
        foreach (AudioSource source in pausedMusic)
        {
            if (source != null) source.UnPause();
        }
        pausedMusic.Clear();
    }
}
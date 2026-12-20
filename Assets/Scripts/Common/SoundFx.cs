using System.Collections;
using UnityEngine;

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

    private static SoundFx instance;
    private AudioSource oneShot;
    private AudioSource loop;
    private Coroutine fadeRoutine;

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
                instance.loop = go.AddComponent<AudioSource>();
                instance.loop.playOnAwake = false;
                instance.loop.loop = true;
            }
            return instance;
        }
    }

    // 불러온 소리를 붙잡아 둔다. 붙잡지 않으면 씬이 바뀔 때 Unity가 "안 쓰는 에셋"으로 보고 내려 버려서
    // 미니게임이 끝나고 로비로 넘어가는 순간 환호 소리가 뚝 끊겼다
    private static readonly System.Collections.Generic.Dictionary<string, AudioClip> Cache =
        new System.Collections.Generic.Dictionary<string, AudioClip>();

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
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= fx.OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += fx.OnSceneLoaded;
        fx.EnsureListener();
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => EnsureListener();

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
            if (listener != own && listener.enabled && listener.gameObject.activeInHierarchy) { other = true; break; }
        }
        own.enabled = !other;
    }

    /// <summary>효과음 한 번 재생 (겹쳐서 재생 가능)</summary>
    public static void Play(string name, float volume = 1f)
    {
        AudioClip clip = Load(name);
        if (clip == null) return;
        Instance.oneShot.PlayOneShot(clip, volume);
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

using UnityEngine;

public class StirFryAmbience : MonoBehaviour
{
    [Header("이 씬 전용 배경 효과 (루프)")]
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioClip ambienceClip;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.35f;

    [Header("전역 BGM 볼륨 오버라이드 (02_lobby에서 이어지는 소리)")]
    [SerializeField] private bool overrideBgmVolume = true;
    [SerializeField, Range(0f, 1f)] private float bgmVolumeInScene = 0.2f;

    private void Awake()
    {
        if (ambienceSource == null)
            ambienceSource = GetComponent<AudioSource>();

        if (ambienceSource != null)
        {
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.clip = ambienceClip;
            ambienceSource.volume = ambienceVolume;
        }
    }

    private void OnEnable()
    {
        if (overrideBgmVolume && BGM.Instance != null)
            BGM.Instance.SetSceneVolumeOverride(bgmVolumeInScene, instant: false);

        if (ambienceSource != null && ambienceClip != null)
        {
            ambienceSource.volume = ambienceVolume;
            if (!ambienceSource.isPlaying)
                ambienceSource.Play();
        }
    }

    private void OnDisable()
    {
        if (ambienceSource != null && ambienceSource.isPlaying)
            ambienceSource.Stop();

        if (overrideBgmVolume && BGM.Instance != null)
            BGM.Instance.RestoreSceneVolume(instant: false);
    }

    // 인스펙터에서 플레이 중 슬라이더 조절할 때 즉시 반영용
    private void OnValidate()
    {
        if (ambienceSource != null)
            ambienceSource.volume = ambienceVolume;
    }
}
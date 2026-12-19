using UnityEngine;
using UnityEngine.UI;

public class VSBlazeAnimator : MonoBehaviour
{
    [Header("대상 이미지")]
    public Image targetImage;

    [Header("12장 프레임 (01 ~ 12 순서대로)")]
    public Sprite[] frames;

    [Header("재생 속도 (초당 프레임)")]
    public float frameRate = 12f;

    private float timer;
    private int currentIndex;

    void Awake()
    {
        if (!targetImage) targetImage = GetComponent<Image>();
    }

    void OnEnable()
    {
        timer = 0f;
        currentIndex = 0;
        ApplyFrame();
    }

    void Update()
    {
        if (targetImage == null || frames == null || frames.Length == 0) return;

        timer += Time.deltaTime;
        float interval = 1f / Mathf.Max(1f, frameRate);

        if (timer >= interval)
        {
            timer -= interval;
            currentIndex = (currentIndex + 1) % frames.Length;
            ApplyFrame();
        }
    }

    private void ApplyFrame()
    {
        if (targetImage == null || frames == null || frames.Length == 0) return;
        targetImage.sprite = frames[currentIndex];
        targetImage.preserveAspect = true;
    }
}
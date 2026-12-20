using System.Collections;
using UnityEngine;

public class FryingPlayer : MonoBehaviour
{
    [Header("플레이어 스프라이트")]
    public SpriteRenderer spriteRenderer;
    public Sprite normalSprite;   // 튀기기 아자.png
    public Sprite hurtSprite;     // 튀기기 아야.png
    public float hurtDuration = 0.6f;

    [Header("피격 효과음")]
    public AudioClip hurtClip;
    [Range(0f, 1f)] public float hurtVolume = 0.8f;
    public AudioSource fallbackSfxSource;

    private Coroutine hurtRoutine;

    void Awake()
    {
        if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer && normalSprite) spriteRenderer.sprite = normalSprite;

        if (!fallbackSfxSource) fallbackSfxSource = GetComponent<AudioSource>();
        if (fallbackSfxSource)
        {
            fallbackSfxSource.playOnAwake = false;
            fallbackSfxSource.loop = false;
        }
    }

    public void PlayHurtFeedback()
    {
        if (!spriteRenderer || !hurtSprite) return;

        PlayHurtSfx();

        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
        hurtRoutine = StartCoroutine(HurtRoutine());
    }

    private void PlayHurtSfx()
    {
        if (hurtClip == null) return;

        if (SfxManager.Instance != null)
        {
            SfxManager.Instance.PlayOneShot(hurtClip, hurtVolume);
        }
        else if (fallbackSfxSource != null)
        {
            fallbackSfxSource.PlayOneShot(hurtClip, hurtVolume);
        }
    }

    IEnumerator HurtRoutine()
    {
        spriteRenderer.sprite = hurtSprite;
        yield return new WaitForSeconds(hurtDuration);

        if (spriteRenderer && normalSprite)
            spriteRenderer.sprite = normalSprite;

        hurtRoutine = null;
    }

    public float moveSpeed = 7f;
    public float xLimit = 5.5f; // 튀김 냄비 좌우 끝 좌표 (씬 보며 조절)

    void Update()
    {
        float input = Input.GetAxisRaw("Horizontal"); // A/D, 좌/우 화살표 자동 지원
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x + input * moveSpeed * Time.deltaTime, -xLimit, xLimit);
        transform.position = pos;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Oil"))
        {
            Destroy(other.gameObject);
            if (FryingGameManager.Instance != null)
                FryingGameManager.Instance.OnHitOil();
        }
    }
}
using System.Collections;
using UnityEngine;

public class FryingPlayer : MonoBehaviour
{
    [Header("ÇÃ·¹ÀÌ¾î ½ºÇÁ¶óÀÌÆ®")]
    public SpriteRenderer spriteRenderer;
    public Sprite normalSprite;   // Æ¢±â±â ¾ÆÀÚ.png
    public Sprite hurtSprite;     // Æ¢±â±â ¾Æ¾ß.png
    public float hurtDuration = 0.6f;

    private Coroutine hurtRoutine;

    void Awake()
    {
        if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer && normalSprite) spriteRenderer.sprite = normalSprite;
    }

    public void PlayHurtFeedback()
    {
        if (!spriteRenderer || !hurtSprite) return;

        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
        hurtRoutine = StartCoroutine(HurtRoutine());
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
    public float xLimit = 5.5f; // Æ¢±è ³¿ºñ ÁÂ¿ì ³¡ ÁÂÇ¥ (¾À º¸¸ç Á¶Àý)

    void Update()
    {
        float input = Input.GetAxisRaw("Horizontal"); // A/D, ÁÂ/¿ì È­»ìÇ¥ ÀÚµ¿ Áö¿ø
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x + input * moveSpeed * Time.deltaTime, -xLimit, xLimit);
        transform.position = pos;
    }

    void OnTriggerEnter2D(Collider2D other)
    {

        if (other.CompareTag("Oil"))
        {
            Destroy(other.gameObject);
            FryingGameManager.Instance.OnHitOil();
        }
    }
}


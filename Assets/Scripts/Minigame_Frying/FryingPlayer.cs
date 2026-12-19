using UnityEngine;

public class FryingPlayer : MonoBehaviour
{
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
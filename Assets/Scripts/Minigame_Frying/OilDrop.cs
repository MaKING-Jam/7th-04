using UnityEngine;

public class OilDrop : MonoBehaviour
{
    public float fallSpeed = 5f;
    public float destroyY = -5.5f;

    void Update()
    {
        if (FryingGameManager.Instance != null && !FryingGameManager.Instance.IsPlaying)
            return;

        transform.position += Vector3.down * fallSpeed * Time.deltaTime;
        if (transform.position.y < destroyY)
            Destroy(gameObject);
    }
}
/// <summary>미니게임 공통: 데모 녹화기가 "끝났는지"를 확인할 때 쓴다</summary>
public interface IMinigame
{
    bool IsFinished { get; }
}

/// <summary>데모 녹화 메뉴가 켜는 자동 플레이 스위치 (모든 미니게임 공통)</summary>
public static class DemoMode
{
    public static bool AutoPlay;
}

/// <summary>
/// 미니게임이 끝날 때 가운데에 뜨는 "성공! / 실패!" 배너 (자르기·삶기 공통).
/// 배너 그림이 없으면 아무것도 하지 않고, 지금처럼 결과 글자만 보인다.
/// </summary>
[System.Serializable]
public class ResultBanner
{
    public UnityEngine.UI.Image image;
    public UnityEngine.Sprite successSprite;
    public UnityEngine.Sprite failSprite;

    /// <summary>배너를 쓸 수 있는지 (이미지 칸과 해당 그림이 모두 있을 때)</summary>
    public bool CanShow(bool success) => image != null && (success ? successSprite : failSprite) != null;

    public void Hide()
    {
        if (image != null) image.gameObject.SetActive(false);
    }

    /// <summary>배너를 띄우고 살짝 커졌다 돌아오는 연출. MonoBehaviour.StartCoroutine으로 돌린다</summary>
    public System.Collections.IEnumerator Show(bool success)
    {
        if (!CanShow(success)) yield break;
        image.sprite = success ? successSprite : failSprite;
        image.color = UnityEngine.Color.white;
        image.gameObject.SetActive(true);

        UnityEngine.Transform t = image.transform;
        const float duration = 0.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += UnityEngine.Time.deltaTime;
            float k = UnityEngine.Mathf.Clamp01(elapsed / duration);
            // 0.6배에서 시작해 1.1배까지 커졌다가 1배로
            float scale = k < 0.7f ? UnityEngine.Mathf.Lerp(0.6f, 1.1f, k / 0.7f) : UnityEngine.Mathf.Lerp(1.1f, 1f, (k - 0.7f) / 0.3f);
            t.localScale = UnityEngine.Vector3.one * scale;
            yield return null;
        }
        t.localScale = UnityEngine.Vector3.one;
    }

    /// <summary>배너가 뜰 때 아래 결과 글자: 성공은 비우고, 실패는 "실패…" 머리말을 떼고 이유만 남긴다</summary>
    public string DetailText(bool success, string message)
    {
        if (!CanShow(success)) return message;
        if (success) return "";
        const string prefix = "실패… ";
        return message.StartsWith(prefix) ? message.Substring(prefix.Length) : message;
    }
}

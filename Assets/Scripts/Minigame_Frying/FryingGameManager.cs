using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.UI; // Image용

public class FryingGameManager : MonoBehaviour
{
    public static FryingGameManager Instance;

    public bool IsPlaying => isPlaying;

    [Header("상단/하단 추가 UI")]
    public TMP_Text topTimerText;       // 예: 01:12 형식 타이머 (선택)
    public Image surviveGaugeFill;     // 15초 게이지 (Filled - Horizontal)

    [Header("게임 규칙")]
    public float surviveTarget = 15f;
    public int maxHits = 3;

    [Header("기름 생성")]
    public GameObject oilPrefab;
    public float spawnInterval = 0.7f;
    public float spawnXRange = 5.5f;
    public float spawnY = 4.5f;

    [Header("UI 연결")]
    public TMP_Text surviveText;
    public TMP_Text hitText;
    public GameObject audienceCheer;
    public GameObject audienceBoo;
    public GameObject feedbackBanner;

    [Header("결과 UI (성공/실패 분기)")]
    public GameObject resultPanel;
    public TMP_Text resultTitleText;   // "성공!" / "실패!"
    public TMP_Text resultSubText;     // 상세 문구
    public TMP_Text resultText;        // 기존 단일 텍스트 호환용 (선택)
    public Image resultBadgeImage;     // 선택: 성공/실패 배지 스프라이트
    public Sprite successSprite;
    public Sprite failSprite;

    [Header("결과 문구/색상")]
    public string successTitle = "성공!";
    public string failTitle = "실패!";
    public string successMessage = "15초 생존 완료!";
    public string failMessage = "기름 3번 맞음!";
    public Color successColor = new Color(0.25f, 0.95f, 0.45f);
    public Color failColor = new Color(1.0f, 0.35f, 0.35f);

    private float elapsed = 0f;
    private int hits = 0;
    private bool isPlaying = true;
    private float spawnTimer = 0f;
    private Coroutine reactionRoutine;

    void Awake() => Instance = this;

    void Start()
    {
        UpdateUI();
        if (audienceCheer) audienceCheer.SetActive(false);
        if (audienceBoo) audienceBoo.SetActive(false);
        if (feedbackBanner) feedbackBanner.SetActive(false);
        if (resultPanel) resultPanel.SetActive(false);
    }

    void Update()
    {
        if (!isPlaying) return;

        elapsed += Time.deltaTime;
        if (elapsed >= surviveTarget)
        {
            elapsed = surviveTarget;
            EndGame(true);
            return;
        }

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            float randX = Random.Range(-spawnXRange, spawnXRange);
            Instantiate(oilPrefab, new Vector3(randX, spawnY, 0), Quaternion.identity);
        }

        UpdateUI();
    }

    public void OnHitOil()
    {
        if (!isPlaying) return;

        hits++;
        UpdateUI();

        FryingPlayer player = FindObjectOfType<FryingPlayer>();
        if (player != null) player.PlayHurtFeedback();

        if (hits >= maxHits)
        {
            EndGame(false);
            return;
        }

        RestartReaction(isCheer: false, showBanner: true);
    }

    void EndGame(bool success)
    {
        if (!isPlaying) return;
        isPlaying = false;
        UpdateUI();

        // 이미 생성돼 내려오던 기름 전부 제거
        GameObject[] oils = GameObject.FindGameObjectsWithTag("Oil");
        foreach (GameObject oil in oils)
        {
            Destroy(oil);
        }

        // 진행 중이던 맞았을 때 연출 코루틴 정리
        if (reactionRoutine != null)
        {
            StopCoroutine(reactionRoutine);
            reactionRoutine = null;
        }

        if (feedbackBanner) feedbackBanner.SetActive(false);
        if (audienceCheer) audienceCheer.SetActive(success);
        if (audienceBoo) audienceBoo.SetActive(!success);

        if (resultPanel) resultPanel.SetActive(true);

        string title = success ? successTitle : failTitle;
        string sub = success ? successMessage : failMessage;

        if (resultTitleText)
        {
            resultTitleText.text = title;
            resultTitleText.color = success ? successColor : failColor;
        }

        if (resultSubText)
            resultSubText.text = sub;

        if (resultText)
            resultText.text = $"{title} {sub}";

        
        if (resultBadgeImage)
        {
            Sprite spr = success ? successSprite : failSprite;
            resultBadgeImage.gameObject.SetActive(spr != null);
            if (spr != null)
            {
                resultBadgeImage.sprite = spr;
                resultBadgeImage.preserveAspect = true;
                // 원본 크기가 너무 크면 아래 줄은 빼도 됨
                
            }
        }
    }

    void RestartReaction(bool isCheer, bool showBanner)
    {
        if (reactionRoutine != null) StopCoroutine(reactionRoutine);
        reactionRoutine = StartCoroutine(ShowReaction(isCheer, showBanner));
    }

    void UpdateUI()
    {
        int sec = Mathf.FloorToInt(elapsed);
        if (surviveText) surviveText.text = $"버틴 시간 {sec:00} / {(int)surviveTarget}초";
        if (hitText) hitText.text = $"기름 맞음 {hits} / {maxHits}";

        if (surviveGaugeFill)
            surviveGaugeFill.fillAmount = Mathf.Clamp01(elapsed / surviveTarget);

        if (topTimerText)
        {
            int mins = sec / 60;
            int rem = sec % 60;
            topTimerText.text = $"{mins:00}:{rem:00}";
        }
    }

    IEnumerator ShowReaction(bool isCheer, bool showBanner)
    {
        if (audienceCheer) audienceCheer.SetActive(isCheer);
        if (audienceBoo) audienceBoo.SetActive(!isCheer);
        if (feedbackBanner) feedbackBanner.SetActive(showBanner);

        yield return new WaitForSeconds(1.0f);

        if (isPlaying)
        {
            if (audienceCheer) audienceCheer.SetActive(false);
            if (audienceBoo) audienceBoo.SetActive(false);
            if (feedbackBanner) feedbackBanner.SetActive(false);
        }
    }
}
using UnityEngine;
using TMPro;
using System.Collections;

public class FryingGameManager : MonoBehaviour
{
    public static FryingGameManager Instance;

    public bool IsPlaying => isPlaying;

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

    [Header("결과 UI (추가)")]
    public GameObject resultPanel;
    public TMP_Text resultText;
    public string successMessage = "성공! 15초 생존!";
    public string failMessage = "실패! 기름 3번 맞음!";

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
        if (resultText) resultText.text = success ? successMessage : failMessage;
    }

    void RestartReaction(bool isCheer, bool showBanner)
    {
        if (reactionRoutine != null) StopCoroutine(reactionRoutine);
        reactionRoutine = StartCoroutine(ShowReaction(isCheer, showBanner));
    }

    void UpdateUI()
    {
        if (surviveText) surviveText.text = $"버틴 시간 {Mathf.FloorToInt(elapsed):00} / {(int)surviveTarget}초";
        if (hitText) hitText.text = $"기름 맞음 {hits} / {maxHits}";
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
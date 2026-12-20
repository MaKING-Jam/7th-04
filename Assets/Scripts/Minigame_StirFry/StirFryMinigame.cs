using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 03-2 미니게임 - 볶기·굽기 (스페이스 타이밍, 피그마 시안 기준)
/// - 주황색 선이 막대 위를 좌우로 오가고, 초록 구간 안에 있을 때 스페이스바를 누르면 성공 → 관객 박수 + 팬을 휙 뒤집는다.
/// - 구간 밖에서 누르면 실패 → 관객 야유. 성공 5번이면 완료, 실패 3번이 쌓이거나 시간이 다 되면 실패.
/// - 한 번 성공할 때마다 초록 구간이 다른 자리로 옮겨 간다.
/// - 난이도가 오를수록 구간이 좁아지고 선이 빨라진다. 중부터 선 속도가 들쭉날쭉, 상은 구간도 움직이고 선이 가끔 방향을 확 바꾼다 (표시가 헷갈려짐).
/// 팬 그림: 평소 pan_idle, 성공 = pan_toss + 불꽃, 실패 = pan_toss + 연기 (그림이 없으면 자리표시 + 움직임 연출만).
/// </summary>
public class StirFryMinigame : MonoBehaviour, IMinigame
{
    [System.Serializable]
    public class DifficultyTuning
    {
        [Tooltip("초록 구간 너비 (막대 전체 = 1)")]
        [Range(0.04f, 0.4f)] public float zoneWidth = 0.14f;
        [Tooltip("주황 선 속도 (막대 끝에서 끝까지 / 초)")]
        public float pointerSpeed = 0.75f;
        [Tooltip("선 속도가 빨라졌다 느려졌다 하는 정도 (0 = 일정)")]
        [Range(0f, 0.8f)] public float speedWobble = 0.25f;
        [Tooltip("초록 구간이 스스로 좌우로 움직이는 속도 (0 = 고정)")]
        public float zoneDrift;
        [Tooltip("1초에 선이 갑자기 방향을 바꿀 확률 (0 = 없음)")]
        [Range(0f, 1f)] public float flipChancePerSecond;
    }

    [Header("규칙")]
    [SerializeField] private int requiredSuccesses = 5;
    [SerializeField] private int maxFails = 3;
    [Tooltip("타이밍을 맞출 때마다")]
    [SerializeField] private int hitApplausePoints = 3;
    [Tooltip("모두 성공했을 때 추가로")]
    [SerializeField] private int successApplausePoints = 6;
    [SerializeField] private int booPoints = GameSession.DefaultBooPoints;
    [Tooltip("한 번 누른 뒤 다시 누를 수 있을 때까지(초). 연타 방지")]
    [SerializeField] private float pressCooldown = 0.35f;

    [Header("난이도별")]
    [SerializeField] private DifficultyTuning easy = new DifficultyTuning { zoneWidth = 0.2f, pointerSpeed = 0.55f, speedWobble = 0f, zoneDrift = 0f, flipChancePerSecond = 0f };
    [SerializeField] private DifficultyTuning normal = new DifficultyTuning { zoneWidth = 0.14f, pointerSpeed = 1.0f, speedWobble = 0.25f, zoneDrift = 0f, flipChancePerSecond = 0f };
    [SerializeField] private DifficultyTuning hard = new DifficultyTuning { zoneWidth = 0.1f, pointerSpeed = 1.25f, speedWobble = 0.45f, zoneDrift = 0.12f, flipChancePerSecond = 0.35f };

    [Header("타이밍 막대")]
    [Tooltip("막대 (가로 크기가 선이 오가는 범위)")]
    [SerializeField] private RectTransform track;
    [Tooltip("막대 양끝 테두리 두께(px). 선과 구간은 이 안쪽에서만 움직인다")]
    [SerializeField] private float trackPadding = 40f;
    [SerializeField] private RectTransform zone;
    [SerializeField] private Image zoneImage;
    [SerializeField] private RectTransform pointer;
    [SerializeField] private Color zoneColor = new Color(0.45f, 0.8f, 0.25f);
    [SerializeField] private Color zoneHitColor = new Color(0.75f, 1f, 0.45f);
    [SerializeField] private Color zoneMissColor = new Color(0.9f, 0.3f, 0.25f);

    [Header("팬")]
    [SerializeField] private RectTransform pan;
    [SerializeField] private Image panImage;
    [Tooltip("평소 팬 그림")]
    [SerializeField] private Sprite panIdleSprite;
    [Tooltip("스페이스를 눌렀을 때 잠깐 보이는 팬 그림 (재료가 튀어 오르는 그림). 성공·실패 모두. 비우면 움직임만")]
    [SerializeField] private Sprite panTossSprite;
    [Tooltip("성공했을 때 잠깐 켜지는 불꽃 (비우면 없음)")]
    [SerializeField] private GameObject flame;
    [Tooltip("실패했을 때 잠깐 켜지는 연기 (비우면 없음)")]
    [SerializeField] private GameObject smoke;
    [SerializeField] private float tossSeconds = 0.45f;

    [Header("스페이스 키캡")]
    [SerializeField] private Image spaceKeyImage;
    [SerializeField] private RectTransform spaceKeyLabel;
    [SerializeField] private Sprite keyNormalSprite;
    [SerializeField] private Sprite keyPressedSprite;

    [Header("글자")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private string instructionMessage = "주황색 선이 초록 구간에 오면 스페이스바를 눌러요!";
    [SerializeField] private TMP_Text successText;
    [SerializeField] private TMP_Text failText;
    [SerializeField] private TMP_Text timerText;
    [Tooltip("남은 시간 글자 형식 ({0} = 분, {1} = 초)")]
    [SerializeField] private string timerFormat = "남은 시간 {0:00}:{1:00}";
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private ResultBanner resultBanner = new ResultBanner();
    [SerializeField] private AudiencePopup audiencePopup;

    [Header("흐름")]
    [Tooltip("전체 타이머를 이 미니게임에서 흘릴지 (다른 곳에서 흘리고 있으면 끄기)")]
    [SerializeField] private bool tickGlobalTimer = true;
    [SerializeField] private float startDelaySeconds = 1f;
    [SerializeField] private float endDelaySeconds = 1.5f;
    [SerializeField] private string returnSceneName = GameScenes.Kitchen;
    [SerializeField] private Ingredient fallbackIngredient = Ingredient.Meat;

    [Header("테스트")]
    [Tooltip("이 씬만 단독 실행했을 때 샘플 데이터로 채운다")]
    [SerializeField] private bool useSampleDataWhenEmpty = true;
    [Tooltip("스페이스 대신 자동으로 누른다 (시연·테스트 영상용)")]
    [SerializeField] private bool autoPlay;
    [Tooltip("자동 플레이에서 일부러 빗나가는 시도 번호 (0부터, -1이면 실수 없음)")]
    [SerializeField] private int autoPlayMissAttempt = 1;

    private Ingredient ingredient;
    private DifficultyTuning tuning;
    private float pointerPos;          // 0~1
    private float pointerDir = 1f;
    private float zoneCenter = 0.6f;   // 0~1
    private float zoneDriftDir = 1f;
    private int successes;
    private int fails;
    private float cooldown;
    private float playSeconds;
    private bool playing;
    private bool finished;
    private int autoAttempts;
    private float autoWait;
    private Vector2 panOrigin;
    private Coroutine panRoutine;
    private Coroutine zoneFlashRoutine;
    private Coroutine hintRoutine;

    public bool IsFinished => finished;

    private void Start()
    {
        resultBanner.Hide();
        if (!GameSession.HasData && useSampleDataWhenEmpty)
        {
            GameSession.StartNewRound(Difficulty.Normal);
            GameSession.TargetDish = Dish.Burger;
            GameSession.TrySelectIngredient(Ingredient.Meat);
            GameSession.CurrentIngredient = Ingredient.Meat;
            GameSession.RemainingTimeSeconds = 72f;
        }

        ingredient = GameSession.CurrentIngredient ?? fallbackIngredient;
        tuning = GameSession.Difficulty switch
        {
            Difficulty.Easy => easy,
            Difficulty.Hard => hard,
            _ => normal
        };

        if (pan != null) panOrigin = pan.anchoredPosition;
        ApplyIngredientPanArt();
        if (panImage != null && panIdleSprite != null)
        {
            panImage.sprite = panIdleSprite;
            panImage.color = Color.white;
        }
        if (flame != null) flame.SetActive(false);
        if (smoke != null) smoke.SetActive(false);

        pointerPos = 0f;
        PlaceZone(firstTime: true);
        SetText(titleText, TitleFor(ingredient));
        SetText(instructionText, instructionMessage);
        if (audiencePopup != null) audiencePopup.RefreshPerformance();
        RefreshUI();
        StartCoroutine(BeginAfterDelay());
    }

    private IEnumerator BeginAfterDelay()
    {
        SetText(resultText, "준비…");
        yield return new WaitForSeconds(startDelaySeconds);
        SetText(resultText, "");
        playing = true;
    }

    private void Update()
    {
        if (finished) return;

        bool spaceHeld = false;
        if (playing)
        {
            float dt = Time.deltaTime;
            playSeconds += dt;
            if (tickGlobalTimer) GameSession.TickTimer(dt);
            cooldown = Mathf.Max(0f, cooldown - dt);

            StepPointer(dt);
            StepZone(dt);

            bool pressed;
            if (autoPlay || DemoMode.AutoPlay)
            {
                pressed = AutoPress(dt);
                spaceHeld = pressed;
            }
            else
            {
                pressed = GameInput.GetKeyDown(KeyCode.Space);
                spaceHeld = GameInput.GetKey(KeyCode.Space);
            }

            if (pressed && cooldown <= 0f) Judge();
            if (!finished && tickGlobalTimer && GameSession.IsTimeUp) StartCoroutine(Finish(false, "시간 초과!"));
        }

        ShowSpaceKey(spaceHeld);
        RefreshUI();
    }

    // ───── 움직임 ─────

    private void StepPointer(float dt)
    {
        // 속도가 사인파로 들쭉날쭉 (speedWobble). 상 난이도는 가끔 방향이 확 바뀐다
        float wobble = 1f + tuning.speedWobble * Mathf.Sin(playSeconds * 2.7f) * Mathf.Sin(playSeconds * 1.3f + 1f);
        if (tuning.flipChancePerSecond > 0f && Random.value < tuning.flipChancePerSecond * dt) pointerDir = -pointerDir;

        pointerPos += pointerDir * tuning.pointerSpeed * Mathf.Max(0.3f, wobble) * dt;
        if (pointerPos >= 1f) { pointerPos = 1f; pointerDir = -1f; }
        else if (pointerPos <= 0f) { pointerPos = 0f; pointerDir = 1f; }
    }

    private void StepZone(float dt)
    {
        if (tuning.zoneDrift <= 0f) return;
        float half = tuning.zoneWidth / 2f;
        zoneCenter += zoneDriftDir * tuning.zoneDrift * dt;
        if (zoneCenter >= 1f - half) { zoneCenter = 1f - half; zoneDriftDir = -1f; }
        else if (zoneCenter <= half) { zoneCenter = half; zoneDriftDir = 1f; }
    }

    /// <summary>초록 구간을 새 자리로 (처음이 아니면 지금 선 위치와 어느 정도 떨어진 곳)</summary>
    private void PlaceZone(bool firstTime)
    {
        float half = tuning.zoneWidth / 2f;
        float min = half + 0.04f, max = 1f - half - 0.04f;
        float next = Random.Range(min, max);
        for (int i = 0; i < 8 && !firstTime && Mathf.Abs(next - pointerPos) < 0.25f; i++) next = Random.Range(min, max);
        zoneCenter = next;
        zoneDriftDir = Random.value < 0.5f ? -1f : 1f;
    }

    private bool InZone => Mathf.Abs(pointerPos - zoneCenter) <= tuning.zoneWidth / 2f;

    // ───── 판정 ─────

    [Header("사운드")]
    [SerializeField] private AudioClip timingHitClip;
    [SerializeField, Range(0f, 1f)] private float timingHitVolume = 1f;

    private void Judge()
    {
        cooldown = pressCooldown;
        if (InZone)
        {
            successes++;
            if (SfxManager.Instance != null && timingHitClip != null)
                SfxManager.Instance.PlayOneShot(timingHitClip, timingHitVolume);

            Applause(hitApplausePoints, "좋아요! 관객 박수");
            FlashZone(zoneHitColor);
            if (panRoutine != null) StopCoroutine(panRoutine);
            panRoutine = StartCoroutine(Toss(success: true));
            if (successes >= requiredSuccesses) StartCoroutine(Finish(true, "성공!"));
            else PlaceZone(firstTime: false);
        }
        else
        {
            fails++;
            Boo(booPoints, "삐끗! 관객 야유");
            FlashZone(zoneMissColor);
            ShowHint("초록 구간에서 눌러요!");
            if (panRoutine != null) StopCoroutine(panRoutine);
            panRoutine = StartCoroutine(Toss(success: false));
            if (fails >= maxFails) StartCoroutine(Finish(false, $"실패… {maxFails}번 놓쳤어요"));
        }
    }

    /// <summary>자동 플레이: 선이 구간 가운데 근처에 오면 누른다. 정해진 시도에서는 일부러 일찍 누른다</summary>
    private bool AutoPress(float dt)
    {
        autoWait -= dt;
        if (autoWait > 0f || cooldown > 0f) return false;
        bool missOnPurpose = autoAttempts == autoPlayMissAttempt;
        bool ready = missOnPurpose
            ? Mathf.Abs(pointerPos - zoneCenter) > tuning.zoneWidth * 1.5f && Mathf.Abs(pointerPos - zoneCenter) < tuning.zoneWidth * 2.5f
            : Mathf.Abs(pointerPos - zoneCenter) < tuning.zoneWidth * 0.25f;
        if (!ready) return false;
        autoAttempts++;
        autoWait = 0.6f;
        return true;
    }

    private IEnumerator Finish(bool success, string message)
    {
        if (finished) yield break;
        finished = true;
        playing = false;

        if (success) Applause(successApplausePoints, "완벽해요! 관객 박수");
        GameSession.RecordMinigame(ingredient, MinigameType.StirFry, success);
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        SetText(resultText, resultBanner.DetailText(success, message));
        StartCoroutine(resultBanner.Show(success));
        RefreshUI();

        yield return new WaitForSeconds(endDelaySeconds);
        GameScenes.TryLoad(returnSceneName);
    }

    private void Applause(int points, string message)
    {
        if (audiencePopup != null) audiencePopup.Applause(points, message);
        else GameSession.AddApplause(points);
    }

    private void Boo(int points, string message)
    {
        if (audiencePopup != null) audiencePopup.Boo(points, message);
        else GameSession.AddBoo(points);
    }

    // ───── 연출 ─────

    /// <summary>
    /// 스페이스를 누르면 팬이 재료를 띄운 그림(pan_toss)으로 바뀐다.
    /// 성공: 불꽃 + 팬이 살짝 들렸다 기울며 내려옴 / 실패: 연기 + 팬이 좌우로 덜컹
    /// </summary>
    private IEnumerator Toss(bool success)
    {
        if (pan == null) yield break;
        if (panImage != null && panTossSprite != null) panImage.sprite = panTossSprite;
        if (flame != null) flame.SetActive(success);
        if (smoke != null) smoke.SetActive(!success);

        float t = 0f;
        while (t < tossSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / tossSeconds);
            float lift = Mathf.Sin(k * Mathf.PI);
            if (success)
            {
                pan.anchoredPosition = panOrigin + new Vector2(0f, 35f * lift);
                pan.localEulerAngles = new Vector3(0f, 0f, 8f * lift);
            }
            else
            {
                pan.anchoredPosition = panOrigin + new Vector2(Mathf.Sin(t * 70f) * 12f * (1f - k), 0f);
            }
            yield return null;
        }
        ResetPan();
        panRoutine = null;
    }

    private void ResetPan()
    {
        if (pan != null)
        {
            pan.anchoredPosition = panOrigin;
            pan.localEulerAngles = Vector3.zero;
        }
        if (panImage != null && panIdleSprite != null) panImage.sprite = panIdleSprite;
        if (flame != null) flame.SetActive(false);
        if (smoke != null) smoke.SetActive(false);
    }

    private void FlashZone(Color color)
    {
        if (zoneImage == null) return;
        if (zoneFlashRoutine != null) StopCoroutine(zoneFlashRoutine);
        zoneFlashRoutine = StartCoroutine(FlashZoneRoutine(color));
    }

    private IEnumerator FlashZoneRoutine(Color color)
    {
        zoneImage.color = color;
        yield return new WaitForSeconds(0.25f);
        zoneImage.color = zoneColor;
        zoneFlashRoutine = null;
    }

    private void ShowSpaceKey(bool pressed)
    {
        if (spaceKeyImage != null)
        {
            Sprite target = pressed ? keyPressedSprite : keyNormalSprite;
            if (target != null && spaceKeyImage.sprite != target) spaceKeyImage.sprite = target;
        }
        // 키캡 윗면 위치: 평소 7px 위, 눌리면 5px 아래 (삶기 A/D 키와 같은 규칙)
        if (spaceKeyLabel != null) spaceKeyLabel.anchoredPosition = new Vector2(spaceKeyLabel.anchoredPosition.x, pressed ? -5f : 7f);
    }

    private void ShowHint(string message)
    {
        if (resultText == null) return;
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = StartCoroutine(HintRoutine(message));
    }

    private IEnumerator HintRoutine(string message)
    {
        resultText.text = message;
        yield return new WaitForSeconds(0.8f);
        if (!finished) resultText.text = "";
        hintRoutine = null;
    }

    private void RefreshUI()
    {
        if (track != null)
        {
            float inner = Mathf.Max(1f, track.rect.width - trackPadding * 2f);
            float left = -inner / 2f;
            if (zone != null)
            {
                zone.sizeDelta = new Vector2(tuning.zoneWidth * inner, zone.sizeDelta.y);
                zone.anchoredPosition = new Vector2(left + zoneCenter * inner, zone.anchoredPosition.y);
            }
            if (pointer != null) pointer.anchoredPosition = new Vector2(left + pointerPos * inner, pointer.anchoredPosition.y);
        }

        SetText(successText, $"성공 {successes} / {requiredSuccesses}");
        SetText(failText, $"실패 {fails} / {maxFails}");
        int remaining = Mathf.CeilToInt(GameSession.RemainingTimeSeconds);
        SetText(timerText, string.Format(timerFormat, remaining / 60, remaining % 60));
    }

    /// <summary>
    /// 재료별 팬 그림. Resources/Pan/{이름}_idle.png, {이름}_toss.png 가 있으면 그 그림으로 바꾼다
    /// (예: 번 → bun_idle / bun_toss). 없으면 씬에 연결된 기본 팬 그림 그대로
    /// </summary>
    private void ApplyIngredientPanArt()
    {
        string key = ingredient switch
        {
            Ingredient.Bun => "bun",
            Ingredient.Meat => "meat",
            _ => null
        };
        if (key == null) return;
        Sprite idle = LoadPanSprite(key + "_idle");
        Sprite toss = LoadPanSprite(key + "_toss");
        if (idle != null) panIdleSprite = idle;
        if (toss != null) panTossSprite = toss;
    }

    private static Sprite LoadPanSprite(string name)
    {
        // 그림 가져오기 설정(Sprite/Texture)과 상관없이 쓰도록 텍스처로 불러와 스프라이트를 만든다
        Texture2D texture = Resources.Load<Texture2D>("Pan/" + name);
        if (texture == null) return null;
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    private static string TitleFor(Ingredient ingredient) => ingredient switch
    {
        Ingredient.Meat => "고기 굽기",
        Ingredient.Egg => "달걀 굽기",
        Ingredient.Bun => "햄버거 번 굽기",
        Ingredient.TomatoSauce => "토마토 소스 볶기",
        _ => $"{ingredient.ToKorean()} 볶기"
    };

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 03-4 미니게임 - 삶기·찌기 (스타듀밸리 낚시 방식, 피그마 v2 기준)
/// - D(또는 ↑)·A(또는 ↓)로 가스불 세기를 조절해 현재 온도(주황 막대)를 움직이는 적정 구간(초록) 안에 둔다.
///   D: 불 세게(온도 상승), A: 불 약하게. 아무것도 안 누르면 온도가 천천히 떨어진다.
/// - 구간 안에 있던 시간이 10초가 되면 성공 → 관객 박수
/// - 구간을 2초 넘게 계속 벗어나면 야유(−). 야유가 3번 쌓이면 실패
/// - 전체 타이머는 계속 흐르고, 0이 되면 실패로 끝난다
/// 끝나면 결과를 GameSession에 기록하고 요리 화면으로 돌아간다.
/// </summary>
public class BoilMinigame : MonoBehaviour, IMinigame
{
    [System.Serializable]
    public class DifficultyTuning
    {
        [Tooltip("적정 구간 크기 (막대 전체 대비 비율)")]
        public float zoneSize = 0.25f;
        [Tooltip("적정 구간이 움직이는 최대 속도 (막대/초)")]
        public float zoneSpeed = 0.35f;
        [Tooltip("적정 구간이 목표 위치를 바꾸는 간격 (초). 길수록 방향을 덜 자주 바꾼다")]
        public Vector2 zoneRetargetSeconds = new Vector2(1.0f, 2.2f);
        [Tooltip("새 목표 위치는 지금 위치에서 최소 이만큼 떨어진 곳 (막대 대비 비율). 짧게 왔다갔다하는 움직임 방지")]
        public float minRetargetDistance = 0.25f;
    }

    [Header("규칙")]
    [SerializeField] private float requiredHoldSeconds = 10f;
    [SerializeField] private float booAfterOutSeconds = 2f;
    [SerializeField] private int maxBoos = 3;
    [SerializeField] private int booPoints = GameSession.DefaultBooPoints;
    [SerializeField] private int successApplausePoints = 10;
    [Tooltip("구간을 이 시간만큼 유지할 때마다 작은 박수 (0이면 없음)")]
    [SerializeField] private float milestoneSeconds = 5f;
    [SerializeField] private int milestoneApplausePoints = 5;

    [Header("불 조절 (온도 0~1)")]
    [Tooltip("키를 누를 때 속도가 붙는 정도")]
    [SerializeField] private float heatAcceleration = 2.4f;
    [Tooltip("아무것도 안 누르면 온도가 떨어지는 힘")]
    [SerializeField] private float coolingGravity = 0.6f;
    [Tooltip("최고 속도 (막대/초). 낮을수록 한 번에 크게 움직이지 않는다")]
    [SerializeField] private float maxSpeed = 0.5f;
    [Tooltip("움직이는 반대 방향 키를 누르면 이 배수만큼 빨리 멈춘다. 높을수록 방향 전환이 빠르다")]
    [SerializeField] private float brakeMultiplier = 2.5f;

    [Header("난이도별")]
    [SerializeField] private DifficultyTuning easy = new DifficultyTuning { zoneSize = 0.32f, zoneSpeed = 0.2f, zoneRetargetSeconds = new Vector2(1.4f, 2.8f), minRetargetDistance = 0.2f };
    [SerializeField] private DifficultyTuning normal = new DifficultyTuning { zoneSize = 0.25f, zoneSpeed = 0.3f, zoneRetargetSeconds = new Vector2(1.0f, 2.2f), minRetargetDistance = 0.25f };
    [SerializeField] private DifficultyTuning hard = new DifficultyTuning { zoneSize = 0.2f, zoneSpeed = 0.4f, zoneRetargetSeconds = new Vector2(0.7f, 1.6f), minRetargetDistance = 0.3f };

    [Header("UI")]
    [SerializeField] private RectTransform temperatureBar;
    [SerializeField] private RectTransform zone;
    [SerializeField] private Image zoneImage;
    [SerializeField] private RectTransform marker;
    [SerializeField] private RectTransform pot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private string instructionMessage = "불을 조절해 주황색 선을 초록 구간 안에 맞춰요!";
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text outTimeText;
    [SerializeField] private TMP_Text timerText;
    [Tooltip("남은 시간 글자 형식 ({0} = 분, {1} = 초). 시계 그림이 있는 타이머 칸이면 \"{0:00}:{1:00}\"")]
    [SerializeField] private string timerFormat = "남은 시간 {0:00}:{1:00}";
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private AudiencePopup audiencePopup;
    [SerializeField] private Color zoneInColor = new Color(0.45f, 0.78f, 0.55f);
    [SerializeField] private Color zoneOutColor = new Color(0.85f, 0.85f, 0.82f);

    [Header("불 조절 패널")]
    [Tooltip("가스 손잡이. 온도가 낮으면 왼쪽(약불), 높으면 오른쪽(강불)으로 돌아간다")]
    [SerializeField] private RectTransform knob;
    [SerializeField] private float knobAngle = 60f;
    [Tooltip("A(약불)·D(강불) 키캡. 누르고 있는 동안 눌린 그림")]
    [SerializeField] private KeyCapView keyA = new KeyCapView();
    [SerializeField] private KeyCapView keyD = new KeyCapView();
    [SerializeField] private Sprite keyNormalSprite;
    [SerializeField] private Sprite keyPressedSprite;

    [Header("구간 유지 게이지")]
    [Tooltip("10칸 게이지의 채움 이미지 (Image Type = Filled). 구간 유지 시간만큼 왼쪽부터 찬다")]
    [SerializeField] private Image holdGaugeFill;

    [Header("냄비 그림")]
    [SerializeField] private Image potImage;
    [Tooltip("재료별 냄비 그림. 맞는 재료가 없으면 첫 번째를 쓴다")]
    [SerializeField] private PotLook[] potLooks;
    [Tooltip("보글보글 프레임이 바뀌는 간격(초)")]
    [SerializeField] private float potFrameSeconds = 0.25f;

    [Header("결과 배너")]
    [SerializeField] private ResultBanner resultBanner = new ResultBanner();

    [Header("흐름")]
    [Tooltip("전체 타이머를 이 미니게임에서 흘릴지 (다른 곳에서 흘리고 있으면 끄기)")]
    [SerializeField] private bool tickGlobalTimer = true;
    [SerializeField] private float startDelaySeconds = 1f;
    [SerializeField] private float endDelaySeconds = 1.5f;
    [SerializeField] private string returnSceneName = GameScenes.Kitchen;
    [SerializeField] private Ingredient fallbackIngredient = Ingredient.SpaghettiNoodle;

    [Header("테스트")]
    [Tooltip("이 씬만 단독 실행했을 때 샘플 데이터로 채운다")]
    [SerializeField] private bool useSampleDataWhenEmpty = true;
    [Tooltip("A/D 대신 자동으로 불을 조절한다 (시연·테스트 영상용)")]
    [SerializeField] private bool autoPlay;
    [Tooltip("자동 플레이 중 일부러 손을 떼는 구간(초). 야유 연출을 보여 주기 위함. (0,0)이면 실수 없음")]
    [SerializeField] private Vector2 autoPlayMistakeWindow = new Vector2(6.5f, 10f);


    /// <summary>
    /// 재료 하나의 냄비 그림: 적정 구간 안이면 boilFrames를 번갈아(보글보글),
    /// 온도가 구간보다 높으면 overflow(넘침), 낮으면 첫 프레임에서 멈춤
    /// </summary>
    [System.Serializable]
    public class PotLook
    {
        public Ingredient ingredient;
        public Sprite[] boilFrames;
        public Sprite overflow;
    }

    /// <summary>키캡 그림 + 위 글자. 글자는 평소 7px 위, 눌리면 5px 아래 (키캡 그림의 윗면 위치)</summary>
    [System.Serializable]
    public class KeyCapView
    {
        public Image image;
        public RectTransform label;

        public void Show(bool pressed, Sprite normal, Sprite pressedSprite)
        {
            if (image != null)
            {
                Sprite target = pressed ? pressedSprite : normal;
                if (target != null && image.sprite != target) image.sprite = target;
            }
            if (label != null) label.anchoredPosition = new Vector2(label.anchoredPosition.x, pressed ? -5f : 7f);
        }
    }

    private bool hotterHeld;
    private bool coolerHeld;
    private Ingredient ingredient;
    private PotLook potLook;
    private bool failedByOverflow;
    private DifficultyTuning tuning;
    private float temperature = 0.5f; // 적정 구간과 같은 높이에서 시작
    private float velocity;
    private float zoneCenter = 0.5f;
    private float zoneTarget = 0.5f;
    private float retargetTimer;
    private float holdSeconds;
    private float outStreak;
    private float nextMilestone;
    private int booCount;
    private bool playing;
    private bool finished;
    private float playSeconds;
    private Vector2 potOrigin;

    public bool IsFinished => finished;

    public float HoldSeconds => holdSeconds;
    public bool IsInZone => Mathf.Abs(temperature - zoneCenter) <= tuning.zoneSize * 0.5f;

    private void Start()
    {
        if (!GameSession.HasData && useSampleDataWhenEmpty)
        {
            GameSession.StartNewRound(Difficulty.Normal);
            GameSession.TargetDish = Dish.Spaghetti;
            GameSession.TrySelectIngredient(Ingredient.SpaghettiNoodle);
            GameSession.CurrentIngredient = Ingredient.SpaghettiNoodle;
            GameSession.RemainingTimeSeconds = 72f;
        }

        ingredient = GameSession.CurrentIngredient ?? fallbackIngredient;
        tuning = GameSession.Difficulty switch
        {
            Difficulty.Easy => easy,
            Difficulty.Hard => hard,
            _ => normal
        };
        nextMilestone = milestoneSeconds;
        if (pot != null) potOrigin = pot.anchoredPosition;
        potLook = FindPotLook(ingredient);
        resultBanner.Hide();

        SetText(titleText, TitleFor(ingredient));
        SetText(instructionText, instructionMessage);
        SetText(resultText, "");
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

        if (tickGlobalTimer && playing) GameSession.TickTimer(Time.deltaTime);
        if (playing)
        {
            playSeconds += Time.deltaTime;
            StepHeat(Time.deltaTime);
            StepZone(Time.deltaTime);
            StepRules(Time.deltaTime);
        }
        RefreshUI();
    }

    private void StepHeat(float dt)
    {
        bool hotter, cooler;
        if (autoPlay || DemoMode.AutoPlay)
        {
            AutoPilot(out hotter, out cooler);
        }
        else
        {
            // 한/영 상태와 상관없이 같은 자리의 키로 인식 (GameInput). 방향키 ↑/↓도 같은 역할
            hotter = GameInput.GetKey(KeyCode.D, KeyCode.UpArrow);
            cooler = GameInput.GetKey(KeyCode.A, KeyCode.DownArrow);
        }
        hotterHeld = hotter;
        coolerHeld = cooler;

        // 반대 방향으로 움직이는 중이면 brakeMultiplier만큼 세게 → 방향 전환이 빠르다
        if (hotter && !cooler) velocity += heatAcceleration * (velocity < 0f ? brakeMultiplier : 1f) * dt;
        else if (cooler && !hotter) velocity -= heatAcceleration * (velocity > 0f ? brakeMultiplier : 1f) * dt;
        else velocity -= coolingGravity * dt;

        velocity = Mathf.Clamp(velocity, -maxSpeed, maxSpeed);
        temperature += velocity * dt;

        if (temperature <= 0f || temperature >= 1f)
        {
            temperature = Mathf.Clamp01(temperature);
            velocity = 0f;
        }
    }

    /// <summary>
    /// 자동 플레이: 0.3초 뒤 온도를 예측해서 구간 가운데보다 낮으면 D, 많이 높으면 A를 누른 것처럼 처리.
    /// 실수 구간에서는 아무것도 안 눌러 온도가 떨어지게 둔다.
    /// </summary>
    private void AutoPilot(out bool hotter, out bool cooler)
    {
        hotter = false;
        cooler = false;
        if (playSeconds > autoPlayMistakeWindow.x && playSeconds < autoPlayMistakeWindow.y) return;

        float predicted = temperature + velocity * 0.3f;
        hotter = predicted < zoneCenter - 0.02f;
        cooler = predicted > zoneCenter + 0.06f;
    }

    private void StepZone(float dt)
    {
        retargetTimer -= dt;
        if (retargetTimer <= 0f)
        {
            float half = tuning.zoneSize * 0.5f;
            zoneTarget = Random.Range(half, 1f - half);
            // 너무 가까운 곳이면 다시 뽑는다 (몇 번 해도 안 되면 먼 쪽 끝으로)
            for (int tries = 0; tries < 5 && Mathf.Abs(zoneTarget - zoneCenter) < tuning.minRetargetDistance; tries++)
            {
                zoneTarget = Random.Range(half, 1f - half);
            }
            if (Mathf.Abs(zoneTarget - zoneCenter) < tuning.minRetargetDistance)
            {
                zoneTarget = zoneCenter < 0.5f ? 1f - half : half;
            }
            retargetTimer = Random.Range(tuning.zoneRetargetSeconds.x, tuning.zoneRetargetSeconds.y);
        }
        zoneCenter = Mathf.MoveTowards(zoneCenter, zoneTarget, tuning.zoneSpeed * dt);
    }

    private void StepRules(float dt)
    {
        if (IsInZone)
        {
            holdSeconds += dt;
            outStreak = 0f;

            if (milestoneSeconds > 0f && holdSeconds >= nextMilestone && holdSeconds < requiredHoldSeconds)
            {
                nextMilestone += milestoneSeconds;
                Applause(milestoneApplausePoints, "좋아요! 관객 박수");
            }
        }
        else
        {
            outStreak += dt;
            if (outStreak > booAfterOutSeconds)
            {
                outStreak = 0f;
                booCount++;
                Boo(booPoints);
            }
        }

        if (holdSeconds >= requiredHoldSeconds) StartCoroutine(Finish(true, "성공!"));
        else if (booCount >= maxBoos)
        {
            failedByOverflow = temperature > zoneCenter; // 너무 뜨거워서 끝났으면 넘친 냄비로 멈춤
            StartCoroutine(Finish(false, "실패… 너무 오래 벗어났어요"));
        }
        else if (tickGlobalTimer && GameSession.IsTimeUp) StartCoroutine(Finish(false, "시간 초과!"));
    }

    private IEnumerator Finish(bool success, string message)
    {
        if (finished) yield break;
        finished = true;
        playing = false;

        if (success) Applause(successApplausePoints, "훌륭해요! 관객 박수");
        GameSession.RecordMinigame(ingredient, MinigameType.Boil, success);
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

    private void Boo(int points)
    {
        if (audiencePopup != null) audiencePopup.Boo(points, "우우~ 관객 야유");
        else GameSession.AddBoo(points);
    }

    private void RefreshUI()
    {
        if (temperatureBar != null)
        {
            float height = temperatureBar.rect.height;
            if (zone != null)
            {
                zone.sizeDelta = new Vector2(zone.sizeDelta.x, tuning.zoneSize * height);
                zone.anchoredPosition = new Vector2(zone.anchoredPosition.x, (zoneCenter - 0.5f) * height);
            }
            if (marker != null)
            {
                marker.anchoredPosition = new Vector2(marker.anchoredPosition.x, (temperature - 0.5f) * height);
            }
        }

        bool inZone = IsInZone;
        if (zoneImage != null) zoneImage.color = inZone ? zoneInColor : zoneOutColor;
        if (pot != null)
        {
            float bob = playing && inZone ? Mathf.Sin(Time.time * 18f) * 4f : 0f;
            pot.anchoredPosition = potOrigin + new Vector2(0f, bob);
        }
        RefreshPotSprite(inZone);
        UpdateBoilSounds(inZone);

        if (knob != null) knob.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(knobAngle, -knobAngle, temperature));
        keyA.Show(playing && coolerHeld, keyNormalSprite, keyPressedSprite);
        keyD.Show(playing && hotterHeld, keyNormalSprite, keyPressedSprite);

        if (holdGaugeFill != null) holdGaugeFill.fillAmount = Mathf.Clamp01(holdSeconds / requiredHoldSeconds);
        SetText(progressText, $"구간 유지 {Mathf.FloorToInt(Mathf.Min(holdSeconds, requiredHoldSeconds)):00} / {requiredHoldSeconds:0}초");
        SetText(outTimeText, $"구간을 벗어난 시간 {outStreak:0.0}초 · {booAfterOutSeconds:0}초 넘게 벗어나면 야유 ({booCount}/{maxBoos})");

        int remaining = Mathf.CeilToInt(GameSession.RemainingTimeSeconds);
        SetText(timerText, string.Format(timerFormat, remaining / 60, remaining % 60));
    }

    private PotLook FindPotLook(Ingredient target)
    {
        if (potLooks == null || potLooks.Length == 0) return null;
        foreach (PotLook look in potLooks)
        {
            if (look != null && look.ingredient == target) return look;
        }
        return potLooks[0];
    }

    // ───── 소리: 물 끓는 소리(구간 안에서 끓는 동안 반복), 넘치는 소리(넘칠 때 한 번) ─────
    private AudioSource boilSource;
    private AudioSource overflowSource;
    private bool wasOverflowing;

    private void UpdateBoilSounds(bool inZone)
    {
        if (boilSource == null)
        {
            boilSource = gameObject.AddComponent<AudioSource>();
            boilSource.playOnAwake = false;
            boilSource.loop = true;
            boilSource.clip = SoundFx.GetClip("boiling");
            overflowSource = gameObject.AddComponent<AudioSource>();
            overflowSource.playOnAwake = false;
            overflowSource.clip = SoundFx.GetClip("wateroverflow");
        }

        bool boiling = playing && inZone;
        if (boiling && !boilSource.isPlaying && boilSource.clip != null) boilSource.Play();
        else if (!boiling && boilSource.isPlaying) boilSource.Pause(); // 다시 구간에 들어오면 이어서 끓음

        bool overflowing = (playing && !inZone && temperature > zoneCenter) || failedByOverflow;
        if (overflowing && !wasOverflowing && overflowSource.clip != null) overflowSource.Play();
        wasOverflowing = overflowing;
    }

    private void OnDisable()
    {
        if (boilSource != null) boilSource.Stop();
        if (overflowSource != null) overflowSource.Stop();
    }

    private void RefreshPotSprite(bool inZone)
    {
        if (potImage == null || potLook == null) return;

        bool tooHot = !inZone && temperature > zoneCenter;
        Sprite sprite = null;
        if ((playing && tooHot) || failedByOverflow) sprite = potLook.overflow;
        if (sprite == null && potLook.boilFrames != null && potLook.boilFrames.Length > 0)
        {
            int frame = playing && inZone
                ? Mathf.FloorToInt(Time.time / Mathf.Max(0.05f, potFrameSeconds)) % potLook.boilFrames.Length
                : 0;
            sprite = potLook.boilFrames[frame];
        }
        if (sprite != null && potImage.sprite != sprite)
        {
            potImage.sprite = sprite;
            potImage.color = Color.white;
        }
    }

    private static string TitleFor(Ingredient ingredient) => ingredient switch
    {
        Ingredient.Rice => "밥 짓기",
        Ingredient.SpaghettiNoodle => "스파게티면 삶기",
        _ => $"{ingredient.ToKorean()} 삶기"
    };

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}

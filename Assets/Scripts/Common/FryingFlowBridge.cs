using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 튀기기 미니게임(03-3_Frying)을 게임 흐름에 연결한다.
/// 튀기기 스크립트(FryingGameManager)는 끝나도 결과를 기록하거나 로비로 돌아가지 않으므로,
/// 끝난 것을 감지해서 다른 미니게임과 똑같이
///   1) 결과 기록 + 관객 박수/야유 점수 (GameSession.ReportMinigame)
///   2) 잠시 결과를 보여 준 뒤 로비(02_Lobby)로 복귀
/// 를 대신 해 준다. (팀원 스크립트 FryingGameManager는 수정하지 않음)
///
/// 게임이 켜질 때 스스로 생겨서 씬이 바뀌어도 남는다. 씬에 따로 놓을 필요 없음.
/// </summary>
public class FryingFlowBridge : MonoBehaviour
{
    private const float ResultSeconds = 2.5f; // 성공/실패 배지를 보여 주는 시간 (다른 미니게임과 비슷하게)
    private const Ingredient DefaultIngredient = Ingredient.Shrimp; // 로비를 거치지 않고 단독 실행했을 때

    private static FryingFlowBridge instance;
    private Coroutine watchRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        var go = new GameObject("FryingFlowBridge");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FryingFlowBridge>();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (watchRoutine != null)
        {
            StopCoroutine(watchRoutine);
            watchRoutine = null;
        }
        FryingGameManager frying = FindObjectOfType<FryingGameManager>();
        if (frying != null) watchRoutine = StartCoroutine(Watch(frying));
    }

    private IEnumerator Watch(FryingGameManager frying)
    {
        Ingredient ingredient = GameSession.CurrentIngredient ?? DefaultIngredient;

        // 게임이 끝날 때까지 대기 (IsPlaying이 false가 되면 EndGame이 불린 것).
        // 그동안 관객 환호/야유 그림이 새로 켜지면 효과음을 낸다 (튀기기 스크립트에는 소리가 없어서)
        yield return null;
        bool cheerShown = IsShown(frying.audienceCheer);
        bool booShown = IsShown(frying.audienceBoo);
        while (frying != null && frying.IsPlaying)
        {
            PlayOnAppear(frying.audienceCheer, ref cheerShown, SoundFx.Cheer);
            PlayOnAppear(frying.audienceBoo, ref booShown, SoundFx.Boo);
            yield return null;
        }
        if (frying != null)
        {
            // 끝날 때 켜지는 환호/야유도 놓치지 않게 한 번 더
            yield return null;
            if (frying != null)
            {
                PlayOnAppear(frying.audienceCheer, ref cheerShown, SoundFx.Cheer);
                PlayOnAppear(frying.audienceBoo, ref booShown, SoundFx.Boo);
            }
        }
        if (frying == null) yield break; // 시간 초과 등으로 씬이 먼저 바뀜
        if (GameSession.TimedOut) yield break;

        bool success = WasSuccess(frying);
        GameSession.ReportMinigame(ingredient, MinigameType.DeepFry, success);

        float t = 0f;
        while (t < ResultSeconds)
        {
            if (frying == null || GameSession.TimedOut) yield break;
            t += Time.deltaTime;
            yield return null;
        }

        watchRoutine = null;
        GameScenes.TryLoad(GameScenes.Kitchen);
    }

    private static bool IsShown(GameObject go) => go != null && go.activeInHierarchy;

    private static void PlayOnAppear(GameObject go, ref bool wasShown, string sound)
    {
        bool shown = IsShown(go);
        if (shown && !wasShown) SoundFx.Play(sound);
        wasShown = shown;
    }

    /// <summary>맞은 횟수(hits)가 최대(maxHits)보다 적으면 15초를 버틴 것 = 성공</summary>
    private static bool WasSuccess(FryingGameManager frying)
    {
        FieldInfo hitsField = typeof(FryingGameManager).GetField("hits", BindingFlags.Instance | BindingFlags.NonPublic);
        if (hitsField != null && hitsField.GetValue(frying) is int hits)
        {
            return hits < frying.maxHits;
        }
        // 필드 이름이 바뀌었을 때: 결과 배지 그림으로 판단
        return frying.resultBadgeImage != null && frying.resultBadgeImage.sprite == frying.successSprite;
    }
}

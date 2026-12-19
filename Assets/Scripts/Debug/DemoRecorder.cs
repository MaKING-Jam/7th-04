using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;

/// <summary>
/// 시연 영상용 프레임 녹화기. [Tools > 요리왕 > ○○ 미니게임 데모 녹화] 메뉴가 켠다.
/// 게임 시간을 30fps로 고정(Time.captureFramerate)하고 매 프레임 게임 화면을 jpg로 저장한다.
/// 에디터가 느려도 영상 속 시간은 정확하다. 저장된 프레임은 ffmpeg로 mp4로 묶는다.
/// </summary>
public class DemoRecorder : MonoBehaviour
{
    private const string RequestKey = "CookingKing.DemoRecordFolder";
    private const string UntilEvaluationKey = "CookingKing.DemoUntilEvaluation";

    [SerializeField] private int framesPerSecond = 30;
    [SerializeField] private float maxSeconds = 45f;
    [SerializeField] private float secondsAfterFinish = 2f;

    private string folder;
    private bool untilEvaluation; // 시간 초과 데모: 씬이 바뀌어도 계속 찍고, 평가 화면 연출이 끝나면 멈춘다

    /// <summary>다음 재생 때 녹화하도록 예약 (에디터 메뉴에서 호출)</summary>
    public static void Request(string outputFolder, bool untilEvaluation = false)
    {
        PlayerPrefs.SetInt(UntilEvaluationKey, untilEvaluation ? 1 : 0);
        PlayerPrefs.SetString(RequestKey, outputFolder);
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartIfRequested()
    {
        string requested = PlayerPrefs.GetString(RequestKey, "");
        if (string.IsNullOrEmpty(requested)) return;
        PlayerPrefs.DeleteKey(RequestKey);
        PlayerPrefs.Save();

        DemoMode.AutoPlay = true;
        var recorder = new GameObject("DemoRecorder").AddComponent<DemoRecorder>();
        recorder.folder = requested;
        recorder.untilEvaluation = PlayerPrefs.GetInt(UntilEvaluationKey, 0) == 1;
        PlayerPrefs.DeleteKey(UntilEvaluationKey);
        if (recorder.untilEvaluation) DontDestroyOnLoad(recorder.gameObject);
    }

    private IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        Time.captureFramerate = framesPerSecond;
        var endOfFrame = new WaitForEndOfFrame();
        IMinigame minigame = FindObjectsOfType<MonoBehaviour>().OfType<IMinigame>().FirstOrDefault();

        int frame = 0;
        float finishedAt = -1f;
        while (true)
        {
            yield return endOfFrame;
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, $"frame_{frame:00000}.jpg"), shot.EncodeToJPG(92));
            Destroy(shot);
            frame++;

            float t = frame / (float)framesPerSecond;
            if (untilEvaluation)
            {
                EvaluationManager evaluation = FindObjectOfType<EvaluationManager>();
                if (evaluation != null && evaluation.IsFinished && finishedAt < 0f) finishedAt = t;
                if (t >= 240f || (finishedAt >= 0f && t - finishedAt >= secondsAfterFinish + 1f)) break; // 씬을 넘나드는 데모는 최대 4분
                continue;
            }
            if (minigame != null && minigame.IsFinished && finishedAt < 0f) finishedAt = t;
            if (t >= maxSeconds || (finishedAt >= 0f && t - finishedAt >= secondsAfterFinish)) break;
        }

        Time.captureFramerate = 0;
        DemoMode.AutoPlay = false;
        Debug.Log($"[데모 녹화] {frame}프레임 저장 완료: {folder}");
        if (untilEvaluation) Destroy(gameObject);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}

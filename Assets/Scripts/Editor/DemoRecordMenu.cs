using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 메뉴 [Tools > 요리왕 > ○○ 미니게임 데모 녹화]
/// 미니게임 씬을 열고, Game 뷰를 최대화한 뒤 자동 플레이로 재생하며 프레임을 저장한다.
/// 결과: 프로젝트 폴더/Recordings/<이름>_demo/frame_00000.jpg ... (끝나면 재생이 자동으로 멈춘다)
/// </summary>
[InitializeOnLoad]
public static class DemoRecordMenu
{
    private const string RestoreKey = "CookingKing.DemoRestoreGameView";

    static DemoRecordMenu()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(RestoreKey, false)) return;
            SessionState.SetBool(RestoreKey, false);
            EditorWindow gameView = GetGameView();
            if (gameView != null) gameView.maximized = false;
        };
    }

    [MenuItem("Tools/요리왕/삶기 미니게임 데모 녹화")]
    public static void RecordBoil() => Record(GameScenes.BoilMinigame, "boil_demo", "삶기 미니게임 씬 만들기");

    [MenuItem("Tools/요리왕/자르기 미니게임 데모 녹화")]
    public static void RecordCut() => Record(GameScenes.CutMinigame, "cut_demo", "자르기 미니게임 씬 만들기");

    [MenuItem("Tools/요리왕/볶기 미니게임 데모 녹화")]
    public static void RecordStirFry() => Record(GameScenes.StirFryMinigame, "stirfry_demo", "볶기 미니게임 씬 만들기");

    /// <summary>
    /// 전역 7분 타이머가 몇 초만 남은 상태로 튀기기 미니게임을 시작 → 시간 종료 → 평가 화면 0점까지 녹화.
    /// 결과: Recordings/timeup_demo/frame_*.jpg
    /// </summary>
    /// <summary>
    /// 시작 화면부터 결과 발표까지 전체 흐름을 자동으로 눌러 가며 녹화 (FlowDemoDriver).
    /// 결과: Recordings/flow_demo/frame_*.jpg
    /// </summary>
    [MenuItem("Tools/요리왕/전체 흐름 데모 녹화")]
    public static void RecordFullFlow()
    {
        FlowDemoDriver.Request();
        Record(GameScenes.Start, "flow_demo", "시작 화면", untilEvaluation: true);
    }

    [MenuItem("Tools/요리왕/시간 초과 데모 녹화")]
    public static void RecordTimeUp()
    {
        GlobalTimeUp.RequestDemoTimer(3.5f);
        Record("03-3_Frying", "timeup_demo", "튀기기 씬", untilEvaluation: true);
    }

    private static void Record(string sceneName, string folderName, string builderMenu, bool untilEvaluation = false)
    {
        string scenePath = "Assets/Scenes/" + sceneName + ".unity";
        if (!File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("데모 녹화", $"먼저 [{builderMenu}]로 씬을 만들어 주세요.", "확인");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(scenePath);

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Recordings/" + folderName));
        if (Directory.Exists(folder))
        {
            foreach (string file in Directory.GetFiles(folder, "*.jpg")) File.Delete(file);
        }
        DemoRecorder.Request(folder, untilEvaluation);

        EditorWindow gameView = GetGameView();
        if (gameView != null)
        {
            gameView.maximized = true;
            gameView.Focus();
            SessionState.SetBool(RestoreKey, true);
        }
        EditorApplication.isPlaying = true;
    }

    private static EditorWindow GetGameView()
    {
        System.Type type = System.Type.GetType("UnityEditor.GameView,UnityEditor");
        return type == null ? null : EditorWindow.GetWindow(type);
    }
}

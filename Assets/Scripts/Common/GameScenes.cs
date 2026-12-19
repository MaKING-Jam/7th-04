using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 이름 모음. 각자 만든 씬 파일 이름을 여기에 맞추면 화면 이동이 연결된다.
/// 씬 파일 이름을 바꾸면 여기도 꼭 같이 바꿀 것 (PR #26에서 03-1… / 04_… 로 이름 변경)
/// (피그마 v2 화면 흐름: 01 시작 → 02 대기 → 03 요리/미니게임 → 04-0 컷씬 → 04 평가)
/// </summary>
public static class GameScenes
{
    public const string Start = "01-1_Title";             // 01 시작 화면 ("게임 시작" 버튼이 있는 첫 화면)
    public const string Waiting = "02_Lobby";             // 02 미니게임 대기 화면 (TitleUI.nextSceneName과 같게)
    public const string Kitchen = "02_Lobby";             // 03 요리 화면 = 로비(재료·조리 도구 선택). 미니게임이 끝나면 여기로 돌아온다
    public const string WaitingRoom = "01-2_Waiting";     // 난이도·주제 선택 후 [게임 시작] (전역 7분 타이머 시작)
    public const string CutMinigame = "03-1CutMinigameScene";   // 03-1 자르기·다지기
    public const string StirFryMinigame = "03-2StirFryMinigameScene"; // 03-2 볶기·굽기
    public const string BoilMinigame = "03-4BoilMinigameScene"; // 03-4 삶기·찌기
    public const string FryingMinigame = "03-3_Frying";     // 03-3 튀기기
    public const string Evaluation = "04_EvaluationScene";   // 04-0 심사 컷씬 + 04 평가 화면

    /// <summary>Build Settings에 있으면 불러오고 true, 없으면 경고만 남기고 false</summary>
    public static bool TryLoad(string sceneName)
    {
        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            return true;
        }
        Debug.LogWarning($"[GameScenes] '{sceneName}' 씬이 Build Settings에 없습니다. 씬을 만들고 Build Settings에 추가해 주세요.");
        return false;
    }

    /// <summary>게임 종료. 빌드에서는 프로그램을 닫고, 에디터에서는 재생을 멈춘다</summary>
    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

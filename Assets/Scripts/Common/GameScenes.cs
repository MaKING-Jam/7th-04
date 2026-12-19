using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 씬 이름 모음. 각자 만든 씬 파일 이름을 여기에 맞추면 화면 이동이 연결된다.
/// (피그마 v2 화면 흐름: 01 시작 → 02 대기 → 03 요리/미니게임 → 04-0 컷씬 → 04 평가)
/// </summary>
public static class GameScenes
{
    public const string Start = "01_Title";               // 01 시작 화면 (PR #3)
    public const string Waiting = "02_Lobby";             // 02 미니게임 대기 화면 (TitleUI.nextSceneName과 같게)
    public const string Kitchen = "KitchenScene";         // 03 요리 화면 (주방)
    public const string CutMinigame = "CutMinigameScene";   // 03-1 자르기·다지기
    public const string StirFryMinigame = "StirFryMinigameScene"; // 03-2 볶기·굽기
    public const string BoilMinigame = "BoilMinigameScene"; // 03-4 삶기·찌기
    public const string Evaluation = "EvaluationScene";   // 04-0 심사 컷씬 + 04 평가 화면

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
}
